using UnityEngine;

namespace Sisyphus2D
{
    // Both the editor generator and old-scene bootstrap use the same authored definition.
    public static class SisyNpcFactory
    {
        public static SisyNpc CreateRestNpc(Transform parent, SisyGameSession session, SisyPlayer player)
        {
            var definition = Resources.Load<SisyNpcDefinition>("Npc/RestWanderer");
            if (definition == null)
            {
                Debug.LogError("Sisyphus: Resources/Npc/RestWanderer definition is missing.");
                return null;
            }
            var go = new GameObject("NPC 01 / ability provider");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(-4.5f, 0.90f, 0f);
            go.transform.localScale = new Vector3(0.72f, 1.15f, 1f);
            var npc = go.AddComponent<SisyNpc>();
            npc.session = session;
            npc.player = player;
            npc.definition = definition;
            return npc;
        }
    }
}
