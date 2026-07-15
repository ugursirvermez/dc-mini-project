// Assets/_Project/Scripts/Runtime/WebGLShim.cs
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Under UNITY_WEBGL, activate a first-person controller mounted on PlayerRig
    /// and stub out Meta XR components (they have no WebGL driver — this includes the
    /// Meta Avatars entity, replaced by a static placeholder). Same scenes, mouse+keyboard.
    /// </summary>
    public class WebGLShim : MonoBehaviour {
#if UNITY_WEBGL
        [SerializeField] GameObject firstPersonControllerPrefab;
        [SerializeField] GameObject playerRig;

        void Awake() {
            if (playerRig == null) playerRig = GameObject.Find("PlayerRig");
            if (firstPersonControllerPrefab != null && playerRig != null) {
                Instantiate(firstPersonControllerPrefab, playerRig.transform);
            }
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) {
                var typeName = mb.GetType().FullName;
                if (typeName != null && (typeName.StartsWith("Oculus.") || typeName.StartsWith("Meta."))) {
                    mb.enabled = false;
                }
            }
        }
#endif
    }
}
