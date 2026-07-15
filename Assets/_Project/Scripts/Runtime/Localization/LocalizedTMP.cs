// Assets/_Project/Scripts/Runtime/Localization/LocalizedTMP.cs
using TMPro;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Sets a TMP_Text from a string_table key and refreshes on locale change.
    /// Makes every generated panel bilingual (EN/TR) with no per-string wiring.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedTMP : MonoBehaviour {
        public string key;
        [Tooltip("Appended after the localized text — e.g. a badge check mark.")]
        public string suffix = "";

        TMP_Text label;

        void Awake() { label = GetComponent<TMP_Text>(); }
        void OnEnable() { Apply(); LocaleService.OnLocaleChanged += Apply; }
        void OnDisable() { LocaleService.OnLocaleChanged -= Apply; }

        public void Refresh() => Apply();

        void Apply() {
            if (label != null && !string.IsNullOrEmpty(key))
                label.text = LocaleService.Get(key) + suffix;
        }
    }
}
