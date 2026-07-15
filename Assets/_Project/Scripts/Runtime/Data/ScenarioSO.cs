// Assets/_Project/Scripts/Runtime/Data/ScenarioSO.cs
using UnityEngine;

namespace DC.Data {
    /// <summary>
    /// A scenario is a ScriptableObject that names the pedagogical objective,
    /// the DC sub-dimension, the cast, the three decisions, and the reflection.
    /// Enforced by ScenarioValidator at build time to have exactly three decisions
    /// and a non-null reflection.
    /// </summary>
    [CreateAssetMenu(fileName = "Scenario", menuName = "DC/Scenario", order = 10)]
    public class ScenarioSO : ScriptableObject {
        [Header("Identity")]
        public string id;                            // "S1"
        public string sceneName;                     // additive scene name to load
        public string rootObjectName = "SceneRoot";

        [Header("Pedagogy")]
        [Tooltip("DC sub-dimension key, e.g. 'digital-security'.")]
        public string dcSubDimensionKey;
        [Tooltip("Bloom target, e.g. 'analyse-evaluate'.")]
        public string bloomTarget;
        [TextArea(3, 8)] public string problemStatement;
        [TextArea(3, 8)] public string objective;

        [Header("Cast + environment")]
        public CastMemberSO[] cast;
        public string environmentPrefabPath;         // Addressables path

        [Header("Beats — EXACTLY THREE decisions")]
        public DecisionSO[] decisions;

        [Header("Reflection")]
        public MarkAndKeepSO reflection;

        [Header("xAPI")]
        public XApiExtensionSO xapiExtension;        // custom keys
        public string scenarioVersion = "r1";        // included in every statement
    }
}
