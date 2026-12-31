using uMMORPG;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

public class UINpcDialogueHandler : MonoBehaviour
{
    void Update()
    {
        Player player = Player.localPlayer;
        if (player == null || player.target == null) return;

        Npc npcTarget = player.target as Npc;
        if (npcTarget == null) return;

        CombatPatrolController npcController = npcTarget.GetComponent<CombatPatrolController>();
        if (npcController == null) return;

        // ✅ Check if ANY NPC-related panel is open AND player is in range
        bool anyNpcPanelActive = IsInteractingWithNpc(player, npcTarget);

        if (anyNpcPanelActive && !npcController.isPausedForDialogue)
        {
            Player.localPlayer.CmdPauseNpc(
    npcTarget.netIdentity,
    true
);
        }
        else if (!anyNpcPanelActive && npcController.isPausedForDialogue)
        {
            Player.localPlayer.CmdPauseNpc(
    npcTarget.netIdentity,
    false
);
        }
    }

    bool IsInteractingWithNpc(Player player, Npc npc)
    {
        // If out of range, definitely not interacting
        if (Utils.ClosestDistance(player, npc) > player.interactionRange)
            return false;

        // ✅ Generic check: find all UI panels that start with "UINpc"
        // This catches UINpcDialogue, UINpcTrading, UINpcQuests, etc.
        var npcUIPanels = FindObjectsOfType<MonoBehaviour>()
            .Where(mb => mb.GetType().Name.StartsWith("UINpc"))
            .Where(mb => mb.GetType().GetField("panel") != null)
            .Select(mb => mb.GetType().GetField("panel").GetValue(mb) as GameObject)
            .Where(panel => panel != null && panel.activeSelf);

        return npcUIPanels.Any();
    }
}