// Assets/_Project/Scripts/Runtime/CaptionRenderer.cs
using TMPro;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// World-space caption panel positioned 1.5 m in front, 30 cm below eye height.
    /// Subscribes to VoiceCuePlayer.OnCueStart; displays the caption for cue duration + 500 ms.
    /// </summary>
    public class CaptionRenderer : MonoBehaviour {
        public static CaptionRenderer Instance { get; private set; }

        [SerializeField] TMP_Text label;
        [SerializeField] float trailingSeconds = 0.5f;

        float clearAt;

        void Awake() {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Update() {
            if (clearAt > 0 && Time.time >= clearAt) {
                if (label != null) label.text = "";
                clearAt = 0;
            }
        }

        public void ShowFor(string localizationKey, float durationSeconds) {
            if (label == null) return;
            label.text = LocaleService.Get(localizationKey);
            clearAt = Time.time + durationSeconds + trailingSeconds;
        }
    }
}
