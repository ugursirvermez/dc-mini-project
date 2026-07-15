// Assets/_Project/Scripts/Runtime/Stations/QuestHubUI.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Quest Hub station: four scenario cards (Btn_Card_0..3). Choosing one shows the consent
    /// panel first, then loads the scenario additively. Scenario assets are resolved from
    /// Resources/Scenarios if the serialized array is empty, and every failure branch logs —
    /// a card click can never fail silently. See _shared_frame.md §Station 3.
    /// </summary>
    public class QuestHubUI : StationUiBase {
        [SerializeField] ScenarioSO[] scenarios;

        ScenarioLoader loader;
        ConsentPanelUI consent;

        void Start() {
            // Editor serialization can leave stale/null slots — ANY null triggers the fallback.
            bool needFallback = scenarios == null || scenarios.Length == 0;
            if (!needFallback)
                foreach (var s in scenarios) if (s == null) { needFallback = true; break; }
            if (needFallback) {
                scenarios = Resources.LoadAll<ScenarioSO>("Scenarios");
                System.Array.Sort(scenarios, (a, b) => string.CompareOrdinal(a.id, b.id));
                Debug.Log($"[DC] QuestHub: loaded {scenarios.Length} scenario(s) from Resources fallback.");
            }
            loader = FindFirstObjectByType<ScenarioLoader>();
            consent = FindFirstObjectByType<ConsentPanelUI>(FindObjectsInactive.Include);
            if (loader == null) Debug.LogError("[DC] QuestHub: ScenarioLoader missing in scene!");
            for (int i = 0; i < 4; i++) {
                int idx = i;
                Wire($"Btn_Card_{idx}", () => Choose(idx));
            }
            Wire("Btn_EndSession", EndSession);
            RefreshBadges();
        }

        void OnEnable() { RefreshBadges(); }   // re-runs when returning from a scenario

        /// <summary>Completed scenarios get a green card + check mark (badge, ethics item 8).</summary>
        void RefreshBadges() {
            if (scenarios == null) return;
            for (int i = 0; i < 4 && i < scenarios.Length; i++) {
                if (scenarios[i] == null) continue;
                if (PlayerPrefs.GetInt($"dc.badge.{scenarios[i].id}", 0) != 1) continue;
                var b = FindButton($"Btn_Card_{i}");
                if (b == null) continue;
                if (b.targetGraphic is Image img) img.color = new Color(0.18f, 0.42f, 0.28f);
                var loc = b.GetComponentInChildren<LocalizedTMP>(true);
                if (loc != null && loc.suffix.Length == 0) { loc.suffix = "  ✓"; loc.Refresh(); }
            }
        }

        /// <summary>"Good work — see you next time." No UI shame; cards simply close.</summary>
        void EndSession() {
            VoiceCuePlayer.Play("common_end_session_message");
            XApiClient.Emit("ended-session", "hub/endSession",
                new Dictionary<string, object> { {"locale", LocaleService.CurrentCode} });
            for (int i = 0; i < 4; i++) {
                var b = FindButton($"Btn_Card_{i}");
                if (b != null) b.interactable = false;
            }
            foreach (var loc in GetComponentsInChildren<LocalizedTMP>(true)) {
                if (loc.key == "hub_questhub_prompt") {
                    loc.key = "common_end_session_message";
                    loc.Refresh();
                    break;
                }
            }
        }

        void Choose(int index) {
            if (scenarios == null || index >= scenarios.Length || scenarios[index] == null) {
                Debug.LogWarning($"[DC] QuestHub: no scenario for card {index} " +
                                 $"(have {(scenarios != null ? scenarios.Length : 0)}).");
                return;
            }
            if (loader == null) {
                Debug.LogError("[DC] QuestHub: cannot load — ScenarioLoader missing.");
                return;
            }
            var s = scenarios[index];
            Debug.Log($"[DC] QuestHub: card {index} → {s.id} ({s.sceneName})");
            if (consent != null) consent.Show(s, () => loader.Load(s));
            else loader.Load(s);
        }
    }
}
