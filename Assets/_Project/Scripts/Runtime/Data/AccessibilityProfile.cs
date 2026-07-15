// Assets/_Project/Scripts/Runtime/Data/AccessibilityProfile.cs
using UnityEngine;

namespace DC.Data {
    /// <summary>
    /// Runtime-mutable accessibility profile. Applied at every scene load by
    /// AccessibilityProfileApplier. Persisted to PlayerPrefs.
    /// </summary>
    [CreateAssetMenu(fileName = "AccessibilityProfile", menuName = "DC/Accessibility Profile", order = 70)]
    public class AccessibilityProfile : ScriptableObject {
        [Range(0.85f, 1.15f)] public float uiScale = 1.0f;
        public bool captionsAlwaysOn = true;
        public bool snapTeleport = true;
        public bool smoothLocomotion = false;
        public bool tunnelingVignette = true;
        public bool dwellClickEnabled = false;
        [Range(0.1f, 2.0f)] public float dwellClickSeconds = 0.5f;
        public bool voiceInputEnabled = true;
        public bool highContrastMode = false;
        public string preferredLocale = "en-US";     // or "tr-TR"
    }
}
