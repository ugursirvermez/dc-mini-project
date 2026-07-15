// Assets/_Project/Scripts/Runtime/MarkAndKeep.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using DC.Data;

namespace DC.Runtime {
    /// <summary>
    /// Reflection prefab used at the close of every scenario.
    /// Step 1 Analyse — "Mark the tell" (aim at correct artefact within cone tolerance).
    /// Step 2 Evaluate — "Keep a lesson" (pick one of three cards).
    /// See Docs/02_SCENARIOS/_shared_frame.md §Station 5.
    /// </summary>
    public class MarkAndKeep : MonoBehaviour {
        [SerializeField] MarkAndKeepSO config;
        [SerializeField] Transform aimSource;
        [SerializeField] Transform artefactSocket;
        [SerializeField] GameObject step1Panel;
        [SerializeField] GameObject step2Panel;
        [SerializeField] Transform lessonCardContainer;
        [SerializeField] GameObject lessonCardPrefab;
        [Tooltip("Scene transforms of the artefact's tell (e.g. the prop's .xyz line). " +
                 "Assets cannot hold scene refs — the builder wires these per scene.")]
        [SerializeField] Transform[] sceneMarkPoints;
        [Tooltip("Seconds of searching before an attempt is spent; after maxAttempts → reveal.")]
        [SerializeField] float attemptSeconds = 8f;

        public UnityEvent OnComplete;

        GameObject artefactInstance;
        int attempts;
        float dwellAccumulator;
        float attemptTimer;
        bool step1Done;
        string scenarioId;

        public void Present(string scenarioId, MarkAndKeepSO overrideConfig = null) {
            this.scenarioId = scenarioId;
            if (overrideConfig != null) config = overrideConfig;

            // Self-heal child refs (in case the saved scene lost them).
            if (step1Panel == null) step1Panel = FindChild("Step1_Mark");
            if (step2Panel == null) step2Panel = FindChild("Step2_Keep");
            if (lessonCardContainer == null) {
                var t = transform.Find("Step2_Keep/LessonContainer");
                if (t != null) lessonCardContainer = t;
            }
            attempts = 0;
            step1Done = false;
            dwellAccumulator = 0;
            attemptTimer = 0;
            if (step1Panel != null) step1Panel.SetActive(true);
            if (step2Panel != null) step2Panel.SetActive(false);
            SpawnArtefact();

            // Fallback: with no mark points wired anywhere, reveal the cards immediately so
            // the reflection is still completable. Real aiming engages when points exist
            // (aim source falls back to the main camera's gaze).
            if (!HasMarkPoints()) OnMarkSuccess();
        }

        bool HasMarkPoints() {
            if (sceneMarkPoints != null && sceneMarkPoints.Length > 0) return true;
            return config != null && config.correctMarkPoints != null && config.correctMarkPoints.Length > 0;
        }

        GameObject FindChild(string n) {
            var t = transform.Find(n);
            return t != null ? t.gameObject : null;
        }

        void SpawnArtefact() {
            if (artefactInstance != null) Destroy(artefactInstance);
            if (config?.artefactPrefab != null && artefactSocket != null) {
                artefactInstance = Instantiate(config.artefactPrefab, artefactSocket);
            }
        }

        void Update() {
            if (step1Done || config == null) return;
            // Desktop/WebGL: aim with the camera's gaze; on Quest wire the XR ray instead.
            if (aimSource == null && Camera.main != null) aimSource = Camera.main.transform;
            if (aimSource == null) return;

            if (WithinCone()) {
                dwellAccumulator += Time.deltaTime;
                if (dwellAccumulator >= config.dwellSeconds) OnMarkSuccess();
            } else {
                dwellAccumulator = Mathf.Max(0, dwellAccumulator - Time.deltaTime * 0.5f);
            }

            // Searching too long spends an attempt (scores 1 → 0.5 → 0.25 → reveal).
            attemptTimer += Time.deltaTime;
            if (attemptTimer >= attemptSeconds) {
                attemptTimer = 0;
                OnMarkMissTimeout();
            }
        }

        bool WithinCone() {
            var points = (sceneMarkPoints != null && sceneMarkPoints.Length > 0)
                ? sceneMarkPoints : config.correctMarkPoints;
            if (points == null) return false;
            foreach (var t in points) {
                if (t == null) continue;
                var dir = (t.position - aimSource.position).normalized;
                var angle = Vector3.Angle(aimSource.forward, dir);
                if (angle <= config.coneDegrees) return true;
            }
            return false;
        }

        void OnMarkSuccess() {
            UiSfx.Chime();
            step1Done = true;
            attempts++;  // attempt at which success occurred (1-indexed by design intent)
            if (step1Panel != null) step1Panel.SetActive(false);
            if (step2Panel != null) step2Panel.SetActive(true);
            SpawnLessonCards();
        }

        public void OnMarkMissTimeout() {
            attempts++;
            if (attempts >= config.maxAttempts) {
                attempts = -1;  // signals "revealed" downstream
                OnMarkSuccess();
            }
        }

        void SpawnLessonCards() {
            if (config.lessons == null || lessonCardContainer == null || lessonCardPrefab == null) return;
            foreach (var lesson in config.lessons) {
                var card = Instantiate(lessonCardPrefab, lessonCardContainer);
                var presenter = card.GetComponent<LessonCardPresenter>();
                presenter?.Bind(lesson, () => OnLessonSelected(lesson));
            }
        }

        void OnLessonSelected(LessonCard lesson) {
            var ext = new Dictionary<string, object> {
                {"analyseCorrectOnAttempt", attempts},
                {"chosenLessonId", lesson.id},
                {"locale", LocaleService.CurrentCode}
            };
            XApiClient.Emit("submitted-reflection", $"{scenarioId}/reflection", ext);
            OnComplete?.Invoke();
        }
    }
}
