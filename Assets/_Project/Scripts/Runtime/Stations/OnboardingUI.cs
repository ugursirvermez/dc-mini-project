// Assets/_Project/Scripts/Runtime/Stations/OnboardingUI.cs
using System.Collections.Generic;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Onboarding station: language choice, passthrough rehearsal, comfort profile.
    /// Self-wires named child buttons. Emits started-onboarding on continue.
    /// See _shared_frame.md §Station 1.
    /// </summary>
    public class OnboardingUI : StationUiBase {
        HubFlowController flow;
        string comfort = "standing";
        bool passthroughTested;

        void Start() {
            flow = GetComponentInParent<HubFlowController>();
            bool tr = LocaleService.CurrentCode == "tr-TR";
            WireChoice("Btn_EN", "locale", () => LocaleService.SetLocale("en-US"), selectedByDefault: !tr);
            WireChoice("Btn_TR", "locale", () => LocaleService.SetLocale("tr-TR"), selectedByDefault: tr);
            WireChoice("Btn_Sit", "comfort", () => PickComfort("sitting"));
            WireChoice("Btn_Stand", "comfort", () => PickComfort("standing"), selectedByDefault: true);
            WireChoice("Btn_Vignette", "comfort", () => PickComfort("standing-vignette"));
            Wire("Btn_Continue", Continue);

            var sn = SafetyNet.Instance;
            if (sn != null) sn.OnPassthroughToggle += _ => { passthroughTested = true; VoiceCuePlayer.Play("hub_onboarding_passthrough_ok"); };

            VoiceCuePlayer.Play("hub_onboarding_welcome");   // narrator greeting
        }

        void PickComfort(string profile) {
            comfort = profile;
            PlayerPrefs.SetString("dc.comfort", profile);
        }

        void Continue() {
            XApiClient.Emit("started-onboarding", "hub/onboarding",
                new Dictionary<string, object> {
                    {"preferredLocale", LocaleService.CurrentCode},
                    {"comfortProfile", comfort},
                    {"passthroughToggleTested", passthroughTested},
                });
            flow?.ShowIdentity();
        }
    }
}
