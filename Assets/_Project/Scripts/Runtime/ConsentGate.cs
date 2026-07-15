// Assets/_Project/Scripts/Runtime/ConsentGate.cs
using UnityEngine;
using UnityEngine.Events;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Per-scenario consent gate. Re-affirms the three granular toggles
    /// (voice / gaze / mesh) before the scenario is loadable.
    /// </summary>
    public class ConsentGate : MonoBehaviour {
        [SerializeField] ConsentPolicy policy;
        public UnityEvent OnGranted;
        public UnityEvent OnDeclined;

        public bool VoiceGranted { get; private set; }
        public bool GazeGranted { get; private set; }
        public bool MeshGranted { get; private set; } = true;

        void OnEnable() {
            if (policy != null) {
                VoiceGranted = policy.defaultVoiceEnabled;
                GazeGranted = policy.defaultGazeTrackingEnabled;
                MeshGranted = policy.defaultMeshCaptureEnabled;
            }
        }

        public void SetVoice(bool v) => VoiceGranted = v;
        public void SetGaze(bool v) => GazeGranted = v;
        public void SetMesh(bool v) => MeshGranted = v;

        public void Grant() => OnGranted?.Invoke();
        public void Decline() => OnDeclined?.Invoke();
    }
}
