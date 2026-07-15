// Assets/_Project/Scripts/Runtime/Data/ConsentPolicy.cs
using UnityEngine;

namespace DC.Data {
    [CreateAssetMenu(fileName = "ConsentPolicy", menuName = "DC/Consent Policy", order = 60)]
    public class ConsentPolicy : ScriptableObject {
        [Header("Identity")]
        public bool allowRealNames = false;
        [Range(0, 24)] public int familyNotificationAgeThreshold = 15;

        [Header("Consent modals")]
        public bool consentModalRequired = true;
        public bool defaultVoiceEnabled = false;
        public bool defaultGazeTrackingEnabled = false;
        public bool defaultMeshCaptureEnabled = true;

        [Header("Support pathway")]
        [Tooltip("Optional URL surfaced on 'Talk to someone' card.")]
        public string supportPathwayUrl = "";
    }
}
