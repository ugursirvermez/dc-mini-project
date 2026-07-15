// Assets/_Project/Scripts/Runtime/Scenario/SubtitleStrip.cs
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DC.Runtime {
    /// <summary>
    /// The ONLY thing left floating in the air. Everything interactive lives on the phone in
    /// your hand; this is just a caption — what the character is saying, or a line of guidance
    /// before you have the phone. It is read, never touched, so it carries no raycaster.
    ///
    /// Sits on the speaker's bearing, low: reading it never means looking away from them, it
    /// never covers their face, and — critically — it sits well BELOW the phone they hold out
    /// (chest height, 1.2 m away, nearer than this strip), which would otherwise punch an opaque
    /// hole through the middle of every caption line.
    /// </summary>
    public class SubtitleStrip : MonoBehaviour {
        const float Dist = 1.5f;

        TMP_Text text;
        GameObject panel;

        /// <summary>What is on the strip right now, so a transient hint can put it back.</summary>
        public string Body { get; private set; }

        public void Build(Vector3 learnerFlat, float stageYaw, float eyeY) {
            transform.SetPositionAndRotation(learnerFlat, Quaternion.Euler(0, stageYaw, 0));

            var go = new GameObject("Caption", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.AddComponent<Billboard>();
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(900, 150);
            rt.localScale = Vector3.one * 0.001f;
            rt.localPosition = new Vector3(0f, eyeY - 0.58f, Dist);   // -17°..-23°: clear of the held-out phone
            go.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.08f, 0.82f);

            text = Label(rt, 30);
            panel = go;
            Set(null);
        }

        public void Set(string body) {
            Body = body;
            bool on = !string.IsNullOrEmpty(body);
            if (text != null) text.text = on ? body : "";
            if (panel != null) panel.SetActive(on);   // no empty dark bar hanging in the room
        }

        static TMP_Text Label(RectTransform parent, float size) {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16, 12); rt.offsetMax = new Vector2(-16, -12);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = size; tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
            tmp.enableAutoSizing = true; tmp.fontSizeMax = size; tmp.fontSizeMin = size * 0.55f;
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            return tmp;
        }
    }
}
