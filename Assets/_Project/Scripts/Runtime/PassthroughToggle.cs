// Assets/_Project/Scripts/Runtime/PassthroughToggle.cs
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DC.Runtime {
    /// <summary>
    /// Binds the right controller B button to the Meta Passthrough toggle.
    /// Counter tracks per-scene invocations; S4SafeguardingWatcher reads it.
    /// </summary>
    public class PassthroughToggle : MonoBehaviour {
        [SerializeField] MonoBehaviour metaPassthroughLayer;  // OVRPassthroughLayer (loose ref to avoid Meta SDK compile dependency here)
        [SerializeField] AudioSource cueSound;
        [SerializeField] float hapticDuration = 0.1f;

        bool isOn = true;
        public int PerSceneToggleCount { get; private set; }

        void Update() {
            // Editor / WebGL fallback: keyboard B. On-device, wire the real OVR B-button
            // binding (OVRInput.RawButton.B) or an XRI InputActionReference in the prefab.
            if (OVRInputProxy.GetDown_RightSecondaryButton()) {
                Toggle();
            }
        }

        public void Toggle() {
            isOn = !isOn;
            PerSceneToggleCount++;

            if (metaPassthroughLayer != null) {
                // Reflection to avoid direct Meta SDK dependency in this file.
                var prop = metaPassthroughLayer.GetType().GetProperty("hidden");
                prop?.SetValue(metaPassthroughLayer, !isOn);
            }
            if (cueSound != null) cueSound.Play();
            OVRInputProxy.SendHaptic_RightHand(0.5f, hapticDuration);

            SafetyNet.Instance?.RaisePassthroughToggle(isOn);
        }

        public void ResetPerSceneCounter() { PerSceneToggleCount = 0; }
    }

    /// <summary>Tiny abstraction so this repo compiles/runs without the Meta XR binding wired.</summary>
    static class OVRInputProxy {
        public static bool GetDown_RightSecondaryButton() {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.B);
#endif
        }
        public static void SendHaptic_RightHand(float amplitude, float durationSeconds) {
            // Real Meta binding: OVRInput.SetControllerVibration(...) — wired at scene setup.
        }
    }
}
