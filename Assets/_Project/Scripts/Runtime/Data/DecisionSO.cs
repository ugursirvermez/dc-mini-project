// Assets/_Project/Scripts/Runtime/Data/DecisionSO.cs
using System;
using UnityEngine;

namespace DC.Data {
    [CreateAssetMenu(fileName = "Decision", menuName = "DC/Decision", order = 20)]
    public class DecisionSO : ScriptableObject {
        public string decisionId;                    // "S1_D1"
        public string localizationKey;               // "s1_d1_prompt"
        [Tooltip("Exactly three options (or four in a cultural-adaptation variant).")]
        public DecisionOption[] options;
        [Tooltip("Attached to the xAPI extension as dc-sub-dimension key.")]
        public string dcSubDimension;
    }

    [Serializable]
    public class DecisionOption {
        public string letter;                        // "A", "B", "C" (or "D" adapted)
        public string localizationKey;               // "s1_d1_optionA"
        [Tooltip("Outcome flag set on the scenario state, e.g. 'dangerFlag'.")]
        public string outcomeFlag;
        [Tooltip("If true, this choice also fires used-report-tool.")]
        public bool triggersReportTool;
        [Tooltip("Cultural adaptation: only shown when the locale is tr-TR (e.g. 'consult a family elder').")]
        public bool trOnly;
        [Tooltip("Optional custom xAPI extension keys emitted on selection.")]
        public string[] extraExtensionKeys;
    }
}
