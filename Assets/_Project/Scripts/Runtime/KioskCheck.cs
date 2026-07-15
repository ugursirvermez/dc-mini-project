// Assets/_Project/Scripts/Runtime/KioskCheck.cs
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DC.Runtime {
    /// <summary>
    /// S2 fact-check kiosk (source / date / corroboration). Clicking "Check" turns the kiosk
    /// green, swaps the button label to "Checked ✓", and emits a verified-source xAPI
    /// statement — the library's core verification interaction.
    /// </summary>
    public class KioskCheck : MonoBehaviour {
        public string kioskId;                       // "source" | "date" | "corroboration"

        static readonly Color DoneColor = new Color(0.24f, 0.62f, 0.38f, 1f);
        bool done;

        void Start() {
            var btn = GetComponentInChildren<Button>(true);
            if (btn != null) btn.onClick.AddListener(() => Check(btn));
        }

        void Check(Button btn) {
            if (done) return;
            done = true;
            UiSfx.Chime();
            if (btn.targetGraphic is Image img) img.color = DoneColor;
            var label = btn.GetComponentInChildren<TMP_Text>();
            if (label != null) {
                var loc = label.GetComponent<LocalizedTMP>();
                if (loc != null) loc.key = "s2_kiosk_done";
                label.text = LocaleService.Get("s2_kiosk_done");
            }
            XApiClient.Emit("verified-source", $"S2/kiosk/{kioskId}",
                new Dictionary<string, object> {
                    {"choice", kioskId},
                    {"locale", LocaleService.CurrentCode},
                });
        }
    }
}
