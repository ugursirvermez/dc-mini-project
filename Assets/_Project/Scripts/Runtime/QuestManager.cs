// Assets/_Project/Scripts/Runtime/QuestManager.cs
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Finite state machine across the five hub stations.
    /// Refuses to award badges without a completed Reflection transition.
    /// </summary>
    public class QuestManager : MonoBehaviour {
        public enum State { Onboarding, Identity, QuestHub, Scenario, Reflection, Complete }
        public State Current { get; private set; } = State.Onboarding;

        public bool AdvanceTo(State next) {
            if (!IsValidTransition(Current, next)) {
                Debug.LogWarning($"[QuestManager] Illegal transition {Current} → {next}");
                return false;
            }
            Current = next;
            return true;
        }

        static bool IsValidTransition(State from, State to) {
            return from switch {
                State.Onboarding => to == State.Identity,
                State.Identity   => to == State.QuestHub,
                State.QuestHub   => to == State.Scenario,
                State.Scenario   => to == State.Reflection,
                State.Reflection => to == State.QuestHub || to == State.Complete,
                _ => false
            };
        }
    }
}
