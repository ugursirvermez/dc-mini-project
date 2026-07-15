// Assets/_Project/Scripts/Runtime/ScenarioLoader.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Loads and unloads scenario scenes additively. SafetyNet + XApiClient
    /// persist across the transition.
    /// </summary>
    public class ScenarioLoader : MonoBehaviour {
        [SerializeField] QuestManager quest;

        string activeScene;
        bool loading;
        GameObject hubUi, hubEnv;

        void Awake() {
            hubUi = GameObject.Find("HubUI");
            hubEnv = GameObject.Find("HubEnvironment");
        }

        public void Load(ScenarioSO scenario) {
            if (scenario == null) return;
            if (loading || !string.IsNullOrEmpty(activeScene)) {
                Debug.LogWarning($"[ScenarioLoader] '{activeScene}' is still running — ignoring request for {scenario.id}.");
                return;   // reentry guard: no stacking scenario scenes
            }

            // Start the load FIRST — commit no state until we know the scene exists,
            // otherwise a missing scene would hide the hub forever and wedge the guard.
            var op = SceneManager.LoadSceneAsync(scenario.sceneName, LoadSceneMode.Additive);
            if (op == null) {
                Debug.LogError($"[ScenarioLoader] Scene '{scenario.sceneName}' not in Build Settings.");
                return;   // hub untouched, guard untouched — learner can pick another card
            }

            loading = true;
            activeScene = scenario.sceneName;
            quest?.AdvanceTo(QuestManager.State.Scenario);
            Debug.Log($"[DC] Loading scenario {scenario.id} ({scenario.sceneName})…");
            if (hubUi != null) hubUi.SetActive(false);    // hide hub UI + room while inside
            if (hubEnv != null) hubEnv.SetActive(false);

            XApiClient.Emit("selected-scenario", "hub/questHub",
                new Dictionary<string, object> {
                    {"scenarioId", scenario.id},
                    {"locale", LocaleService.CurrentCode}
                });

            op.completed += _ => { loading = false; OnLoaded(scenario); };
        }

        void OnLoaded(ScenarioSO scenario) {
            var root = GameObject.Find(scenario.rootObjectName);
            if (root != null) root.SetActive(true);
        }

        public void Unload() {
            if (loading) {
                Debug.LogWarning("[ScenarioLoader] A scenario is still loading — Unload ignored.");
                return;   // never orphan a scene that finishes loading after we forgot it
            }
            if (string.IsNullOrEmpty(activeScene)) return;
            SceneManager.UnloadSceneAsync(activeScene);
            activeScene = null;
            if (hubUi != null) hubUi.SetActive(true);    // restore hub on return
            if (hubEnv != null) hubEnv.SetActive(true);
            quest?.AdvanceTo(QuestManager.State.QuestHub);
        }
    }
}
