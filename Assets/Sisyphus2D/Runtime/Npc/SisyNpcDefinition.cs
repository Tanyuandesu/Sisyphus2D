using UnityEngine;

namespace Sisyphus2D
{
    [CreateAssetMenu(menuName = "Sisyphus 2D/NPC Definition")]
    public sealed class SisyNpcDefinition : ScriptableObject
    {
        public string npcId = "npc";
        public string displayName = "Wanderer";
        public bool oneShot = true;
        [Min(0.5f)] public float interactionRadius = 3f;
        public bool requireResting = true;
        public SisyGameplayEffect[] offers;
    }
}
