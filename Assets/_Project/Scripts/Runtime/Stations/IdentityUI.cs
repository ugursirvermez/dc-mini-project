// Assets/_Project/Scripts/Runtime/Stations/IdentityUI.cs
using System.Collections.Generic;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Identity station: pick a neutral display name (real names forbidden by policy).
    /// Self-wires the six preset-name buttons + Continue. Emits edited-identity.
    /// See _shared_frame.md §Station 2.
    /// </summary>
    public class IdentityUI : StationUiBase {
        static readonly string[] Names = { "Bee", "Fox", "Star", "River", "Comet", "Sunrise" };

        HubFlowController flow;

        void Start() {
            flow = GetComponentInParent<HubFlowController>();
            foreach (var n in Names) {
                var alias = n;
                WireChoice($"Btn_Name_{alias}", "name",
                    () => PlayerPrefs.SetString("dc.learner.alias", alias));
            }
            Wire("Btn_Continue", Continue);
        }

        void Continue() {
            XApiClient.Emit("edited-identity", "hub/identity",
                new Dictionary<string, object> {
                    {"displayNameSource", "preset"},
                    {"avatarPaletteHash", PlayerPrefs.GetString("dc.learner.alias", "learner")},
                });
            flow?.ShowQuestHub();
        }
    }
}
