// Assets/_Project/Scripts/Runtime/ReportTool.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace DC.Runtime {
    /// <summary>
    /// 3-tap in-world report flow. Bound to Left Y or Left Trigger.
    /// Emits used-report-tool xAPI statement on confirm.
    /// See Docs/03_ASSETS/UI_Kit.md §Report tool UI.
    /// </summary>
    public class ReportTool : MonoBehaviour {
        [SerializeField] GameObject panel1_ReasonPicker;
        [SerializeField] GameObject panel2_DetailPicker;
        [SerializeField] GameObject panel3_Confirmation;
        [SerializeField] AudioSource openSound;

        public UnityEvent<string> OnReportSubmitted;  // arg: reason id

        int step = 0;
        string selectedReason;

        public void Open() {
            if (openSound != null) openSound.Play();
            step = 1;
            SetPanels(true, false, false);
        }

        public void PickReason(string reasonId) {
            selectedReason = reasonId;
            step = 2;
            SetPanels(false, true, false);
        }

        public void ConfirmDetail(string detailId) {
            step = 3;
            SetPanels(false, false, true);
            var ext = new Dictionary<string, object> {
                {"choice", selectedReason},
                {"locale", LocaleService.CurrentCode}
            };
            XApiClient.Emit("used-report-tool", $"safetyNet/reportTool/{selectedReason}/{detailId}", ext);
            OnReportSubmitted?.Invoke(selectedReason);
            Invoke(nameof(Close), 1.5f);
        }

        public void Close() {
            step = 0;
            SetPanels(false, false, false);
        }

        void SetPanels(bool a, bool b, bool c) {
            if (panel1_ReasonPicker != null) panel1_ReasonPicker.SetActive(a);
            if (panel2_DetailPicker  != null) panel2_DetailPicker.SetActive(b);
            if (panel3_Confirmation  != null) panel3_Confirmation.SetActive(c);
        }
    }
}
