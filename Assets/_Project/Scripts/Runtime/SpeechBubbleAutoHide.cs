// Assets/_Project/Scripts/Runtime/SpeechBubbleAutoHide.cs
using System.Collections;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>Speaks a cast member's opening line (ElevenLabs voice) and hides after a few seconds.</summary>
    public class SpeechBubbleAutoHide : MonoBehaviour {
        public float visibleSeconds = 9f;
        public string voiceKey;

        IEnumerator Start() {
            if (!string.IsNullOrEmpty(voiceKey)) VoiceCuePlayer.Play(voiceKey);
            yield return new WaitForSeconds(visibleSeconds);
            gameObject.SetActive(false);
        }
    }
}
