using UnityEngine;
using UnityEngine.SceneManagement;
using Mirror;
using System.Collections.Generic;
using System.Linq;

namespace uMMORPG
{
    public class WorldSpawner : NetworkBehaviour
    {
        [System.Serializable]
        public class SceneSpawnGroup
        {
            public string sceneName;
            public WorldSpawnPoint[] spawnPoints;
        }

        [Header("Spawn Configuration")]
        [Tooltip("Leave empty to auto-detect spawn points in all loaded scenes")]
        public SceneSpawnGroup[] sceneGroups;
        private static Dictionary<string, int> spawnCallCounter = new Dictionary<string, int>();
        private static float lastSpawnReset = 0f;
        [Header("Auto-Detection")]
        public bool autoDetectSpawnPoints = true;

        // Use scene HANDLE (int) as key - this is unique per scene instance
        private Dictionary<int, List<GameObject>> spawnedBySceneHandle = new Dictionary<int, List<GameObject>>();

        // Track which scene handles we've already processed to prevent duplicates
        private HashSet<int> processedSceneHandles = new HashSet<int>();

        // ✅ NEW: Use a lock to prevent race conditions
        private readonly object spawnLock = new object();

        // ✅ NEW: Track if initial spawn has completed
        private bool initialSpawnComplete = false;

        void Start()
        {
            StartCoroutine(DiagnosticCheck());

            var allMaterials = Resources.FindObjectsOfTypeAll<Material>();
            Debug.Log($"Total Materials in Memory: {allMaterials.Length}");

            var skyboxMats = allMaterials.Where(m => m.shader.name.Contains("Skybox")).ToArray();
            Debug.Log($"Skybox Materials: {skyboxMats.Length}");

            foreach (var mat in skyboxMats)
            {
                Debug.Log($"Skybox: {mat.name}");
            }

            Debug.Log($"Loaded Scenes: {SceneManager.sceneCount}");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Debug.Log($"Scene {i}: {SceneManager.GetSceneAt(i).name}");
            }

            UnityEngine.XR.XRSettings.renderViewportScale = 0.75f;
            Debug.Log($"Total Materials: {allMaterials.Length}");

            var materialCounts = allMaterials.GroupBy(m => m.name)
                                             .OrderByDescending(g => g.Count())
                                             .Take(20);

            Debug.Log("=== TOP 20 DUPLICATE MATERIALS ===");
            foreach (var group in materialCounts)
            {
                if (group.Count() > 1)
                    Debug.Log($"{group.Key}: {group.Count()} copies");
            }
        }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F12))
            {
                Debug.Log("=== ALL LOADED SCENES ===");
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene s = SceneManager.GetSceneAt(i);
                    Debug.Log($"{i}: {s.name} (handle: {s.handle}, path: {s.path})");
                }
            }
        }
        System.Collections.IEnumerator DiagnosticCheck()
        {
            yield return new WaitForSeconds(3f);

            Debug.Log($"=== FULL DIAGNOSTIC ===");
            Debug.Log($"FPS: {1f / Time.deltaTime:F1}");
            Debug.Log($"Active GameObjects: {FindObjectsOfType<GameObject>().Length}");
            Debug.Log($"Active Renderers: {FindObjectsOfType<Renderer>().Length}");
            Debug.Log($"Active Scripts: {FindObjectsOfType<MonoBehaviour>().Length}");
            Debug.Log($"NetworkIdentities: {FindObjectsOfType<Mirror.NetworkIdentity>().Length}");

            if (Mirror.NetworkServer.active)
            {
                Debug.Log($"Network Connections: {Mirror.NetworkServer.connections.Count}");
                Debug.Log($"Spawned Objects: {Mirror.NetworkServer.spawned.Count}");
            }
        }

        public override void OnStartServer()
        {
            base.OnStartServer();

            Debug.Log("[WorldSpawner] ═══════════════════════════════════════");
            Debug.Log("[WorldSpawner] OnStartServer called");
            Debug.Log("[WorldSpawner] ═══════════════════════════════════════");

            // ✅ CRITICAL: Register callbacks BEFORE doing anything else
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;

            // ✅ NEW: Mark scenes that are ALREADY loaded when server starts
            // This prevents OnSceneLoaded callback from re-processing them
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded)
                {
                    Debug.Log($"[WorldSpawner] Pre-registering already-loaded scene: '{scene.name}' (handle: {scene.handle})");
                    // Don't spawn yet, just mark as "known"
                }
            }

            // ✅ Spawn everything in next frame
            StartCoroutine(SpawnInitialScenes());
        }

        System.Collections.IEnumerator SpawnInitialScenes()
        {
            // Wait for end of frame to ensure all scene load callbacks have fired
            yield return new WaitForEndOfFrame();

            Debug.Log("[WorldSpawner] ═══════════════════════════════════════");
            Debug.Log("[WorldSpawner] Processing initial scenes after frame delay");
            Debug.Log("[WorldSpawner] ═══════════════════════════════════════");

            // ✅ CRITICAL: Lock to prevent OnSceneLoaded from running at same time
            lock (spawnLock)
            {
                // Spawn entities for currently loaded scenes
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (scene.isLoaded)
                    {
                        Debug.Log($"[WorldSpawner] Initial spawn for scene: {scene.name} (handle: {scene.handle})");
                        SpawnForScene(scene);
                    }
                }

                // ✅ Mark initial spawn as complete
                initialSpawnComplete = true;
                Debug.Log("[WorldSpawner] Initial spawn complete");
            }
        }

        // ============================================================================
        // REPLACE YOUR OnSceneLoaded IN WorldSpawner.cs WITH THIS
        // ============================================================================

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!isServer) return;

            Debug.Log($"[WorldSpawner] ════════════════════════════════════════");
            Debug.Log($"[WorldSpawner] OnSceneLoaded callback: {scene.name} (handle: {scene.handle})");
            Debug.Log($"[WorldSpawner] initialSpawnComplete: {initialSpawnComplete}");
            Debug.Log($"[WorldSpawner] ════════════════════════════════════════");

            // ✅ Skip until startup finished
            if (!initialSpawnComplete)
            {
                Debug.Log($"[WorldSpawner] Ignoring {scene.name} - initial spawn not complete yet");
                return;
            }

            lock (spawnLock)
            {
                // ✅ CHECK if already processed
                if (processedSceneHandles.Contains(scene.handle))
                {
                    Debug.LogWarning($"[WorldSpawner] Scene {scene.name} (handle {scene.handle}) already processed, skipping");
                    return;
                }

                // ✅ DON'T mark it here - SpawnForScene will do it AFTER checking!
                // This was the bug - we were marking it here, then SpawnForScene would skip it

                Debug.Log($"[WorldSpawner] Processing new scene: {scene.name}");
                SpawnForScene(scene);
            }
        }



        void OnSceneUnloaded(Scene scene)
        {
            if (!isServer) return;
            Debug.Log($"[WorldSpawner] Scene unloaded callback: {scene.name} (handle: {scene.handle})");

            lock (spawnLock)
            {
                DespawnForScene(scene);
            }
        }

        [Server]
        void SpawnForScene(Scene scene)
        {
            // ✅ Reset counter if it's been more than 10 seconds
            if (Time.time - lastSpawnReset > 10f)
            {
                Debug.Log($"[WorldSpawner] ═══ RESETTING SPAWN COUNTER ═══");
                spawnCallCounter.Clear();
                lastSpawnReset = Time.time;
            }

            // ✅ Track this spawn call
            string sceneKey = $"{scene.name}_{scene.handle}";
            if (!spawnCallCounter.ContainsKey(sceneKey))
                spawnCallCounter[sceneKey] = 0;

            spawnCallCounter[sceneKey]++;
            int spawnCount = spawnCallCounter[sceneKey];

            Debug.Log($"════════════════════════════════════════════════════════");
            Debug.Log($"⭐ WorldSpawner.SpawnForScene CALLED ⭐");
            Debug.Log($"Scene: {scene.name}");
            Debug.Log($"Handle: {scene.handle}");
            Debug.Log($"Spawn Count for this scene: {spawnCount}");
            Debug.Log($"Time: {Time.time}");
            Debug.Log($"Already processed: {processedSceneHandles.Contains(scene.handle)}");

            if (spawnCount > 1)
            {
                Debug.LogError($"⚠⚠⚠ DUPLICATE SPAWN CALL #{spawnCount} for scene: {scene.name} (handle {scene.handle})!");
            }

            Debug.Log($"════════════════════════════════════════════════════════");

            if (!scene.isLoaded)
            {
                Debug.LogWarning($"[WorldSpawner] Scene {scene.name} not loaded");
                return;
            }

            // ✅ CHECK if already processed
            if (processedSceneHandles.Contains(scene.handle))
            {
                Debug.LogWarning($"[WorldSpawner] Already processed {scene.name}, skipping");
                return;
            }

            // ✅ Mark IMMEDIATELY to prevent other threads from processing
            processedSceneHandles.Add(scene.handle);

            // Skip instance-controlled scenes
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<InstanceId>(true) != null)
                {
                    Debug.Log($"[WorldSpawner] Skipping instance scene: {scene.name}");
                    return;
                }
            }

            WorldSpawnPoint[] spawnPoints = null;

            // Manual config first
            if (sceneGroups != null && sceneGroups.Length > 0)
            {
                SceneSpawnGroup group = System.Array.Find(sceneGroups, g => g.sceneName == scene.name);
                if (group != null && group.spawnPoints != null && group.spawnPoints.Length > 0)
                {
                    spawnPoints = group.spawnPoints;
                    Debug.Log($"[WorldSpawner] Found {spawnPoints.Length} spawn points in manual config for {scene.name}");
                }
            }

            // Auto-detect if needed
            if ((spawnPoints == null || spawnPoints.Length == 0) && autoDetectSpawnPoints)
            {
                spawnPoints = FindSpawnPointsInScene(scene);
                Debug.Log($"[WorldSpawner] Auto-detected {spawnPoints.Length} spawn points in {scene.name}");
            }

            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning($"[WorldSpawner] No spawn points found for scene {scene.name}");
                return;
            }

            // Initialize list using scene handle
            if (!spawnedBySceneHandle.ContainsKey(scene.handle))
                spawnedBySceneHandle[scene.handle] = new List<GameObject>();

            List<GameObject> spawned = spawnedBySceneHandle[scene.handle];

            foreach (WorldSpawnPoint sp in spawnPoints)
            {
                if (sp == null || sp.prefab == null) continue;

                string entityId = GenerateEntityId(scene.name, sp, scene.handle);
                Vector3 spawnPosition = sp.transform.position;

                if (PatrolSimulationManager.Instance != null)
                {
                    Vector3 calculatedPos = PatrolSimulationManager.Instance.GetCurrentPatrolPosition(entityId);
                    if (calculatedPos != Vector3.zero)
                        spawnPosition = calculatedPos;
                }

                GameObject go = Instantiate(sp.prefab.gameObject, spawnPosition, sp.transform.rotation);
                go.name = sp.prefab.name;

                var tracker = go.AddComponent<EntitySceneTracker>();
                tracker.entityId = entityId;
                tracker.sceneName = scene.name;
                tracker.sceneHandle = scene.handle;
                tracker.originalSpawnPoint = sp;

                NetworkServer.Spawn(go);
                spawned.Add(go);

                Debug.Log($"[WorldSpawner] ✓ Spawned {sp.prefab.name} in scene {scene.name}");
            }

            Debug.Log($"[WorldSpawner] ════════════════════════════════════════");
            Debug.Log($"[WorldSpawner] ✓ SPAWNING COMPLETE for {scene.name} (handle: {scene.handle})");
            Debug.Log($"[WorldSpawner] Total spawned: {spawned.Count} entities");
            Debug.Log($"[WorldSpawner] ════════════════════════════════════════");

            StartCoroutine(CountPhysicsObjects());
        }


        System.Collections.IEnumerator CountPhysicsObjects()
        {
            yield return new WaitForSeconds(2f);

            var allColliders = FindObjectsOfType<Collider>();
            var allRigidbodies = FindObjectsOfType<Rigidbody>();

            Debug.Log($"=== PHYSICS DIAGNOSTIC ===");
            Debug.Log($"Total Colliders: {allColliders.Length}");
            Debug.Log($"Total Rigidbodies: {allRigidbodies.Length}");

            Dictionary<string, int> collidersByPrefab = new Dictionary<string, int>();
            foreach (var col in allColliders)
            {
                string rootName = col.transform.root.name;
                if (!collidersByPrefab.ContainsKey(rootName))
                    collidersByPrefab[rootName] = 0;
                collidersByPrefab[rootName]++;
            }

            Debug.Log("=== Colliders by Root Object ===");
            foreach (var kvp in collidersByPrefab)
            {
                if (kvp.Value > 5)
                    Debug.Log($"{kvp.Key}: {kvp.Value} colliders");
            }
        }

        WorldSpawnPoint[] FindSpawnPointsInScene(Scene scene)
        {
            if (!scene.isLoaded)
            {
                Debug.LogWarning($"[WorldSpawner] Scene {scene.name} is not loaded");
                return new WorldSpawnPoint[0];
            }

            List<WorldSpawnPoint> points = new List<WorldSpawnPoint>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                points.AddRange(root.GetComponentsInChildren<WorldSpawnPoint>(true));
            }

            return points.ToArray();
        }

        [Server]
        void DespawnForScene(Scene scene)
        {
            if (!spawnedBySceneHandle.ContainsKey(scene.handle))
            {
                Debug.Log($"[WorldSpawner] No entities found for scene {scene.name} (handle: {scene.handle})");
                return;
            }

            List<GameObject> spawned = spawnedBySceneHandle[scene.handle];

            foreach (GameObject go in spawned)
            {
                if (go != null)
                {
                    NetworkServer.Destroy(go);
                }
            }

            spawned.Clear();
            spawnedBySceneHandle.Remove(scene.handle);
            processedSceneHandles.Remove(scene.handle);

            Debug.Log($"[WorldSpawner] Despawned entities for scene {scene.name} (handle: {scene.handle})");
        }

        string GenerateEntityId(string sceneName, WorldSpawnPoint sp, int sceneHandle)
        {
            return $"{sceneName}_{sceneHandle}_{sp.prefab.name}_{sp.transform.position.x}_{sp.transform.position.z}";
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }
    }

    public class EntitySceneTracker : MonoBehaviour
    {
        public string entityId;
        public string sceneName;
        public int sceneHandle;
        public WorldSpawnPoint originalSpawnPoint;
    }
}