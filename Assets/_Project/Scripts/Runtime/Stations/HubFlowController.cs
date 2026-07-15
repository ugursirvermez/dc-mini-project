// Assets/_Project/Scripts/Runtime/Stations/HubFlowController.cs
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Drives the shared-frame station sequence: Onboarding → Identity → QuestHub.
    /// Lives on the HubUI canvas; finds its three child panels by name.
    /// See Docs/02_SCENARIOS/_shared_frame.md.
    /// </summary>
    public class HubFlowController : MonoBehaviour {
        GameObject onboardingPanel, identityPanel, questHubPanel;
        QuestManager quest;

        void Start() {
            LocaleService.Initialise();
            onboardingPanel = FindChild("OnboardingPanel");
            identityPanel = FindChild("IdentityPanel");
            questHubPanel = FindChild("QuestHubPanel");
            quest = FindFirstObjectByType<QuestManager>();
            ShowOnboarding();
        }

        GameObject FindChild(string n) {
            var t = transform.Find(n);
            return t != null ? t.gameObject : null;
        }

        public void ShowOnboarding() => Set(onboardingPanel, identityPanel, questHubPanel);

        public void ShowIdentity() {
            quest?.AdvanceTo(QuestManager.State.Identity);
            Set(identityPanel, onboardingPanel, questHubPanel);
            VoiceCuePlayer.Play("hub_identity_prompt");
        }

        public void ShowQuestHub() {
            quest?.AdvanceTo(QuestManager.State.QuestHub);
            Set(questHubPanel, onboardingPanel, identityPanel);
            VoiceCuePlayer.Play("hub_questhub_prompt");
        }

        static void Set(GameObject show, params GameObject[] hide) {
            if (show != null) show.SetActive(true);
            foreach (var h in hide) if (h != null) h.SetActive(false);
        }
    }
}
