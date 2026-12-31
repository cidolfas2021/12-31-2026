using Mirror;
using System.Collections.Generic;
using uMMORPG;
using UnityEngine;

namespace GameZero
{
    [System.Serializable]
    public struct MarkerData
    {
        public Vector3 position;
        public byte markerType;
        public float questRadius;
        public int entityId;    // unique ID for moving entities (monsters, players, NPCs)
        public int staticId;    // unique ID for static markers / spawn points

        public MarkerData(Vector3 pos, byte type, int entityId = 0, float radius = 0f, int staticId = 0)
        {
            position = pos;
            markerType = type;
            this.entityId = entityId;
            questRadius = radius;
            this.staticId = staticId;
        }
    }

    public class ServerEntityTracker : MonoBehaviour
    {
        public static ServerEntityTracker singleton;

        [Header("Settings")]
        public float updateInterval = 1f;
        public float enemyTrackingRange = 0f;

        [Header("Monster Spawn Tracking")]
        public bool trackMonsterSpawnPoints = true;

        private Dictionary<uint, TrackedEntity> entityRegistry = new();
        private Dictionary<Vector3, int> monsterSpawnPoints = new();
        private int nextStaticId = 1000000;
        private float lastUpdateTime;

        public struct TrackedEntity
        {
            public Vector3 position;
            public byte markerType;
            public float questRadius;
            public string sceneName;
            public bool isValid;
        }

        void Awake()
        {
            if (singleton == null) singleton = this;
            else { Destroy(gameObject); return; }
        }

        void Update()
        {
            if (!NetworkServer.active) return;

            if (Time.time >= lastUpdateTime + updateInterval)
            {
                UpdateEntityRegistry();
                lastUpdateTime = Time.time;
            }
        }

        void UpdateEntityRegistry()
        {
            // mark all as invalid
            var keys = new List<uint>(entityRegistry.Keys);
            foreach (var key in keys)
            {
                var e = entityRegistry[key];
                e.isValid = false;
                entityRegistry[key] = e;
            }

            foreach (NetworkIdentity netId in NetworkServer.spawned.Values)
            {
                if (netId == null || netId.gameObject == null) continue;

                uint id = netId.netId;
                Vector3 pos = netId.transform.position;
                if (pos == Vector3.zero) continue;

                byte markerType = 255;
                float questRadius = 0f;
                string sceneName = netId.gameObject.scene.name;

                Player player = netId.GetComponent<Player>();
                if (player != null)
                {
                    if (!Player.onlinePlayers.ContainsValue(player) ||
                        player.connectionToClient == null || !player.connectionToClient.isReady)
                        continue;

                    markerType = 0;
                    entityRegistry[id] = new TrackedEntity { position = pos, markerType = markerType, questRadius = questRadius, sceneName = sceneName, isValid = true };
                    continue;
                }

                Npc npc = netId.GetComponent<Npc>();
                if (npc != null)
                {
                    markerType = ConvertNpcTypeToMarkerType(npc.npcType);
                    entityRegistry[id] = new TrackedEntity { position = pos, markerType = markerType, questRadius = questRadius, sceneName = sceneName, isValid = true };
                    continue;
                }

                Monster monster = netId.GetComponent<Monster>();
                if (monster != null)
                {
                    Vector3 roundedPos = RoundPosition(pos);
                    if (trackMonsterSpawnPoints && !monsterSpawnPoints.ContainsKey(roundedPos))
                        monsterSpawnPoints[roundedPos] = nextStaticId++;

                    if (enemyTrackingRange > 0)
                    {
                        bool inRange = false;
                        foreach (var p in Player.onlinePlayers.Values)
                        {
                            if (Vector3.Distance(p.transform.position, pos) <= enemyTrackingRange) { inRange = true; break; }
                        }
                        if (!inRange) continue;
                    }

                    Entity entity = monster.GetComponent<Entity>();
                    markerType = (entity != null && entity.boss) ? (byte)31 : (byte)30;

                    entityRegistry[id] = new TrackedEntity { position = pos, markerType = markerType, questRadius = questRadius, sceneName = sceneName, isValid = true };
                }
            }

            // remove invalid entities
            var removeKeys = new List<uint>();
            foreach (var kvp in entityRegistry)
                if (!kvp.Value.isValid) removeKeys.Add(kvp.Key);

            foreach (var k in removeKeys)
                entityRegistry.Remove(k);
        }

        byte ConvertNpcTypeToMarkerType(Npc.NpcType npcType)
        {
            return npcType switch
            {
                // Quest & General NPCs
                Npc.NpcType.Quests => 11,

                // Leadership
                Npc.NpcType.Leader => 19,

                // Shopping - Gear
                Npc.NpcType.Armor => 17,
                Npc.NpcType.Weapons => 18,
                Npc.NpcType.Accessories => 20,

                // Shopping - Services
                Npc.NpcType.Auctioneer => 12,
                Npc.NpcType.Costume => 13,
                Npc.NpcType.Enchant => 16,
                Npc.NpcType.Mounts => 21,

                // Utility Services
                Npc.NpcType.Mail => 14,
                Npc.NpcType.Barber => 25,

                // Combat
                Npc.NpcType.ArenaMaster => 15,

                // Default (generic NPC)
                _ => 10
            };
        }

        Vector3 RoundPosition(Vector3 pos) =>
            new Vector3(Mathf.Round(pos.x / 10f) * 10f,
                        Mathf.Round(pos.y / 10f) * 10f,
                        Mathf.Round(pos.z / 10f) * 10f);

        public List<MarkerData> GetMarkersForPlayer(Player player)
        {
            List<MarkerData> markers = new();

            foreach (var kvp in entityRegistry)
            {
                var e = kvp.Value;
                if (!e.isValid) continue;

                if (e.markerType == 0)
                {
                    if (NetworkServer.spawned.TryGetValue(kvp.Key, out var netId) &&
                        netId.GetComponent<Player>() == player)
                        markers.Add(new MarkerData(e.position, 0, (int)kvp.Key, e.questRadius));
                    continue;
                }

                markers.Add(new MarkerData(e.position, e.markerType, (int)kvp.Key, e.questRadius));
            }

            if (trackMonsterSpawnPoints)
            {
                foreach (var spawnKvp in monsterSpawnPoints)
                {
                    Vector3 spawnPos = spawnKvp.Key;
                    int staticId = spawnKvp.Value;
                    bool exists = markers.Exists(m =>
                        (m.markerType == 30 || m.markerType == 31) &&
                        Vector3.Distance(m.position, spawnPos) < 20f);

                    if (!exists) markers.Add(new MarkerData(spawnPos, 30, 0, 0f, staticId));
                }
            }

            return markers;
        }

        public void ClearMonsterSpawnPoints() => monsterSpawnPoints.Clear();

        public int GetTrackedSpawnPointCount() => monsterSpawnPoints.Count;
        public void ForceUpdate() { if (NetworkServer.active) UpdateEntityRegistry(); }
    }
}
