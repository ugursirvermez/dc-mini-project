// Assets/_Project/Scripts/Runtime/WorldCanvasCameraBinder.cs
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Binds a world-space Canvas to the main camera at runtime so mouse/ray clicks
    /// resolve in Editor and WebGL. On Quest the XR ray interactor drives the same UI.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class WorldCanvasCameraBinder : MonoBehaviour {
        void Start() {
            var c = GetComponent<Canvas>();
            if (c.renderMode == RenderMode.WorldSpace && c.worldCamera == null && Camera.main != null)
                c.worldCamera = Camera.main;
        }
    }
}
