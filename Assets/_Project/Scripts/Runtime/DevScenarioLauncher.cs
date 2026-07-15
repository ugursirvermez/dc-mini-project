// Assets/_Project/Scripts/Runtime/DevScenarioLauncher.cs
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Editor/WebGL dev shortcut: number keys 1–4 load scenarios S1–S4 additively from the
    /// Hub, key 0 unloads the current one. Harmless on device (no keyboard → no-op). Lets you
    /// click through a scenario without wiring the Quest Hub buttons yet.
    /// </summary>
    public class DevScenarioLauncher : MonoBehaviour {
        [SerializeField] ScenarioLoader loader;
        [SerializeField] ScenarioSO[] scenarios;

        void Start() {
            if (loader == null) loader = FindFirstObjectByType<ScenarioLoader>();
            bool needFallback = scenarios == null || scenarios.Length == 0;
            if (!needFallback)
                foreach (var s in scenarios) if (s == null) { needFallback = true; break; }
            if (needFallback) {
                scenarios = Resources.LoadAll<ScenarioSO>("Scenarios");
                System.Array.Sort(scenarios, (a, b) => string.CompareOrdinal(a.id, b.id));
            }
        }

        void Update() {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null || loader == null || scenarios == null) return;
            for (int i = 0; i < scenarios.Length && i < 9; i++) {
                if (kb[Key.Digit1 + i].wasPressedThisFrame && scenarios[i] != null) {
                    loader.Load(scenarios[i]);
                }
            }
            if (kb.digit0Key.wasPressedThisFrame) loader.Unload();
#endif
        }
    }
}
