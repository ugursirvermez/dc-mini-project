// Assets/_Project/Scripts/Runtime/ScenarioDirector.cs
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Runs a scenario as a sequence of beats, on one rule: NOTHING INTERACTIVE HANGS IN THE AIR.
    /// The character walks up and holds their phone out; you take it; from then on every question,
    /// option, red flag and lesson is on the screen in your hand and you answer by touching it.
    /// The only thing left floating is the subtitle of what they are saying.
    ///
    /// Three constraints this design is built around:
    ///  1. THE DECOR HAS NO COLLIDERS, so space is understood from a RoomModel built out of
    ///     renderer bounds; the speaker walks an A*-solved path AROUND the furniture. The decor
    ///     itself is never touched — only read.
    ///  2. EVERYTHING IS BUILT UNDER SceneRoot, so unloading the additively-loaded scenario
    ///     scene destroys all of it and nothing can survive into the hub.
    ///  3. EVERY POSITION IS RELATIVE TO THE LEARNER'S ACTUAL POSE at scenario start, never
    ///     absolute world coordinates.
    ///
    /// Beats: EXPOSITION (guidance → walk in → hold out the phone → speak → you take it)
    ///      → D1..D3 (question + offer + options, all on the screen; each pick flashes its
    ///        authored outcome) → REFLECTION (touch the red flag → keep a lesson)
    ///      → CONSEQUENCE (the peer reacts; the ending follows the safePath majority).
    /// </summary>
    public class ScenarioDirector : MonoBehaviour {
        [SerializeField] ScenarioSO _legacyUnused;   // kept so old saved scenes don't error

        static readonly Color BtnBg = new Color(0.20f, 0.34f, 0.52f, 1f);
        static readonly Color CardBg = new Color(0.16f, 0.22f, 0.30f, 1f);
        static readonly Color GoBg = new Color(0.24f, 0.55f, 0.35f, 1f);
        static readonly Color SafeBg = new Color(0.22f, 0.55f, 0.32f, 1f);
        static readonly Color RiskyBg = new Color(0.78f, 0.47f, 0.18f, 1f);

        const float StandDist = 1.7f;     // the speaker ends this close — near enough to hand it over
        const float PeerDist = 2.4f;
        const float StandClear = 0.45f;
        const float EntryFar = 3.8f, EntryMid = 3.1f, EntryNear = 2.5f;

        ScenarioSO scenario;
        RoomModel room;
        PhoneDevice phone;
        SubtitleStrip subtitle;
        readonly Dictionary<string, CastActor> cast = new Dictionary<string, CastActor>();

        Vector3 learnerFlat, speakerStand, peerStand;
        float stageYaw, eyeY = 1.6f;
        List<Vector3> entryPath;
        int safePicks;
        string pageNow = "first";                       // which face of the artefact is showing
        readonly List<string> hidden = new List<string>();   // S3: what you stripped off the post

        bool clicked;
        DecisionOption picked;

        void Start() {
            scenario = ResolveScenario();
            if (scenario == null) { Debug.LogError($"[Scenario] No ScenarioSO for '{gameObject.scene.name}'."); return; }
            HidePrebuilt();          // must precede the room scan: legacy props are not obstacles
            EnsureCamera();
            EnsureEventSystem();
            RecenterLearner();
            ReadLearnerPose();
            room = RoomModel.Build(gameObject.scene, learnerFlat, transform);
            SolveStaging();
            SpawnCast();
            BuildProps();
            StartCoroutine(Run());
        }

        // ---------------------------------------------------------------- beats

        IEnumerator Run() {
            var s = Script.For(scenario.id);
            int total = (scenario.decisions?.Length ?? 0) + 3;

            // BEAT 1 — exposition. Guidance plays while they walk in; the phone only comes out
            // once they are actually here; you only get the Continue... by taking the phone.
            phone.SetStatus($"1 / {total}");
            subtitle.Set(LocaleService.Get(s.introKey));
            // Hold long enough to actually READ the line even when the clip is missing.
            float introEnds = Time.time + Mathf.Max(3f, VoiceCuePlayer.PlayAndGetLength(s.introKey) + 0.3f);

            cast.TryGetValue(s.speakerId, out var speaker);
            if (speaker != null && entryPath != null) {
                bool arrived = false;
                speaker.WalkPath(entryPath, () => arrived = true);
                yield return new WaitUntil(() => arrived);
            }
            yield return new WaitUntil(() => Time.time >= introEnds);

            // They hold it out to you, screen turned your way, showing the offer.
            SetPage("first");
            phone.PresentAt(HandPos());
            if (speaker != null) {
                speaker.Gesture(s.gesture);
                subtitle.Set(LocaleService.Get(s.openingKey));
                bool spoke = false;
                speaker.Speak(s.openingKey, () => spoke = true);
                yield return new WaitUntil(() => spoke);
                speaker.Gesture("Idle");   // the gestures are one-shots — never leave them posed
            }

            // Held out at ~1.2 m, the writing on a real phone is far too small to read — so the
            // instruction goes on the subtitle (readable) while the screen shows a green "take it"
            // bar as the visual invitation. You read it once it is in your hand.
            //
            // It is also OUT OF ARM'S REACH, so on a headset you could never poke it: he simply
            // finishes handing it over if you don't take it first. An offer you cannot decline is
            // the point — the scenario is about what you do with it, not whether you accept it.
            var takeLabel = LocaleService.Get("common_take_phone");
            subtitle.Set(takeLabel);
            bool taken = false;
            phone.ShowTakePrompt(takeLabel, () => taken = true);
            for (float t = 0f; t < 2.5f && !taken; t += Time.deltaTime) yield return null;
            yield return phone.HandOver();
            subtitle.Set(null);

            // BEATS 2..4 — decisions, entirely on the screen in your hand
            if (scenario.decisions != null) {
                for (int i = 0; i < scenario.decisions.Length; i++) {
                    phone.SetStatus($"{i + 2} / {total}");
                    if (i == s.flipPageAt) SetPage("second");
                    yield return DoDecision(scenario.decisions[i]);
                }
            }

            phone.SetStatus($"{total - 1} / {total}");
            yield return DoReflection(s);
            phone.SetStatus($"{total} / {total}");
            yield return DoConsequence(s);
            Complete();
        }

        IEnumerator DoDecision(DecisionSO d) {
            if (d == null) yield break;
            phone.SetQuestion(LocaleService.Get(d.localizationKey));   // asked ON the phone
            phone.ClearOptions();
            clicked = false; picked = null;

            var opts = new List<DecisionOption>();
            if (d.options != null) {
                foreach (var o in d.options)
                    if (o != null && (!o.trOnly || LocaleService.CurrentCode == "tr-TR")) opts.Add(o);
                if (opts.Count == 0)                                   // locale filter emptied it
                    foreach (var o in d.options) if (o != null) opts.Add(o);
            }
            // Row height comes from the count, so the Turkish four-option variant still fits the
            // handset instead of spilling its safePath option out of the bottom of the screen.
            float h = PhoneDevice.OptionHeight(opts.Count);
            var made = new List<(DecisionOption opt, Image img)>();
            foreach (var o in opts) {
                var cap = o;
                var img = phone.AddOption($"{o.letter}.  {LocaleService.Get(o.localizationKey)}",
                                          BtnBg, () => { picked = cap; clicked = true; }, h);
                made.Add((cap, img));
            }
            if (made.Count == 0) { phone.SetQuestion(null); yield break; }   // malformed data — never hang or strand
            yield return WaitForTouch();

            var ext = new Dictionary<string, object> {
                {"choice", picked.letter}, {"dc-sub-dimension", d.dcSubDimension},
                {"scenario-version", scenario.scenarioVersion}, {"locale", LocaleService.CurrentCode},
            };
            XApiClient.Emit("chose-decision-branch", $"{scenario.id}/{d.decisionId}", ext);
            if (picked.triggersReportTool) XApiClient.Emit("used-report-tool", $"{scenario.id}/reportTool", ext);

            // The pick flashes its AUTHORED outcome (no letter guessing).
            bool safe = picked.outcomeFlag == "safePath";
            if (safe) safePicks++;
            foreach (var (o, img) in made) {
                if (img == null) continue;
                var b = img.GetComponent<Button>(); if (b != null) b.interactable = false;
                img.color = o == picked ? (safe ? SafeBg : RiskyBg)
                                        : new Color(BtnBg.r, BtnBg.g, BtnBg.b, 0.32f);
            }
            if (safe) UiSfx.Chime();

            // The artefact itself answers where it can: strike the thing you just took off the
            // post, so "remove the live location" does not leave the post still announcing it.
            int strike = Script.StrikeIndex(picked.localizationKey);
            if (strike >= 0) {
                phone.StrikeLine(pageNow, strike);
                hidden.Add(picked.localizationKey);
            }
            yield return new WaitForSeconds(0.6f);

            // THE LEARNING MOMENT. A choice that changes nothing teaches nothing: ask Alex why a
            // company gives money away and he must actually fail to answer. So every option gets
            // a reaction, and the world answers before the next question is asked.
            yield return Reaction(picked.localizationKey);
            phone.ClearOptions();
        }

        /// <summary>What happened because of that choice. Convention: the reaction line for an
        /// option is its own key + "_react", so authoring one costs a CSV row and no code — and
        /// an option with no reaction authored simply plays no beat instead of breaking.</summary>
        IEnumerator Reaction(string optionKey) {
            string key = optionKey + "_react";
            string line = LocaleService.Get(key);
            if (string.IsNullOrEmpty(line) || line == key) yield break;   // none authored

            var s = Script.For(scenario.id);
            if (cast.TryGetValue(s.speakerId, out var speaker)) speaker.Gesture(s.gesture);
            subtitle.Set(line);
            // Voiced by the narrator; falls back to a reading pace when a clip is missing, so an
            // un-voiced reaction still plays as a beat rather than flashing past.
            float len = VoiceCuePlayer.PlayAndGetLength(key);
            yield return new WaitForSeconds(len > 0f ? len + 0.6f
                                                     : Mathf.Clamp(1.8f + line.Length * 0.055f, 2.5f, 7f));
            subtitle.Set(null);
            if (speaker != null) speaker.Gesture("Idle");
        }

        IEnumerator DoReflection(Script s) {
            // MARK THE TELL — by touching it. The red flag is a line on the screen you are
            // holding, so recognising it is a real, embodied act rather than a gaze accident.
            string page = pageNow;   // reflect on the face they were last looking at
            phone.ClearOptions();
            phone.SetQuestion(LocaleService.Get(
                scenario.reflection != null ? scenario.reflection.promptLocalizationKey : $"{Sid}_reflection_prompt"));

            int maxTries = scenario.reflection != null ? Mathf.Max(1, scenario.reflection.maxAttempts) : 3;
            bool marked = false, answered = false;
            int tries = 0;
            phone.SetLinesTappable(page, (isTell, index) => {
                if (isTell) { marked = true; answered = true; return; }
                StartCoroutine(phone.FlashWrong(page, index));      // only THAT line, no elimination clues
                if (++tries >= maxTries) answered = true;           // out of attempts: it gets shown
            });
            clicked = false;
            yield return WaitForTouch(() => answered, 25f);   // hints to raise the phone; never traps
            phone.ClearTappable(page);
            phone.RevealTell(page);                           // now the red flag earns its colour
            if (marked) UiSfx.Chime();
            yield return new WaitForSeconds(marked ? 0.9f : 1.6f);   // longer look when they missed it

            var lessons = new List<LessonCard>();
            if (scenario.reflection?.lessons != null)
                foreach (var l in scenario.reflection.lessons) if (l != null) lessons.Add(l);

            string chosen = "";
            if (lessons.Count > 0) {
                phone.SetQuestion(LocaleService.Get("s_reflection_keep"));
                clicked = false;
                float lh = PhoneDevice.OptionHeight(lessons.Count);
                foreach (var lesson in lessons) {
                    var id = lesson.id;
                    var title = LocaleService.Get(lesson.titleLocalizationKey);
                    if (title == lesson.titleLocalizationKey) title = null;   // S2–S4 ship body-only cards
                    var body = LocaleService.Get(lesson.bodyLocalizationKey);
                    phone.AddOption(title == null ? body : $"{title}\n{body}",
                                    CardBg, () => { chosen = id; clicked = true; }, lh);
                }
                yield return WaitForTouch();
                phone.ClearOptions();
            }
            // Emitted even when the data ships no lessons — the analyse result is the measurement
            // that matters, and dropping it silently would blank the teacher's dashboard.
            var ext = new Dictionary<string, object> {
                {"analyseCorrectOnAttempt", marked ? 1 : 0},   // did they actually find the tell?
                {"chosenLessonId", chosen}, {"locale", LocaleService.CurrentCode}
            };
            if (hidden.Count > 0) ext["hiddenItems"] = string.Join(",", hidden);   // S3: what they stripped off
            XApiClient.Emit("submitted-reflection", $"{scenario.id}/reflection", ext);
        }

        IEnumerator DoConsequence(Script s) {
            int n = scenario.decisions?.Length ?? 0;
            bool danger = n > 0 && safePicks < Mathf.CeilToInt(n / 2f + 0.01f);   // safePath majority

            if (cast.TryGetValue(s.peerId, out var peer)) peer.FaceLearner();
            phone.ClearOptions();
            // The ending is a paragraph, and it belongs on the screen like everything else you
            // read here — the subtitle strip is for what people SAY, not for the payoff text.
            string endKey = danger ? $"{Sid}_conseq_danger" : $"{Sid}_conseq_safe";
            phone.ShowMessage(LocaleService.Get(endKey));
            float len = VoiceCuePlayer.PlayAndGetLength(endKey);

            PlayerPrefs.SetInt($"dc.badge.{scenario.id}", 1); PlayerPrefs.Save();
            XApiClient.Emit("earned-badge", $"{scenario.id}/badge",
                new Dictionary<string, object> { {"scenarioId", scenario.id}, {"locale", LocaleService.CurrentCode} });
            UiSfx.Chime();

            // The way out stays greyed until the narrator has finished: this is the one line that
            // explains what your choices cost or saved, and leaving mid-sentence wastes the scenario.
            clicked = false;
            var img = phone.AddOption(LocaleService.Get("common_continue"), GoBg, () => clicked = true, 82);
            var btn = img != null ? img.GetComponent<Button>() : null;
            if (btn != null && len > 0f) {
                btn.interactable = false;
                img.color = new Color(GoBg.r, GoBg.g, GoBg.b, 0.3f);
                yield return new WaitForSeconds(len + 0.4f);
                btn.interactable = true;
                img.color = GoBg;
            }
            yield return WaitForTouch();
            phone.ClearOptions();
        }

        void Complete() {
            var loader = FindFirstObjectByType<ScenarioLoader>();
            if (loader != null) { loader.Unload(); return; }   // everything dies with the scene
            subtitle.Set(LocaleService.Get("common_end_session_message"));   // direct-play: end clean
        }

        /// <summary>Wait for a touch on the phone, nudging the learner to raise it if they are on
        /// a platform with no hands and have put it down — otherwise they would sit staring at a
        /// room with the question face-down in their hand.</summary>
        IEnumerator WaitForTouch(System.Func<bool> done = null, float timeout = 0f) {
            done ??= () => clicked;
            string hint = LocaleService.Get("common_raise_phone");
            string restore = subtitle.Body;   // never clobber whatever the beat put there
            bool hinted = false;
            float t = 0f;
            while (!done()) {
                if (timeout > 0f && (t += Time.deltaTime) >= timeout) break;
                // Only nag on platforms where the phone CAN be put away. With a real hand in a
                // headset there is nothing to raise — you just look at what you are holding.
                bool needHint = !phone.InRealHand && phone.CurrentPose != PhoneDevice.Pose.Raised;
                if (needHint != hinted) { subtitle.Set(needHint ? hint : restore); hinted = needHint; }
                yield return null;
            }
            if (hinted) subtitle.Set(restore);
        }

        string Sid => scenario.id.ToLowerInvariant();   // CSV keys are lowercase; ids are "S1"

        void SetPage(string page) { pageNow = page; phone.SetPage(page); }

        /// <summary>Where the speaker's hand is when they hold the phone out to you: arm extended
        /// your way, just below eye level — clear of their face above and of the subtitle below.</summary>
        Vector3 HandPos() {
            var toLearner = (learnerFlat - speakerStand); toLearner.y = 0f;
            var dir = toLearner.sqrMagnitude > 0.01f ? toLearner.normalized : Vector3.back;
            return speakerStand + dir * 0.55f + Vector3.up * (eyeY - 0.12f);
        }

        // ---------------------------------------------------------------- staging

        void ReadLearnerPose() {
            var cam = Camera.main;
            if (cam == null) { learnerFlat = Vector3.zero; stageYaw = 0f; return; }
            var p = cam.transform.position;
            learnerFlat = new Vector3(p.x, 0f, p.z);
            eyeY = Mathf.Clamp(p.y, 1.1f, 2.0f);
            stageYaw = cam.transform.eulerAngles.y;
        }

        /// <summary>Choose where the speaker stands, how they walk in, and where the peer waits —
        /// all validated against the room's real free space, all relative to the learner.</summary>
        void SolveStaging() {
            float camYaw = stageYaw;
            float[] bearings = { 0f, -12f, 12f, -25f, 25f, -40f, 40f, -55f, 55f };

            bool found = false;
            foreach (var b in bearings) {
                var p = learnerFlat + Quaternion.Euler(0, camYaw + b, 0) * Vector3.forward * StandDist;
                if (!room.IsFree(p, StandClear)) continue;
                speakerStand = p; stageYaw = camYaw + b; found = true; break;
            }
            if (!found) {   // learner is standing in the furniture — take the closest clear spot
                var guess = learnerFlat + Quaternion.Euler(0, camYaw, 0) * Vector3.forward * StandDist;
                if (room.TryNearestFree(guess, StandClear, 2.5f, out var near)) {
                    speakerStand = near;
                    var d = near - learnerFlat; d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) stageYaw = Quaternion.LookRotation(d).eulerAngles.y;
                } else {
                    speakerStand = guess;   // nothing fits anywhere; still play the scenario
                }
            }

            // The entry: any clear spot a few metres out that A* can actually route from — the
            // path goes AROUND the desks, which is the whole point of the room model.
            entryPath = null;
            float[] entryBearings = { 0f, -25f, 25f, -50f, 50f, -80f, 80f, -110f, 110f };
            foreach (var dist in new[] { EntryFar, EntryMid, EntryNear }) {
                foreach (var b in entryBearings) {
                    var e = learnerFlat + Quaternion.Euler(0, stageYaw + b, 0) * Vector3.forward * dist;
                    if (!room.IsFree(e, CastActor.Radius)) continue;
                    if ((e - speakerStand).magnitude < 1.5f) continue;   // too short to read as an entrance
                    var path = room.FindPath(e, speakerStand, CastActor.Radius);
                    if (path == null) continue;
                    entryPath = path;
                    break;
                }
                if (entryPath != null) break;
            }

            bool peerFound = false;
            foreach (var pd in new[] { PeerDist, 2.0f, 2.9f }) {
                foreach (var b in new[] { -38f, 38f, -55f, 55f, -22f, 22f }) {
                    var p = learnerFlat + Quaternion.Euler(0, stageYaw + b, 0) * Vector3.forward * pd;
                    if (!room.IsFree(p, StandClear)) continue;
                    if ((p - speakerStand).magnitude < 1.0f) continue;
                    if (entryPath != null && DistToPath(p) < 0.8f) continue;
                    peerStand = p; peerFound = true; break;
                }
                if (peerFound) break;
            }
            if (!peerFound)
                peerStand = learnerFlat + Quaternion.Euler(0, stageYaw - 40f, 0) * Vector3.forward * PeerDist;
        }

        float DistToPath(Vector3 p) {
            float best = float.MaxValue;
            for (int i = 1; i < entryPath.Count; i++)
                best = Mathf.Min(best, DistToSegment(p, entryPath[i - 1], entryPath[i]));
            return best;
        }

        static float DistToSegment(Vector3 p, Vector3 a, Vector3 b) {
            Vector2 pt = new Vector2(p.x, p.z), s0 = new Vector2(a.x, a.z), s1 = new Vector2(b.x, b.z);
            var d = s1 - s0;
            float len2 = d.sqrMagnitude;
            float t = len2 < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(pt - s0, d) / len2);
            return (pt - (s0 + d * t)).magnitude;
        }

        void SpawnCast() {
            if (scenario.cast == null) return;
            var s = Script.For(scenario.id);
            foreach (var c in scenario.cast) {
                if (c == null || c.characterPrefab == null) {
                    Debug.LogWarning($"[Scenario] {scenario.id}: cast prefab missing — run DC → Build Everything to relink.");
                    continue;
                }
                var inst = Instantiate(c.characterPrefab, transform);   // under SceneRoot → dies with the scene
                inst.name = c.displayName;
                bool isSpeaker = c.characterId == s.speakerId;
                inst.transform.position = isSpeaker
                    ? (entryPath != null ? entryPath[0] : speakerStand)
                    : peerStand;
                var actor = inst.AddComponent<CastActor>();
                actor.Init(c);
                actor.FaceLearner();
                cast[c.characterId] = actor;
            }
        }

        void BuildProps() {
            var subGo = new GameObject("Subtitle");
            subGo.transform.SetParent(transform, false);
            subtitle = subGo.AddComponent<SubtitleStrip>();
            subtitle.Build(learnerFlat, stageYaw, eyeY);

            var phoneGo = new GameObject("Phone", typeof(RectTransform));
            phoneGo.transform.SetParent(transform, false);
            phone = phoneGo.AddComponent<PhoneDevice>();
            var (offer, login) = Script.Phone(scenario.id);
            phone.Build(offer, login);
            phone.SetVisible(false);   // it appears when its owner takes it out, not before
        }

        // ---------------------------------------------------------------- script table

        struct Script {
            public string speakerId, peerId, introKey, openingKey, gesture;
            /// <summary>Decision index at which the screen turns over to its second page — the
            /// artefact changing under your hands IS the feedback. -1 = the phone has one page.</summary>
            public int flipPageAt;

            public static Script For(string id) => id switch {
                // S1: the offer turns into the credential page. S2: the post turns into its own
                // check results — the same beat, and the lesson S2 is actually about.
                "S1" => new Script { speakerId = "alex", peerId = "mia", introKey = "s1_intro",
                                     openingKey = "s1_alex_beat01_line1", gesture = "Look Around", flipPageAt = 1 },
                // Mia stays on Idle: her scenes are worry (a rumour) and hesitation (a photo),
                // and an 'Excited' bounce read as celebrating them.
                "S2" => new Script { speakerId = "mia", peerId = "mia", introKey = "s2_intro",
                                     openingKey = "s2_mia_beat01_line1", gesture = "Idle", flipPageAt = 1 },
                "S3" => new Script { speakerId = "mia", peerId = "mia", introKey = "s3_intro",
                                     openingKey = "s3_mia_beat01_line1", gesture = "Idle", flipPageAt = -1 },
                "S4" => new Script { speakerId = "dax", peerId = "robin", introKey = "s4_intro",
                                     openingKey = "s4_dax_beat01_line1", gesture = "Hard Head Nod", flipPageAt = -1 },
                _ => new Script { speakerId = "", peerId = "", introKey = "common_continue",
                                  openingKey = "", gesture = "", flipPageAt = -1 },
            };

            /// <summary>S3's second decision is literally "take this off the post", so the post has
            /// to lose it. Maps the chosen option to the line it strikes off. -1 = strikes nothing.</summary>
            public static int StrikeIndex(string optionKey) => optionKey switch {
                "s3_d2_item_logo" => 1,
                "s3_d2_item_house" => 2,
                "s3_d2_item_location" => 3,
                _ => -1,
            };

            /// <summary>Localisation KEYS (with a flag marking the tell), never literal text: a
            /// Turkish learner must read the red flag in Turkish, or this is a reading test.
            /// Page one is what you are shown; page two is what acting on it reveals.</summary>
            public static ((string, bool)[] first, (string, bool)[] second) Phone(string id) => id switch {
                "S1" => (new (string, bool)[] { ("s1_phone_offer_l1", false), ("s1_phone_offer_l2", false), ("s1_phone_offer_l3", false) },
                         new (string, bool)[] { ("s1_phone_login_l1", false), ("s1_phone_login_l2", true), ("s1_phone_login_l3", false) }),
                "S2" => (new (string, bool)[] { ("s2_phone_l1", false), ("s2_phone_l2", false), ("s2_phone_l3", true) },
                         new (string, bool)[] { ("s2_phone_check_l1", false), ("s2_phone_check_l2", false),
                                                ("s2_phone_check_l3", false), ("s2_phone_check_l4", true) }),
                // S3's post shows every item D2 offers to strip off it, so removing one is visible.
                "S3" => (new (string, bool)[] { ("s3_phone_l1", false), ("s3_phone_l2", false),
                                                ("s3_phone_l3", false), ("s3_phone_l4", true) }, null),
                "S4" => (new (string, bool)[] { ("s4_phone_l1", false), ("s4_phone_l2", false), ("s4_phone_l3", true) }, null),
                _ => (new (string, bool)[] { ("common_continue", false) }, null),
            };
        }

        // ---------------------------------------------------------------- infra

        ScenarioSO ResolveScenario() {
            var all = Resources.LoadAll<ScenarioSO>("Scenarios");
            foreach (var s in all) if (s != null && s.sceneName == gameObject.scene.name) return s;
            var id = gameObject.scene.name.Split('_')[0];
            foreach (var s in all) if (s != null && s.id == id) return s;
            return null;
        }

        /// <summary>Switch off the legacy baked flow — the old panel tree under SceneRoot, the
        /// static prop pedestal, and S2's kiosk screens. The kiosk PILLARS stay: they are decor,
        /// and the decor is never touched. Their Check buttons went dead when verification moved
        /// onto the phone, and a button that answers nothing is worse than no button at all —
        /// the source/date/corroboration lesson they carried now lives on the phone's second page.
        /// </summary>
        void HidePrebuilt() {
            foreach (var root in gameObject.scene.GetRootGameObjects()) {
                if (root.name.StartsWith("Prop_")) { root.SetActive(false); continue; }
                foreach (var k in root.GetComponentsInChildren<KioskCheck>(true))
                    k.gameObject.SetActive(false);
            }
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "ScenarioUI") t.gameObject.SetActive(false);
        }

        static void RecenterLearner() {
            if (UnityEngine.XR.XRSettings.isDeviceActive) return;   // a real head cannot be teleported
            var fb = FindFirstObjectByType<DesktopCameraFallback>();
            if (fb != null) fb.Recenter();
        }

        void EnsureCamera() {
            if (Camera.main == null) {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.transform.SetParent(transform, false);   // under SceneRoot: never left behind in the hub
                go.tag = "MainCamera"; go.transform.position = new Vector3(0, 1.6f, 0);
                go.AddComponent<DesktopCameraFallback>();
            }
            // A phone held 38 cm away has its near corner inside Unity's default 0.3 m near
            // plane, which slices the top off it. Nothing else here needs 0.3.
            var cam = Camera.main;
            if (cam != null && cam.nearClipPlane > 0.05f) cam.nearClipPlane = 0.05f;
        }

        void EnsureEventSystem() {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetParent(transform, false);   // direct-play only; dies with the scene
        }
    }
}
