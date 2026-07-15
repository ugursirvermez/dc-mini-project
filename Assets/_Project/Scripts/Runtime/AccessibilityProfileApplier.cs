// Assets/_Project/Scripts/Runtime/AccessibilityProfileApplier.cs
using UnityEngine;
using UnityEngine.SceneManagement;
using DC.Data;

namespace DC.Runtime {
    /// <summary>Applies AccessibilityProfile fields at every scene load.</summary>
    public class AccessibilityProfileApplier : MonoBehaviour {
        [SerializeField] AccessibilityProfile profile;

        void OnEnable() {
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply();
        }

        void OnDisable() {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnSceneLoaded(Scene s, LoadSceneMode m) { Apply(); }

        void Apply() {
            if (profile == null) return;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
                if (canvas.renderMode != RenderMode.WorldSpace) continue;
                var t = canvas.transform;
                var baseline = t.localScale.x;
                var target = baseline * profile.uiScale;
                t.localScale = new Vector3(target, target, target);
            }
            if (LocaleService.CurrentCode != profile.preferredLocale) {
                LocaleService.SetLocale(profile.preferredLocale);
            }
            var captions = FindFirstObjectByType<CaptionRenderer>();
            if (captions != null) captions.gameObject.SetActive(profile.captionsAlwaysOn);
        }
    }
}
