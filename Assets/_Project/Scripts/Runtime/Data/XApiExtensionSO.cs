// Assets/_Project/Scripts/Runtime/Data/XApiExtensionSO.cs
using UnityEngine;

namespace DC.Data {
    [CreateAssetMenu(fileName = "XApiExtension", menuName = "DC/xAPI Extension", order = 50)]
    public class XApiExtensionSO : ScriptableObject {
        public string namespaceUri = "https://dc-mini-project.io/xapi/extensions/";
        [Tooltip("Whitelist of extension keys. Only these may be emitted; ScenarioValidator refuses build otherwise.")]
        public string[] allowedKeys = {
            "dc-sub-dimension", "scenario-version", "locale",
            "choice", "preferredLocale", "comfortProfile",
            "passthroughToggleTested", "displayNameSource",
            "avatarPaletteHash", "scenarioId",
            "analyseCorrectOnAttempt", "chosenLessonId",
            "hiddenItems", "robinRelocated",
            "family-involvement", "parent-notified",
        };
    }
}
