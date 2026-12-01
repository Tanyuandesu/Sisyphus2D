using UnityEngine;

namespace Sisyphus2D
{
    // Keeps the opening ability choice available in already-generated scenes.
    // Newly generated scenes serialize the NPC directly; this only fills the gap for legacy scenes.
    public static class SisyOpeningNpcBootstrap
    {
        private const string OpeningNpcId = "start_guide";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureOpeningNpc()
        {
            SisyGameSession session = Object.FindFirstObjectByType<SisyGameSession>();
            if (session == null || session.player == null)
                return;

            if (SisyNpcInteraction.FindById(session, session.player, OpeningNpcId) != null)
                return;

            Transform parent = session.transform.parent;
            SisyNpcFactory.CreateOpeningNpc(parent, session, session.player);
        }
    }
}
