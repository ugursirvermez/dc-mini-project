// Assets/_Project/Scripts/Runtime/Scenario/CastActor.cs
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// A cast member the director can direct: walk a solved path (waypoints from RoomModel —
    /// never a straight line through furniture), turn to face the learner, play a signature
    /// gesture, and speak a line whose callback fires only when the VOICE ends, so UI never
    /// races ahead of what the character is saying.
    /// </summary>
    public class CastActor : MonoBehaviour {
        public const float Radius = 0.35f;      // shoulder clearance used for path solving
        const float WalkSpeed = 1.15f;          // m/s — matches the Walking clip's feel
        const float TurnSpeed = 540f;           // deg/s

        public string characterId { get; private set; }

        Animator anim;

        public void Init(CastMemberSO c) {
            characterId = c.characterId;
            anim = GetComponentInChildren<Animator>();
            // Unconditional (matching the editor factory): the Mixamo FBX prefabs ship with no
            // controller, and any stray default one would silently break Walk/gesture states.
            if (anim != null && c.animatorOverride != null)
                anim.runtimeAnimatorController = c.animatorOverride;
            CrossFade("Idle");
        }

        public void FaceLearner() {
            var cam = Camera.main;
            if (cam != null) FacePoint(cam.transform.position);
        }

        public void FacePoint(Vector3 p) {
            var dir = p - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        public void Gesture(string state) { if (!string.IsNullOrEmpty(state)) CrossFade(state); }

        /// <summary>Walk the given world waypoints, then settle facing the learner.</summary>
        public void WalkPath(List<Vector3> path, Action onDone) => StartCoroutine(WalkRoutine(path, onDone));

        IEnumerator WalkRoutine(List<Vector3> path, Action onDone) {
            if (path == null || path.Count < 2) { CrossFade("Idle"); FaceLearner(); onDone?.Invoke(); yield break; }

            CrossFade("Walk");
            for (int i = 1; i < path.Count; i++) {
                var target = new Vector3(path[i].x, transform.position.y, path[i].z);
                while (true) {
                    var to = target - transform.position; to.y = 0f;
                    if (to.sqrMagnitude < 0.0025f) break;            // 5 cm
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation, Quaternion.LookRotation(to), TurnSpeed * Time.deltaTime);
                    // MoveTowards (not forward*speed) keeps us exactly on the verified path
                    transform.position = Vector3.MoveTowards(transform.position, target, WalkSpeed * Time.deltaTime);
                    yield return null;
                }
            }
            CrossFade("Idle");
            yield return TurnToLearner();
            onDone?.Invoke();
        }

        IEnumerator TurnToLearner() {
            var cam = Camera.main;
            if (cam == null) yield break;
            var dir = cam.transform.position - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) yield break;
            var goal = Quaternion.LookRotation(dir);
            while (Quaternion.Angle(transform.rotation, goal) > 1.5f) {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, TurnSpeed * Time.deltaTime);
                yield return null;
            }
            transform.rotation = goal;
        }

        public void Speak(string voiceKey, Action onVoiceEnd) => StartCoroutine(SpeakRoutine(voiceKey, onVoiceEnd));

        IEnumerator SpeakRoutine(string voiceKey, Action onVoiceEnd) {
            float len = VoiceCuePlayer.PlayAndGetLength(voiceKey);
            // Reading buffer past the audio; a minimum hold when the clip is missing.
            yield return new WaitForSeconds(Mathf.Max(1.6f, len + 0.7f));
            onVoiceEnd?.Invoke();
        }

        void CrossFade(string state) {
            if (anim != null && anim.runtimeAnimatorController != null)
                anim.CrossFadeInFixedTime(state, 0.25f);
        }
    }
}
