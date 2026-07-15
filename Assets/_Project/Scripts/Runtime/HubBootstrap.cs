// Assets/_Project/Scripts/Runtime/HubBootstrap.cs
using System.Collections.Generic;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Attached to a root GameObject in 00_Hub.unity. Wires up initialisation:
    /// SafetyNet, XApiClient, LocaleService. Emits started-hub xAPI on ready.
    /// </summary>
    public class HubBootstrap : MonoBehaviour {
        [SerializeField] SafetyNet safetyNet;
        [SerializeField] XApiClient xApiClient;

        void Start() {
            EnsureCamera();

            // Ensure singletons are alive (they DontDestroyOnLoad themselves).
            if (safetyNet == null) safetyNet = FindFirstObjectByType<SafetyNet>();
            if (xApiClient == null) xApiClient = FindFirstObjectByType<XApiClient>();

            LocaleService.Initialise();

            // Emit an entry-point statement so the LRS sees session start.
            XApiClient.Emit("started-hub", "hub/entry",
                new Dictionary<string, object> {
                    {"locale", LocaleService.CurrentCode}
                });
        }

        /// <summary>The hub's camera lives inside the OVRCameraRig prefab, so a Meta-free build
        /// (the WebGL one — the Meta SDK cannot compile for it) opens onto a black screen with no
        /// Camera.main at all. Nothing else in the hub survives that, so put one back.</summary>
        static void EnsureCamera() {
            if (Camera.main != null) return;
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0, 1.6f, 0);
            go.AddComponent<DesktopCameraFallback>();
            Debug.Log("[DC] No camera in the hub (Meta rig absent) — created a desktop fallback camera.");
        }
    }
}
