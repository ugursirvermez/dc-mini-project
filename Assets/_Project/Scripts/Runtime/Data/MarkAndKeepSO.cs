// Assets/_Project/Scripts/Runtime/Data/MarkAndKeepSO.cs
using System;
using UnityEngine;

namespace DC.Data {
    [CreateAssetMenu(fileName = "MarkAndKeep", menuName = "DC/Mark and Keep", order = 30)]
    public class MarkAndKeepSO : ScriptableObject {
        [Header("Analyse step — 'Mark the tell'")]
        public GameObject artefactPrefab;
        [Tooltip("Transform(s) the learner must aim at.")]
        public Transform[] correctMarkPoints;
        [Range(5f, 45f)] public float coneDegrees = 20f;
        [Range(0.1f, 2f)] public float dwellSeconds = 0.3f;
        [Range(1, 5)] public int maxAttempts = 3;
        public string promptLocalizationKey;

        [Header("Evaluate step — 'Keep a lesson'")]
        [Tooltip("Exactly three cards.")]
        public LessonCard[] lessons;
    }

    [Serializable]
    public class LessonCard {
        public string id;                            // "L1"
        public string iconName;                      // Iconoir icon name
        public string titleLocalizationKey;
        public string bodyLocalizationKey;
    }
}
