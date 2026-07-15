// Assets/_Project/Scripts/Runtime/Stations/ConsentPanelUI.cs
using System;
using UnityEngine;
using UnityEngine.UI;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Per-scenario consent dialogue with granular toggles for voice / gaze / scene-mesh data.
    /// Ethical checklist item 4; the "consent" pillar. Default: mesh on, voice/gaze off.
    /// The panel starts inactive (set by the builder); initialisation is lazy so Show() works
    /// on first call — Awake must NOT deactivate the object (that hid the panel forever).
    /// See Docs/06_ETHICAL_PREFLIGHT.md item 4.
    /// </summary>
    public class ConsentPanelUI : StationUiBase {
        ConsentGate gate;
        Toggle voiceToggle, gazeToggle, meshToggle;
        Action onGrant;
        bool initialised;

        void EnsureInit() {
            if (initialised) return;
            initialised = true;
            gate = FindFirstObjectByType<ConsentGate>();
            voiceToggle = FindToggle("Toggle_Voice");
            gazeToggle = FindToggle("Toggle_Gaze");
            meshToggle = FindToggle("Toggle_Mesh");
            Wire("Btn_Grant", Grant);
            Wire("Btn_Cancel", () => gameObject.SetActive(false));
        }

        public void Show(ScenarioSO scenario, Action grantCallback) {
            EnsureInit();
            onGrant = grantCallback;
            if (meshToggle != null) meshToggle.isOn = true;   // required for MRUK
            if (voiceToggle != null) voiceToggle.isOn = false;
            if (gazeToggle != null) gazeToggle.isOn = false;
            gameObject.SetActive(true);
        }

        void Grant() {
            if (gate != null) {
                gate.SetVoice(voiceToggle != null && voiceToggle.isOn);
                gate.SetGaze(gazeToggle != null && gazeToggle.isOn);
                gate.SetMesh(meshToggle == null || meshToggle.isOn);
            }
            gameObject.SetActive(false);
            onGrant?.Invoke();
        }
    }
}
