// Assets/_Project/Scripts/Runtime/DesktopCameraFallback.cs
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DC.Runtime {
    /// <summary>
    /// When no XR device is active (desktop editor / WebGL), lifts the camera rig to eye
    /// height and provides right-mouse-drag look + WASD movement so the hub and scenario
    /// UIs are actually in view. Disables itself when a headset is driving the camera.
    /// </summary>
    public class DesktopCameraFallback : MonoBehaviour {
        [SerializeField] float eyeHeight = 1.6f;
        [SerializeField] float moveSpeed = 2.5f;
        [SerializeField] float lookSensitivity = 0.15f;

        float yaw, pitch;

        void Start() {
            if (UnityEngine.XR.XRSettings.isDeviceActive) { enabled = false; return; }
            Recenter();
        }

        /// <summary>Snap back to the designed viewpoint (origin, eye height, facing +Z) and
        /// reset the internal look state so the next mouse drag continues from there.
        /// Scenarios call this on load so the learner always starts at the authored spot.</summary>
        public void Recenter() {
            yaw = 0f; pitch = 0f;
            transform.position = new Vector3(0, eyeHeight, 0);
            transform.rotation = Quaternion.identity;
        }

        void Update() {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            var kb = Keyboard.current;

            if (mouse != null && mouse.rightButton.isPressed) {
                var d = mouse.delta.ReadValue() * lookSensitivity;
                yaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            }

            if (kb != null) {
                var fwd = transform.forward; fwd.y = 0; fwd.Normalize();
                var right = transform.right; right.y = 0; right.Normalize();
                var move = Vector3.zero;
                if (kb.wKey.isPressed) move += fwd;
                if (kb.sKey.isPressed) move -= fwd;
                if (kb.aKey.isPressed) move -= right;
                if (kb.dKey.isPressed) move += right;
                if (move.sqrMagnitude > 0.01f)
                    transform.position += move.normalized * moveSpeed * Time.deltaTime;
            }
#endif
        }
    }
}
