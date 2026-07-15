// Assets/_Project/Scripts/Runtime/Localization/LocaleFontSwapper.cs
using TMPro;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Attached to every TMP_Text component in a panel prefab.
    /// Swaps between Inter (EN) and Noto Sans (TR) on locale change.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocaleFontSwapper : MonoBehaviour {
        [SerializeField] TMP_FontAsset enFont;
        [SerializeField] TMP_FontAsset trFont;

        TMP_Text label;

        void Awake() {
            label = GetComponent<TMP_Text>();
        }

        void OnEnable() {
            Apply();
            LocaleService.OnLocaleChanged += Apply;
        }

        void OnDisable() {
            LocaleService.OnLocaleChanged -= Apply;
        }

        void Apply() {
            if (label == null) return;
            var target = LocaleService.CurrentCode == "tr-TR" ? trFont : enFont;
            if (target != null) label.font = target;
        }
    }
}
