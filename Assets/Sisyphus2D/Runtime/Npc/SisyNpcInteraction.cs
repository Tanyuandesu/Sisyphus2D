using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    public static class SisyNpcInteraction
    {
        private static readonly HashSet<SisyNpc> active = new HashSet<SisyNpc>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { active.Clear(); }
        internal static void Register(SisyNpc npc) { active.Add(npc); }
        internal static void Unregister(SisyNpc npc) { active.Remove(npc); }

        public static SisyNpc FindById(SisyGameSession session, SisyPlayer player, string npcId)
        {
            foreach (var npc in active)
            {
                if (npc == null || !npc.isActiveAndEnabled || npc.session != session || npc.player != player)
                    continue;
                if (npc.NpcId == npcId)
                    return npc;
            }
            return null;
        }

        public static SisyNpc FindNearest(SisyGameSession session, SisyPlayer player, bool interactableOnly)
        {
            if (player == null) return null;
            SisyNpc nearest = null;
            float best = float.PositiveInfinity;
            foreach (var npc in active)
            {
                if (npc == null || !npc.isActiveAndEnabled || npc.session != session || npc.player != player)
                    continue;
                if (interactableOnly && !npc.CanInteract) continue;
                float distance = (npc.transform.position - player.transform.position).sqrMagnitude;
                if (distance < best || (distance == best && nearest != null &&
                    npc.GetInstanceID() < nearest.GetInstanceID()))
                {
                    nearest = npc;
                    best = distance;
                }
            }
            return nearest;
        }
    }
}
