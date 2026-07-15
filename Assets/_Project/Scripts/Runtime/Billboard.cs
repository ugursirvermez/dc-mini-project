// Assets/_Project/Scripts/Runtime/Billboard.cs
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Keeps a world-space label/canvas facing the camera so its text is always readable
    /// (never mirrored). Aligning forward with the camera's forward is the correct orientation
    /// for UGUI — its front (+Z) face then points the way the camera looks.
    /// </summary>
    public class Billboard : MonoBehaviour {
        Transform cam;

        void LateUpdate() {
            if (cam == null) {
                if (Camera.main == null) return;
                cam = Camera.main.transform;
            }
            transform.forward = cam.forward;
        }
    }
}
