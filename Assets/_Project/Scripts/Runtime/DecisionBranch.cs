// Assets/_Project/Scripts/Runtime/DecisionBranch.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Three-choice branch — the atomic gameplay unit inside every scenario.
    /// Reads a DecisionSO, lays out 3 or 4 panels, emits xAPI on selection.
    /// </summary>
    public class DecisionBranch : MonoBehaviour {
        [SerializeField] DecisionSO decision;
        [SerializeField] ScenarioSO scenario;
        [SerializeField] Transform panelContainer;
        [SerializeField] GameObject panelPrefab;

        public UnityEvent<DecisionOption> OnOptionSelected;

        public DecisionSO Decision => decision;
        public void Configure(DecisionSO d, ScenarioSO s) { decision = d; scenario = s; }

        void Start() {
            if (decision == null || decision.options == null) {
                Debug.LogError("[DecisionBranch] Missing DecisionSO.");
                enabled = false; return;
            }
            LayoutPanels();
        }

        void LayoutPanels() {
            if (panelContainer == null) {
                var t = transform.Find("PanelContainer");
                if (t != null) panelContainer = t;
            }
            if (panelContainer == null || panelPrefab == null) {
                Debug.LogWarning($"[DecisionBranch] {name}: missing panelContainer/panelPrefab — no options shown.");
                return;
            }
            for (int i = 0; i < decision.options.Length; i++) {
                var opt = decision.options[i];
                if (opt.trOnly && LocaleService.CurrentCode != "tr-TR") continue;   // cultural adaptation
                var panel = Instantiate(panelPrefab, panelContainer);
                var presenter = panel.GetComponent<DecisionPanelPresenter>();
                if (presenter == null) {
                    Debug.LogError("[DecisionBranch] panelPrefab has no DecisionPanelPresenter.");
                    continue;
                }
                presenter.Bind(opt, () => OnChoice(opt));
            }
        }

        public void OnChoice(DecisionOption chosen) {
            var ext = new Dictionary<string, object> {
                {"choice", chosen.letter},
                {"dc-sub-dimension", decision.dcSubDimension},
                {"scenario-version", scenario != null ? scenario.scenarioVersion : "r1"},
                {"locale", LocaleService.CurrentCode}
            };
            if (chosen.extraExtensionKeys != null) {
                foreach (var k in chosen.extraExtensionKeys) ext[k] = true;
            }

            XApiClient.Emit("chose-decision-branch",
                $"{scenario?.id ?? "S?"}/{decision.decisionId}", ext);

            if (chosen.triggersReportTool) {
                XApiClient.Emit("used-report-tool",
                    $"{scenario?.id ?? "S?"}/reportTool", ext);
            }

            OnOptionSelected?.Invoke(chosen);
        }
    }
}
