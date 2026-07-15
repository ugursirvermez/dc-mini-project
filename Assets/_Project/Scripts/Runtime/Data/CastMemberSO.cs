// Assets/_Project/Scripts/Runtime/Data/CastMemberSO.cs
using UnityEngine;

namespace DC.Data {
    /// <summary>
    /// One NPC of the cast (Alex / Mia / Robin / Dax). Ready Player Me was removed;
    /// NPCs are now Mixamo character prefabs (render on Quest AND WebGL). The learner's
    /// own identity uses the Meta Avatars SDK elsewhere (Quest-only; WebGL placeholder).
    /// </summary>
    [CreateAssetMenu(fileName = "CastMember", menuName = "DC/Cast Member", order = 40)]
    public class CastMemberSO : ScriptableObject {
        public string characterId;                   // "alex", "mia", "robin", "dax"
        public string displayName;                   // localised at runtime
        [Tooltip("Mixamo character prefab (from Assets/ExternalAssets/Mixamo). Cross-platform: Quest + WebGL.")]
        public GameObject characterPrefab;
        [Tooltip("Optional Meta Avatar prefab (Quest-only) if a personalised avatar is wanted for this role.")]
        public GameObject metaAvatarFallbackPrefab;
        [Tooltip("AnimationController override for this character.")]
        public RuntimeAnimatorController animatorOverride;
        public Color outfitTint = Color.white;
    }
}
