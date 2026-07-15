// Assets/_Project/Scripts/Runtime/Stations/ReportToolUI.cs
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DC.Runtime {
    /// <summary>
    /// Always-on in-world report flow (the "reporting" pillar). Y key (editor/WebGL) or the
    /// left controller Y button toggles it; a reason emits used-report-tool and closes.
    /// Lives on a SafetyOverlay canvas that stays reachable during scenarios.
    /// See Docs/06_ETHICAL_PREFLIGHT.md item 5.
    /// </summary>
    public class ReportToolUI : StationUiBase {
        GameObject panel;

        void Awake() {
            var t = transform.Find("ReportPanel");
            panel = t != null ? t.gameObject : null;
            Wire("Btn_Reason_harassment", () => Report("harassment"));
            Wire("Btn_Reason_misinformation", () => Report("misinformation"));
            Wire("Btn_Reason_personal_data", () => Report("personal_data"));
            Wire("Btn_Close", Close);
            if (panel != null) panel.SetActive(false);
        }

        void Update() {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.yKey.wasPressedThisFrame) Toggle();
#endif
        }

        public void Toggle() { if (panel != null) panel.SetActive(!panel.activeSelf); }
        public void Close() { if (panel != null) panel.SetActive(false); }

        void Report(string reason) {
            XApiClient.Emit("used-report-tool", $"safetyNet/reportTool/{reason}",
                new Dictionary<string, object> {
                    {"choice", reason},
                    {"locale", LocaleService.CurrentCode},
                });
            Close();
        }
    }
}
