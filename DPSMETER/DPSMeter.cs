using System.Collections.Generic;
using UnityEngine;
using Mirror;
using uMMORPG;

public class DPSMeter : NetworkBehaviour
{
    public static DPSMeter Instance;
    void Awake() => Instance = this;

    public class PlayerDPS
    {
        public float totalDamage;
        public float startTime;
    }

    // Only server needs to track this
    private readonly Dictionary<string, PlayerDPS> serverDPS = new();

    public void RegisterDamage(string playerName, float amount)
    {
        if (!isServer) return;

        if (!serverDPS.TryGetValue(playerName, out var dps))
        {
            dps = new PlayerDPS { totalDamage = 0f, startTime = Time.time };
            serverDPS[playerName] = dps;
        }

        dps.totalDamage += amount;

        // Calculate and send updated DPS
        float elapsedTime = Time.time - dps.startTime;
        float currentDPS = dps.totalDamage / Mathf.Max(elapsedTime, 0.001f);

        RpcUpdateDPS(playerName, currentDPS, dps.totalDamage);
    }

    [ClientRpc]
    void RpcUpdateDPS(string playerName, float dps, float totalDamage)
    {
        // Just update the UI directly, no client-side storage needed
        DPSPanelUI.Instance?.SetPlayerDPS(playerName, dps, totalDamage);
    }

    public void ResetDPSButton()
    {
        Player localPlayer = NetworkClient.localPlayer?.GetComponent<Player>();
        if (localPlayer == null) return;

        // Call the command on the PLAYER object
        localPlayer.CmdResetMyDPS();
    }

    // Server-side method called by the player's Command
    public void ResetPlayerDPS(string playerName)
    {
        if (!isServer) return;

        Debug.Log($"Server resetting DPS for {playerName}");

        if (!serverDPS.TryGetValue(playerName, out var dps))
        {
            dps = new PlayerDPS { totalDamage = 0f, startTime = Time.time };
            serverDPS[playerName] = dps;
        }
        else
        {
            dps.totalDamage = 0f;
            dps.startTime = Time.time;
        }

        // Immediately tell all clients to show 0
        RpcUpdateDPS(playerName, 0f, 0f);
    }
}