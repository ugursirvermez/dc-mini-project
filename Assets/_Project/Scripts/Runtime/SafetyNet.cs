// Assets/_Project/Scripts/Runtime/SafetyNet.cs
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DC.Runtime {
    /// <summary>
    /// DontDestroyOnLoad singleton hosting the four always-on affordances:
    /// passthrough toggle, in-world report tool, identity reset, consent re-affirm.
    /// See Docs/02_SCENARIOS/_shared_frame.md §Always-on safety net.
    /// </summary>
    public class SafetyNet : MonoBehaviour {
        public static SafetyNet Instance { get; private set; }

        public PassthroughToggle Passthrough;
        public ReportTool Report;
        public ConsentGate Consent;

        /// <summary>Fires whenever the passthrough state toggles; used by S4 safeguarding.</summary>
        public System.Action<bool> OnPassthroughToggle;

        void Awake() {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            // Reset per-scene state; keep bindings intact.
            if (Passthrough != null) Passthrough.ResetPerSceneCounter();
        }

        public void RaisePassthroughToggle(bool isOn) {
            OnPassthroughToggle?.Invoke(isOn);
        }
    }
}
