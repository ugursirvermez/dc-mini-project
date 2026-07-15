// Assets/_Project/Scripts/Runtime/CastSignatureGesture.cs
using System.Collections;
using UnityEngine;

namespace DC.Runtime {
    /// <summary>
    /// Plays a character's signature Mixamo gesture shortly after the scenario opens, then
    /// eases back to Idle. Gives each cast member a distinctive beat (Alex shows the phone,
    /// Mia is alarmed, Robin looks away, Dax gestures "no"). State names must exist in the
    /// shared CharacterAC controller (built by DcAssetsFactory).
    /// </summary>
    public class CastSignatureGesture : MonoBehaviour {
        public string stateName;
        public float delay = 1.2f;
        public float hold = 2.6f;

        Animator anim;

        void Start() {
            anim = GetComponentInChildren<Animator>();
            if (anim != null && !string.IsNullOrEmpty(stateName)) StartCoroutine(Play());
        }

        IEnumerator Play() {
            yield return new WaitForSeconds(delay);
            anim.CrossFadeInFixedTime(stateName, 0.25f);
            yield return new WaitForSeconds(hold);
            anim.CrossFadeInFixedTime("Idle", 0.3f);
        }
    }
}
