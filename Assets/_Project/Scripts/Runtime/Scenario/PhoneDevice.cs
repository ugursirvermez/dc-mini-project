// Assets/_Project/Scripts/Runtime/Scenario/PhoneDevice.cs
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DC.Runtime {
    /// <summary>
    /// The phone IS the interface. Nothing interactive hangs in the air: the character holds
    /// their phone out, you take it, and from then on every question, option, red flag and
    /// lesson lives on the screen in your hand — you answer by touching it.
    ///
    /// Poses:
    ///   Presented — out in the character's hand, screen turned your way. Not yet yours.
    ///   Lowered   — held down at your side; you can see you have it, it blocks nothing.
    ///   Raised    — up in front of your face at ~38 cm, exactly like reading a real phone.
    ///
    /// Quest: the phone rides your off-hand anchor and you POKE the screen with the other hand.
    /// The project ships no XR Interaction Toolkit rig, and a plain GraphicRaycaster only ever
    /// sees screen-space pointers — so a controller ray or a poke would never reach these
    /// buttons. Poke() below closes that gap directly: it watches the poking anchor cross the
    /// screen plane and fires the button under it. No XRI, no OVR types, no rig assumptions.
    /// WebGL/desktop has no hands at all, so F raises/lowers the phone and the mouse touches it.
    ///
    /// It FOLLOWS the hand anchor rather than parenting to it: the anchor lives in the hub scene
    /// and parenting there would leak the phone straight past the scenario unload.
    /// </summary>
    public class PhoneDevice : MonoBehaviour {
        public enum Pose { Presented, Lowered, Raised }

        // 380 x 700 @ 0.00037 => 0.14 m x 0.26 m: a large phone, readable at arm's length.
        const float PxToM = 0.00037f;
        const int ScreenW = 380, ScreenH = 700;
        const float PadX = 12f, PadY = 14f;
        const float StatusH = 44f, ArtefactH = 262f, QuestionH = 108f;
        const float OptionsTop = StatusH + ArtefactH + QuestionH;   // 414
        const float OptionSpacing = 6f, OptionMaxH = 78f;

        static readonly Color Body = new Color(0.07f, 0.08f, 0.10f, 1f);
        static readonly Color ScreenBg = new Color(0.12f, 0.14f, 0.18f, 1f);   // not 'Screen': that shadows UnityEngine.Screen
        static readonly Color TellRed = new Color(0.97f, 0.45f, 0.40f, 1f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.55f);

        // Held poses, in camera space (x right, y up, z forward). 0.32 m is close reading range —
        // safe on a flat WebGL screen, and on a headset the phone rides your hand instead, so you
        // set that distance yourself. The director pulls the near clip plane in to 0.05 for it.
        static readonly Vector3 RaisedOffset = new Vector3(0.05f, -0.08f, 0.32f);
        static readonly Vector3 LoweredOffset = new Vector3(0.18f, -0.34f, 0.42f);
        const float RaisedTilt = 8f, LoweredTilt = 55f;
        const float GazeDwell = 1.4f;   // headset with no hand anchors: look-and-hold to press

        public Pose CurrentPose { get; private set; } = Pose.Presented;
        public bool HasBeenTaken { get; private set; }
        /// <summary>True when the phone rides a real hand — then there is no raise/lower, you
        /// just look at your hand, and F is meaningless.</summary>
        public bool InRealHand => handAnchor != null;

        Transform cam, handAnchor, pokeAnchor;
        Vector3 presentedPos;
        Vector3 currentOffset = RaisedOffset;      // animated in camera space, so head motion is rigid
        bool driven, wasPoking;
        Button gazeTarget; float gazeHeld; Color gazeBase;

        RectTransform screenRt, artefactRoot, optionsRoot;
        TMP_Text statusText, questionText, messageText;
        GameObject questionGo, takeOverlay, messageGo;
        readonly List<PhoneLine> firstLines = new List<PhoneLine>();
        readonly List<PhoneLine> secondLines = new List<PhoneLine>();
        GameObject firstPage, secondPage;

        class PhoneLine {
            public TMP_Text label;
            public Button button;
            public Image bg;
            public bool isTell;
        }

        // ---------------------------------------------------------------- build

        /// <summary>Lines are localisation KEYS, not text: a Turkish learner must read the red
        /// flag in Turkish, or the whole exercise is an English reading test. The second page is
        /// what acting on the first one reveals (S1's login trap, S2's source check); null when
        /// the scenario's artefact has only one face.</summary>
        public void Build((string key, bool tell)[] first, (string key, bool tell)[] second) {
            cam = Camera.main != null ? Camera.main.transform : null;
            FindHands();

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            gameObject.AddComponent<GraphicRaycaster>();       // mouse (editor / WebGL)
            gameObject.AddComponent<WorldCanvasCameraBinder>();
            var rt = GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(ScreenW, ScreenH);
            rt.localScale = Vector3.one * PxToM;
            gameObject.AddComponent<Image>().color = Body;     // the handset shell

            var screen = Child(transform, "Screen", Vector2.zero, Vector2.one);
            screen.offsetMin = new Vector2(PadX, PadY); screen.offsetMax = new Vector2(-PadX, -PadY);
            screen.gameObject.AddComponent<Image>().color = ScreenBg;
            screenRt = screen;

            var status = Child(screen, "Status", new Vector2(0, 1), new Vector2(1, 1));
            status.pivot = new Vector2(0.5f, 1); status.sizeDelta = new Vector2(0, StatusH);
            statusText = Label(status, 22, FontStyles.Bold, TextAlignmentOptions.Right);
            Stretch(statusText.rectTransform, 10);
            statusText.color = Dim;

            artefactRoot = Child(screen, "Artefact", new Vector2(0, 1), new Vector2(1, 1));
            artefactRoot.pivot = new Vector2(0.5f, 1);
            artefactRoot.sizeDelta = new Vector2(0, ArtefactH);
            artefactRoot.anchoredPosition = new Vector2(0, -StatusH);

            var q = Child(screen, "Question", new Vector2(0, 1), new Vector2(1, 1));
            q.pivot = new Vector2(0.5f, 1); q.sizeDelta = new Vector2(0, QuestionH);
            q.anchoredPosition = new Vector2(0, -(StatusH + ArtefactH));
            q.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.05f);
            questionText = Label(q, 26, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(questionText.rectTransform, 10);
            questionGo = q.gameObject;

            optionsRoot = Child(screen, "Options", Vector2.zero, Vector2.one);
            optionsRoot.offsetMin = new Vector2(8, 8);
            optionsRoot.offsetMax = new Vector2(-8, -OptionsTop);
            var vlg = optionsRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = OptionSpacing; vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            firstPage = BuildPage(artefactRoot, first, firstLines);
            secondPage = second != null ? BuildPage(artefactRoot, second, secondLines) : null;
            SetPage("first");
            SetQuestion(null);
        }

        GameObject BuildPage(Transform parent, (string key, bool tell)[] lines, List<PhoneLine> into) {
            var page = Child(parent, "Page", Vector2.zero, Vector2.one); Stretch(page, 6);
            var vlg = page.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6; vlg.padding = new RectOffset(6, 6, 8, 6);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true;

            for (int i = 0; i < lines.Length; i++) {
                var go = new GameObject("Line", typeof(RectTransform));
                go.transform.SetParent(page, false);
                go.AddComponent<LayoutElement>().minHeight = lines.Length > 3 ? (i == 0 ? 56 : 48)
                                                                          : (i == 0 ? 62 : 58);
                var bg = go.AddComponent<Image>();
                bg.color = new Color(1f, 1f, 1f, 0f);            // invisible until it can be touched
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.interactable = false;                        // only the reflection turns these on
                var lbl = Label((RectTransform)go.transform, i == 0 ? 30 : 26,
                                i == 0 ? FontStyles.Bold : FontStyles.Normal, TextAlignmentOptions.Center);
                Stretch(lbl.rectTransform, 4);
                lbl.text = LocaleService.Get(lines[i].key);
                // Deliberately NOT coloured: a red tell would print the answer to "find the red
                // flag" on the screen before the learner is even asked. It turns red when found.
                lbl.color = Color.white;
                into.Add(new PhoneLine { label = lbl, button = btn, bg = bg, isTell = lines[i].tell });
            }
            return page.gameObject;
        }

        // ---------------------------------------------------------------- screen content

        public void SetPage(string state) {
            if (firstPage != null) firstPage.SetActive(state == "first");
            if (secondPage != null) secondPage.SetActive(state == "second");
            if (messageGo != null) messageGo.SetActive(false);
        }

        public void SetStatus(string text) { if (statusText != null) statusText.text = text ?? ""; }

        public void SetQuestion(string text) {
            bool on = !string.IsNullOrEmpty(text);
            if (questionText != null) questionText.text = on ? text : "";
            if (questionGo != null) questionGo.SetActive(on);
        }

        /// <summary>A long read — the closing message. Takes over the artefact + question area,
        /// the only widget on the screen big enough for a paragraph.</summary>
        public void ShowMessage(string body) {
            if (messageGo == null) {
                var m = Child(screenRt, "Message", new Vector2(0, 1), new Vector2(1, 1));
                m.pivot = new Vector2(0.5f, 1);
                m.sizeDelta = new Vector2(0, ArtefactH + QuestionH);
                m.anchoredPosition = new Vector2(0, -StatusH);
                m.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.05f);
                messageText = Label(m, 24, FontStyles.Normal, TextAlignmentOptions.Top);
                Stretch(messageText.rectTransform, 12);
                messageGo = m.gameObject;
            }
            messageText.text = body ?? "";
            messageGo.SetActive(true);
            if (firstPage != null) firstPage.SetActive(false);
            if (secondPage != null) secondPage.SetActive(false);
            SetQuestion(null);
        }

        /// <summary>Row height that makes N options actually fit the handset. Four options (the
        /// Turkish S1_D3 variant) must not spill out of the bottom of the phone.</summary>
        public static float OptionHeight(int count) {
            float avail = ScreenH - 2 * PadY - OptionsTop - 16f;
            if (count <= 0) return OptionMaxH;
            return Mathf.Min(OptionMaxH, (avail - (count - 1) * OptionSpacing) / count);
        }

        public Image AddOption(string label, Color bg, Action onClick, float height) {
            var go = new GameObject("Option", typeof(RectTransform));
            go.transform.SetParent(optionsRoot, false);
            var le = go.AddComponent<LayoutElement>(); le.minHeight = height; le.preferredHeight = height;
            var img = go.AddComponent<Image>(); img.color = bg;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            btn.onClick.AddListener(() => { UiSfx.Click(); onClick?.Invoke(); });
            var t = Label((RectTransform)go.transform, 24, FontStyles.Normal, TextAlignmentOptions.Center);
            Stretch(t.rectTransform, 6); t.text = label; t.margin = new Vector4(8, 2, 8, 2);
            return img;
        }

        public void ClearOptions() {
            if (optionsRoot == null) return;
            for (int i = optionsRoot.childCount - 1; i >= 0; i--) Destroy(optionsRoot.GetChild(i).gameObject);
        }

        // ---------------------------------------------------------------- the reflection

        /// <summary>Let the learner touch the suspicious line directly. The callback reports
        /// whether the line they touched was the tell, and which index it was.</summary>
        public void SetLinesTappable(string page, Action<bool, int> onTap) {
            var lines = Lines(page);
            for (int i = 0; i < lines.Count; i++) {
                var line = lines[i];
                int idx = i;
                line.button.interactable = true;
                line.bg.color = new Color(1f, 1f, 1f, 0.10f);     // now it looks touchable
                line.button.onClick.RemoveAllListeners();
                line.button.onClick.AddListener(() => { UiSfx.Click(); onTap?.Invoke(line.isTell, idx); });
            }
        }

        public void ClearTappable(string page) {
            foreach (var l in Lines(page)) {
                l.button.interactable = false;
                l.button.onClick.RemoveAllListeners();
                l.bg.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        /// <summary>Flash ONE line red. Flashing every wrong line at once would let a single bad
        /// tap eliminate the others and hand over the answer.</summary>
        public IEnumerator FlashWrong(string page, int index) {
            var lines = Lines(page);
            if (index < 0 || index >= lines.Count) yield break;
            var bg = lines[index].bg;
            var rest = new Color(1f, 1f, 1f, 0.10f);   // the touchable idle colour, not a stale read
            var hot = new Color(0.78f, 0.30f, 0.30f, 0.55f);
            for (float t = 0; t < 0.45f; t += Time.deltaTime) {
                bg.color = Color.Lerp(hot, rest, t / 0.45f);
                yield return null;
            }
            bg.color = rest;
        }

        /// <summary>Strike a line off the screen. When a decision is literally "remove this from
        /// the post", the post has to visibly lose it — otherwise the choice changed nothing.</summary>
        public void StrikeLine(string page, int index) {
            var lines = Lines(page);
            if (index < 0 || index >= lines.Count) return;
            var l = lines[index];
            l.label.fontStyle |= FontStyles.Strikethrough;
            l.label.color = new Color(1f, 1f, 1f, 0.35f);
            // It stays the tell even once struck off: the reflection asks which item was the real
            // danger, and having already removed it is the right answer, not a missing one.
        }

        /// <summary>Now the red flag earns its colour — after the learner found it, or after the
        /// authored number of attempts ran out.</summary>
        public void RevealTell(string page) {
            foreach (var l in Lines(page)) {
                if (!l.isTell) continue;
                l.label.color = TellRed;
                l.bg.color = new Color(TellRed.r, TellRed.g, TellRed.b, 0.22f);
            }
        }

        List<PhoneLine> Lines(string page) => page == "second" && secondPage != null ? secondLines : firstLines;

        // ---------------------------------------------------------------- take

        /// <summary>While the character holds it out, the whole screen is one big "take it" target.
        /// The label is a visual invitation only — at 1.2 m the writing on a real phone is far too
        /// small to read, so the readable instruction belongs on the subtitle.</summary>
        public void ShowTakePrompt(string label, Action onTake) {
            HideTakePrompt();
            var go = new GameObject("TakeOverlay", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            Stretch((RectTransform)go.transform, 0);
            var img = go.AddComponent<Image>(); img.color = new Color(1f, 1f, 1f, 0.001f);   // invisible, still raycasts
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            btn.onClick.AddListener(() => { UiSfx.Click(); onTake?.Invoke(); });

            var strip = Child(go.transform, "Label", new Vector2(0, 0), new Vector2(1, 0));
            strip.pivot = new Vector2(0.5f, 0); strip.sizeDelta = new Vector2(0, 70);
            strip.anchoredPosition = new Vector2(0, 16);
            strip.gameObject.AddComponent<Image>().color = new Color(0.24f, 0.55f, 0.35f, 0.95f);
            var t = Label(strip, 26, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(t.rectTransform, 6); t.text = label;
            takeOverlay = go;
        }

        public void HideTakePrompt() { if (takeOverlay != null) { Destroy(takeOverlay); takeOverlay = null; } }

        // ---------------------------------------------------------------- poses

        /// <summary>Hidden until the character actually pulls it out — a phone floating in mid-air
        /// while its owner is still walking across the room is exactly what we are getting rid of.</summary>
        public void SetVisible(bool on) {
            foreach (Transform c in transform) c.gameObject.SetActive(on);
            var shell = GetComponent<Image>(); if (shell != null) shell.enabled = on;
        }

        public void PresentAt(Vector3 worldPos) {
            presentedPos = worldPos;
            CurrentPose = Pose.Presented;
            transform.position = worldPos;
            FaceLearner();
            SetVisible(true);
        }

        /// <summary>The character hands it over: it flies from their hand into yours.</summary>
        public IEnumerator HandOver() {
            HideTakePrompt();
            driven = true;
            var startPos = transform.position;
            var startRot = transform.rotation;
            CurrentPose = Pose.Raised;                 // arrives already up, so you can read it
            currentOffset = RaisedOffset;
            for (float t = 0; t < 0.7f; t += Time.deltaTime) {
                TargetPose(out var p, out var r);
                float k = Mathf.SmoothStep(0, 1, t / 0.7f);
                transform.SetPositionAndRotation(Vector3.Lerp(startPos, p, k), Quaternion.Slerp(startRot, r, k));
                yield return null;
            }
            driven = false;
            HasBeenTaken = true;
        }

        public void Raise() { if (HasBeenTaken) CurrentPose = Pose.Raised; }
        public void Lower() { if (HasBeenTaken && !InRealHand) CurrentPose = Pose.Lowered; }

        void Update() {
            if (!HasBeenTaken) return;
#if ENABLE_INPUT_SYSTEM
            // No hands here, so F is how you bring the screen up to your face. With a real hand
            // there is nothing to toggle — you just look at the phone you are holding.
            if (!InRealHand) {
                var kb = Keyboard.current;
                if (kb != null && kb.fKey.wasPressedThisFrame)
                    CurrentPose = CurrentPose == Pose.Raised ? Pose.Lowered : Pose.Raised;
            }
#endif
            Poke();
            GazeHold();
        }

        bool Interactive => !driven && CurrentPose != Pose.Presented;

        /// <summary>Touch with your finger. A plain GraphicRaycaster only understands screen-space
        /// pointers, so on a headset nothing would ever reach these buttons; watch the poking hand
        /// cross the screen plane instead and fire the button under it.</summary>
        void Poke() {
            if (pokeAnchor == null || !Interactive) { wasPoking = false; return; }
            var tip = pokeAnchor.position + pokeAnchor.forward * 0.045f;      // roughly the fingertip
            float depth = Vector3.Dot(tip - transform.position, transform.forward);
            bool touching = Mathf.Abs(depth) < 0.025f;
            if (touching && !wasPoking) { var b = ButtonAt(tip); if (b != null) b.onClick.Invoke(); }
            wasPoking = touching;
        }

        /// <summary>Safety net for a headset where no hand anchor could be found (a non-standard
        /// rig, Link, the simulator): without it there is no pointer of ANY kind and the scenario
        /// would simply lock. Look at a button and hold. Not used when a hand can poke, because
        /// dwell would fire on whatever you were merely reading.</summary>
        void GazeHold() {
            if (!UnityEngine.XR.XRSettings.isDeviceActive || pokeAnchor != null) return;
            if (!Interactive || cam == null) { ResetGaze(); return; }

            var b = ButtonAt(GazePointOnScreen());
            if (b != gazeTarget) {
                ResetGaze();
                gazeTarget = b;
                if (b != null && b.targetGraphic != null) gazeBase = b.targetGraphic.color;
            }
            if (gazeTarget == null) return;

            gazeHeld += Time.deltaTime;
            if (gazeTarget.targetGraphic is Image img)
                img.color = Color.Lerp(gazeBase, Color.white, gazeHeld / GazeDwell * 0.55f);
            if (gazeHeld < GazeDwell) return;
            var fire = gazeTarget;
            ResetGaze();
            fire.onClick.Invoke();
        }

        void ResetGaze() {
            if (gazeTarget != null && gazeTarget.targetGraphic != null) gazeTarget.targetGraphic.color = gazeBase;
            gazeTarget = null; gazeHeld = 0f;
        }

        /// <summary>Where the eye's forward ray meets the plane of the screen.</summary>
        Vector3 GazePointOnScreen() {
            var n = transform.forward;
            float denom = Vector3.Dot(cam.forward, n);
            if (Mathf.Abs(denom) < 1e-4f) return Vector3.positiveInfinity;
            float t = Vector3.Dot(transform.position - cam.position, n) / denom;
            return t <= 0f ? Vector3.positiveInfinity : cam.position + cam.forward * t;
        }

        Button ButtonAt(Vector3 world) {
            if (float.IsInfinity(world.x)) return null;
            foreach (var b in GetComponentsInChildren<Button>()) {
                if (!b.interactable || !b.gameObject.activeInHierarchy) continue;
                var rt = b.transform as RectTransform;
                if (rt == null) continue;
                var lp = rt.InverseTransformPoint(world);
                if (rt.rect.Contains(new Vector2(lp.x, lp.y))) return b;
            }
            return null;
        }

        void LateUpdate() {
            if (driven) return;
            if (cam == null) { if (Camera.main == null) return; cam = Camera.main.transform; }

            if (CurrentPose == Pose.Presented) { transform.position = presentedPos; FaceLearner(); return; }

            TargetPose(out var p, out var r);
            transform.SetPositionAndRotation(p, r);   // rigid: it is in your hand, it cannot lag behind you
        }

        void TargetPose(out Vector3 pos, out Quaternion rot) {
            if (handAnchor != null) {                 // it really is in your hand; no raise/lower
                pos = handAnchor.position + handAnchor.rotation * new Vector3(0f, 0.03f, 0.07f);
                var away = (pos - cam.position).normalized;
                rot = Quaternion.LookRotation(away, Vector3.up);   // screen turned to your eye
                return;
            }
            // Animate the OFFSET, not the world position: head motion stays rigid (a lagging
            // world-space lerp would fly the phone into your face as you walk), while raising
            // and lowering still glide.
            var goal = CurrentPose == Pose.Raised ? RaisedOffset : LoweredOffset;
            currentOffset = Vector3.Lerp(currentOffset, goal, 1f - Mathf.Exp(-10f * Time.deltaTime));
            pos = cam.position + cam.rotation * currentOffset;
            float tilt = Mathf.Lerp(LoweredTilt, RaisedTilt,
                                    Mathf.InverseLerp(LoweredOffset.y, RaisedOffset.y, currentOffset.y));
            rot = cam.rotation * Quaternion.Euler(tilt, 0f, 0f);
        }

        void FaceLearner() {
            if (cam == null) return;
            transform.forward = cam.forward;      // UGUI reads correctly when aligned with the view
        }

        /// <summary>The phone rides one hand so the OTHER can touch it. With no hands (desktop,
        /// WebGL, Link without anchors) both stay null and the camera-relative poses take over.</summary>
        void FindHands() {
            if (!UnityEngine.XR.XRSettings.isDeviceActive) return;
            var left = GameObject.Find("LeftHandAnchor");
            var right = GameObject.Find("RightHandAnchor");
            if (left != null && right != null) { handAnchor = left.transform; pokeAnchor = right.transform; }
            else if (right != null) { handAnchor = right.transform; pokeAnchor = null; }
            else if (left != null) { handAnchor = left.transform; pokeAnchor = null; }
        }

        // ---------------------------------------------------------------- UGUI plumbing

        static RectTransform Child(Transform parent, string name, Vector2 aMin, Vector2 aMax) {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        static TMP_Text Label(RectTransform parent, float size, FontStyles style, TextAlignmentOptions align) {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = size; tmp.fontStyle = style; tmp.alignment = align; tmp.color = Color.white;
            tmp.enableAutoSizing = true; tmp.fontSizeMax = size; tmp.fontSizeMin = size * 0.72f;
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            return tmp;
        }

        static void Stretch(RectTransform rt, float pad) {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
        }
    }
}
