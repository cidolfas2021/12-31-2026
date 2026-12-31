using System.Collections.Generic;
using Mirror;
using UnityEngine;
using uMMORPG;
using System;
using System.Linq;

public class LeaderboardManager : NetworkBehaviour
{
    public static LeaderboardManager instance;

    [System.Serializable]
    public struct Entry
    {
        public ulong steamId;
        public string characterId;
        public string name;
        public int level;
        public int deaths;
        public int playerKills;
        public int goonKills;
        public int bossKills;
        public int rank;
    }

    public class SyncEntryList : SyncList<Entry> { }
    public SyncEntryList entries = new SyncEntryList();

    [SerializeField] private float updateInterval = 5f;
    [SerializeField] private float saveInterval = 30f;
    private float nextUpdateTime = 0f;
    private float nextSaveTime = 0f;

    public static event Action OnReady;

    public override void OnStartClient()
    {
        base.OnStartClient();
        instance = this;
        OnReady?.Invoke();
    }

    public override void OnStopClient()
    {
        if (instance == this)
            instance = null;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        entries.Clear();

        // Give players time to initialize before first update
        nextUpdateTime = Time.time + 2f; // Initial delay
        nextSaveTime = Time.time + saveInterval;
    }

    /// <summary>
    /// More lenient check - allows players without Steam ID if they at least have a name
    /// </summary>
    bool IsPlayerValid(Player p)
    {
        if (p == null) return false;

        // Must have at least a name to be included
        if (string.IsNullOrWhiteSpace(p.name)) return false;

        // If they have a characterId, they're valid regardless of Steam ID
        if (!string.IsNullOrWhiteSpace(p.characterId)) return true;

        // Otherwise, they need to be initialized enough to potentially get one
        return true;
    }

    

    /// <summary>
    /// Ensures player has a characterId. If not, tries to load from database or creates new one.
    /// </summary>
    [Server]
    public void EnsurePlayerHasCharacterId(Player player)
    {
        if (player == null) return;

        // If player already has a characterId, we're good
        if (!string.IsNullOrWhiteSpace(player.characterId))
            return;

        string steamIdStr = player.id.ToString();
        string playerName = string.IsNullOrWhiteSpace(player.name) ? "Unknown" : player.name;

        // Try to find existing character in database
        var savedPlayer = MyDatabases.singleton.GetPlayerStatsBySteamIdAndName(steamIdStr, playerName);

        if (savedPlayer != null && !string.IsNullOrWhiteSpace(savedPlayer.characterId))
        {
            // Found existing character - use that characterId
            player.characterId = savedPlayer.characterId;
            Debug.Log($"Loaded existing characterId for {playerName}: {player.characterId}");
        }
        else
        {
            // New character - generate new characterId
            player.characterId = Guid.NewGuid().ToString();
            Debug.Log($"Generated new characterId for {playerName}: {player.characterId}");

            // Immediately save this new character to database
            MyDatabases.singleton.SavePlayerStatsSafe(player);
        }
    }

    /// <summary>
    /// Loads stats for a player if not already loaded
    /// </summary>
    [Server]
    private void EnsurePlayerStatsLoaded(Player player)
    {
        if (player == null || player.statsLoaded) return;

        try
        {
            MyDatabases.singleton.LoadPlayerStats(player);
            player.statsLoaded = true;
            Debug.Log($"Loaded stats for player: {player.name}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to load stats for {player.name}: {e.Message}");
        }
    }

    [Server]
    void SaveAllPlayers()
    {
        int savedCount = 0;
        foreach (NetworkIdentity id in NetworkServer.spawned.Values)
        {
            Player player = id.GetComponent<Player>();
            if (player != null && IsPlayerValid(player))
            {
                EnsurePlayerHasCharacterId(player);
                try
                {
                    MyDatabases.singleton.SavePlayerStatsSafe(player);
                    savedCount++;
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to save player {player.name}: {e.Message}");
                }
            }
        }

        if (savedCount > 0)
        {
            Debug.Log($"Saved {savedCount} player(s) to database");
        }
    }

    [Server]
    void Update()
    {
        // Periodic leaderboard update
        if (Time.time >= nextUpdateTime)
        {
            UpdateLeaderboard();
            nextUpdateTime = Time.time + updateInterval;
        }

        // Periodic save
        if (Time.time >= nextSaveTime)
        {
            SaveAllPlayers();
            nextSaveTime = Time.time + saveInterval;
        }
    }

    [Server]
    public void UpdateLeaderboard()
    {
        Dictionary<string, Entry> updatedEntries = new Dictionary<string, Entry>();

        // --- 1. Process online players ---
        foreach (NetworkIdentity id in NetworkServer.spawned.Values)
        {
            Player player = id.GetComponent<Player>();
            if (!IsPlayerValid(player)) continue;

            EnsurePlayerHasCharacterId(player);
            EnsurePlayerStatsLoaded(player);

            updatedEntries[player.characterId] = new Entry
            {
                steamId = player.id,
                characterId = player.characterId,
                name = player.name,
                level = player.level.current,
                deaths = player.totalDeaths,
                playerKills = player.totalPlayerKills,
                goonKills = player.totalGoonKills,
                bossKills = player.totalBossKills,
                rank = 0
            };
        }

        // --- 2. Add offline players from database ---
        try
        {
            var savedPlayers = MyDatabases.singleton.GetAllPlayerStats();
            if (savedPlayers != null)
            {
                foreach (var savedPlayer in savedPlayers)
                {
                    if (string.IsNullOrWhiteSpace(savedPlayer.characterId)) continue;
                    if (updatedEntries.ContainsKey(savedPlayer.characterId)) continue;

                    ulong steamId = 0;
                    ulong.TryParse(savedPlayer.steamId, out steamId);

                    updatedEntries[savedPlayer.characterId] = new Entry
                    {
                        steamId = steamId,
                        characterId = savedPlayer.characterId,
                        name = savedPlayer.name,
                        level = savedPlayer.level,
                        deaths = savedPlayer.deaths,
                        playerKills = savedPlayer.playerKills,
                        goonKills = savedPlayer.goonKills,
                        bossKills = savedPlayer.bossKills,
                        rank = 0
                    };
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[LB] Error loading saved players: {e.Message}");
        }

        // --- 3. Sort leaderboard ---
        List<Entry> sortedEntries = new List<Entry>(updatedEntries.Values);
        sortedEntries.Sort((a, b) =>
        {
            int cmp = b.level.CompareTo(a.level);
            if (cmp != 0) return cmp;
            cmp = b.goonKills.CompareTo(a.goonKills);
            return (cmp != 0) ? cmp : a.deaths.CompareTo(b.deaths);
        });

        // --- 4. Assign ranks ---
        int currentRank = 1;
        int position = 1;
        for (int i = 0; i < sortedEntries.Count; i++)
        {
            if (i > 0)
            {
                Entry prev = sortedEntries[i - 1];
                Entry curr = sortedEntries[i];
                if (curr.level != prev.level || curr.goonKills != prev.goonKills)
                    currentRank = position;
            }
            Entry e = sortedEntries[i];
            e.rank = currentRank;
            sortedEntries[i] = e;
            position++;
        }

        // --- 5. Update SyncList if changed ---
        bool changed = entries.Count != sortedEntries.Count;
        if (!changed)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                Entry a = entries[i], b = sortedEntries[i];
                if (a.characterId != b.characterId || a.rank != b.rank || a.level != b.level || a.goonKills != b.goonKills || a.deaths != b.deaths)
                {
                    changed = true;
                    break;
                }
            }
        }

        if (changed)
        {
            entries.Clear();
            foreach (var entry in sortedEntries) entries.Add(entry);
            Debug.Log($"[LB] Leaderboard updated: {entries.Count} entries");
        }
    }


    public bool TryGetEntryByName(string playerName, out Entry entry)
    {
        foreach (var e in entries)
        {
            if (e.name.Equals(playerName, StringComparison.OrdinalIgnoreCase))
            {
                entry = e;
                return true;
            }
        }

        entry = default;
        return false;
    }

    public bool TryGetEntryByCharacterId(string characterId, out Entry entry)
    {
        foreach (var e in entries)
        {
            if (e.characterId == characterId)
            {
                entry = e;
                return true;
            }
        }

        entry = default;
        return false;
    }

    public bool TryGetEntryBySteamId(ulong steamId, out Entry entry)
    {
        foreach (var e in entries)
        {
            if (e.steamId == steamId)
            {
                entry = e;
                return true;
            }
        }

        entry = default;
        return false;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            // Final save before shutdown
            if (NetworkServer.active)
            {
                SaveAllPlayers();
            }
            instance = null;
        }
    }
}