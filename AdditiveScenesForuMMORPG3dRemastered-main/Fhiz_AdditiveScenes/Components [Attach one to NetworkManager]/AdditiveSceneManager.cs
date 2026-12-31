using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Mirror;
using System;
using System.Linq;
using Fhiz;
using uMMORPG;

namespace Fhiz
{
    [RequireComponent(typeof(NetworkManagerMMO))]
    [DisallowMultipleComponent]
    public partial class AdditiveSceneManager : MonoBehaviour
    {
        private static Dictionary<string, int> sceneLoadCounter = new Dictionary<string, int>();
        private static float lastResetTime = 0f;
        [Header("Components")]
        public NetworkManagerMMO manager;

        [Tooltip("Add all additive scenes in your project to this list")]
        public additiveScene[] additiveScenes;

        [Header("Debug")]
        public bool isActive = true;

        public static AdditiveSceneManager singleton;

        // ✅ CRITICAL: Use a lock object to prevent race conditions
        private readonly object sceneLock = new object();

        // Track scenes that are currently loading to prevent duplicates
        private HashSet<string> scenesCurrentlyLoading = new HashSet<string>();

        // Track when scenes finish FULL initialization (including physics)
        private Dictionary<string, bool> scenesFullyInitialized = new Dictionary<string, bool>();

        void Awake()
        {
            if (singleton == null) singleton = this;
        }

        public void OnStopServer_AdditiveSceneManager()
        {
            StartCoroutine(UnloadAllAdditiveScenes());
        }

        public void OnStopClient_AdditiveSceneManager()
        {
            StartCoroutine(UnloadAllAdditiveScenes());
        }

        public void OnServerCharacterSelect_LoadAdditiveScenes(string account, GameObject go, NetworkConnection conn, CharacterSelectMsg message)
        {
            Debug.Log($"[AdditiveScene] ═══ OnServerCharacterSelect_LoadAdditiveScenes called ═══");
            Debug.Log($"[AdditiveScene] Position: {go.transform.position}");

            foreach (additiveScene adScene in additiveScenes)
            {
                // Check if player's position is inside the collider
                if (adScene.collider.bounds.Contains(go.transform.position))
                {
                    Debug.Log($"[AdditiveScene] Player is in bounds of {adScene.name}");

                    // ✅ OPTION 1: Load scene on server (if not already loaded)
                    // This ensures the scene EXISTS before we tell the client about it
                    if (!getSceneLoaded(adScene.name))
                    {
                        Debug.Log($"[AdditiveScene] Scene {adScene.name} not loaded, loading now...");
                        LoadAdditiveSceneAsync(adScene.name, null); // Load without player
                    }
                    else
                    {
                        Debug.Log($"[AdditiveScene] Scene {adScene.name} already loaded");
                    }

                    // ✅ OPTION 2: Send to client AFTER scene is ready
                    StartCoroutine(WaitAndSendToClient(adScene.name, conn));
                }
            }
        }

        // ✅ NEW: Wait for scene to be fully loaded before sending to client
        private IEnumerator WaitAndSendToClient(string sceneName, NetworkConnection conn)
        {
            while (!IsSceneFullyInitialized(sceneName))
            {
                yield return new WaitForSeconds(0.1f);
            }

            SceneMessage msg = new SceneMessage { sceneName = sceneName, sceneOperation = SceneOperation.LoadAdditive };
            conn.Send(msg);  // ✅ UNCOMMENT THIS!
        }


        public void LoadAdditiveSceneAsync(string additiveSceneName, Player player = null)
        {
            if (string.IsNullOrWhiteSpace(additiveSceneName))
                return;

            // ✅ Reset counter if it's been more than 5 seconds (new character selection)
            if (Time.time - lastResetTime > 5f)
            {
                Debug.Log($"[LoadTracker] ═══ RESETTING COUNTER (new character selection) ═══");
                sceneLoadCounter.Clear();
                lastResetTime = Time.time;
            }

            // ✅ Track this load attempt
            if (!sceneLoadCounter.ContainsKey(additiveSceneName))
                sceneLoadCounter[additiveSceneName] = 0;

            sceneLoadCounter[additiveSceneName]++;
            int loadCount = sceneLoadCounter[additiveSceneName];

            Debug.Log($"════════════════════════════════════════════════════════");
            Debug.Log($"⭐⭐⭐ LoadAdditiveSceneAsync CALLED ⭐⭐⭐");
            Debug.Log($"Scene: {additiveSceneName}");
            Debug.Log($"Load Count for this scene: {loadCount}"); // ⭐ THIS IS KEY
            Debug.Log($"Player: {(player != null ? player.name : "NULL")}");
            Debug.Log($"Time: {Time.time}");

            if (loadCount > 1)
            {
                Debug.LogError($"⚠⚠⚠ DUPLICATE LOAD #{loadCount} for scene: {additiveSceneName}!");
                Debug.LogError($"This is a PROBLEM - same scene loading multiple times!");
            }

            Debug.Log($"════════════════════════════════════════════════════════");
            Debug.Log("CALL STACK:");
            Debug.Log(System.Environment.StackTrace);
            Debug.Log($"════════════════════════════════════════════════════════");

            // ✅ Show summary of all loads so far
            Debug.Log($"[LoadTracker] Current load summary:");
            foreach (var kvp in sceneLoadCounter)
            {
                string status = kvp.Value > 1 ? "⚠ DUPLICATE!" : "✓ OK";
                Debug.Log($"  {kvp.Key}: {kvp.Value} load(s) {status}");
            }

            // ... rest of your existing LoadAdditiveSceneAsync code below ...

            lock (sceneLock)
            {
                if (getSceneLoaded(additiveSceneName))
                {
                    Debug.Log($"[AdditiveScene] Scene {additiveSceneName} already loaded, just adding player");

                    if (player)
                    {
                        addPlayerToScene(additiveSceneName, player);
                        SceneMessage message = new SceneMessage { sceneName = additiveSceneName, sceneOperation = SceneOperation.LoadAdditive };
                        player.netIdentity.connectionToClient.Send(message);
                        player.GetComponent<PlayerAdditiveSceneController>().RpcClientLoadAdditiveScene(additiveSceneName);
                    }
                    return;
                }

                if (scenesCurrentlyLoading.Contains(additiveSceneName))
                {
                    Debug.Log($"[AdditiveScene] Scene {additiveSceneName} currently loading, adding player to queue");

                    if (player)
                    {
                        addPlayerToScene(additiveSceneName, player);
                        StartCoroutine(WaitForLoadThenSendToPlayer(additiveSceneName, player));
                    }
                    return;
                }

                scenesCurrentlyLoading.Add(additiveSceneName);
                Debug.Log($"[AdditiveScene] ✓ Marked {additiveSceneName} as loading");
            }

            if (player)
                addPlayerToScene(additiveSceneName, player);

            StartCoroutine(LoadAdditiveScene(additiveSceneName, player));
        }


        // ✅ NEW: Wait for scene to finish loading, then send to player
        private HashSet<string> clientSceneLoads = new HashSet<string>();

        private IEnumerator WaitForLoadThenSendToPlayer(string sceneName, Player player)
        {
            while (!IsSceneFullyInitialized(sceneName))
                yield return new WaitForSeconds(0.1f);

            string key = $"{player.netId}_{sceneName}";
            if (clientSceneLoads.Contains(key))
            {
                Debug.Log($"[AdditiveScene] Scene {sceneName} already sent to {player.name}, skipping duplicate");
                yield break;
            }

            clientSceneLoads.Add(key);

            SceneMessage message = new SceneMessage { sceneName = sceneName, sceneOperation = SceneOperation.LoadAdditive };
            player.netIdentity.connectionToClient.Send(message);
            player.GetComponent<PlayerAdditiveSceneController>().RpcClientLoadAdditiveScene(sceneName);
        }


        IEnumerator LoadAdditiveScene(string additiveSceneName, Player player = null)
        {
            if (!NetworkServer.active)
            {
                Debug.LogError("[AdditiveScene] CLIENT tried to load additive scene!");
                yield break;
            }
            Debug.Log($"[AdditiveScene] ════════════════════════════════");
            Debug.Log($"[AdditiveScene] START Loading: {additiveSceneName}");
            Debug.Log($"[AdditiveScene] ════════════════════════════════");

            // ✅ Double-check scene isn't already loaded (safety check)
            Scene existingScene = SceneManager.GetSceneByName(additiveSceneName);
            if (existingScene.IsValid() && existingScene.isLoaded)
            {
                Debug.LogWarning($"[AdditiveScene] Scene {additiveSceneName} was already loaded! Skipping duplicate load.");

                lock (sceneLock)
                {
                    scenesCurrentlyLoading.Remove(additiveSceneName);
                    scenesFullyInitialized[additiveSceneName] = true;
                    setSceneLoaded(additiveSceneName, true);
                }
                yield break;
            }

            // ✅ STEP 1: Start async load
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(additiveSceneName, LoadSceneMode.Additive);

            while (!asyncLoad.isDone)
            {
                yield return null;
            }

            Debug.Log($"[AdditiveScene] ✓ AsyncOperation complete for: {additiveSceneName}");

            // ✅ STEP 2: Wait for scene to be valid
            Scene loadedScene = SceneManager.GetSceneByName(additiveSceneName);
            if (!loadedScene.IsValid())
                loadedScene = SceneManager.GetSceneByPath(additiveSceneName);

            int waitFrames = 0;
            while ((!loadedScene.IsValid() || !loadedScene.isLoaded) && waitFrames < 300)
            {
                loadedScene = SceneManager.GetSceneByName(additiveSceneName);
                if (!loadedScene.IsValid())
                    loadedScene = SceneManager.GetSceneByPath(additiveSceneName);

                waitFrames++;
                yield return null;
            }

            if (!loadedScene.IsValid() || !loadedScene.isLoaded)
            {
                Debug.LogError($"[AdditiveScene] ✗ Scene never loaded properly: {additiveSceneName}");

                lock (sceneLock)
                {
                    scenesCurrentlyLoading.Remove(additiveSceneName);
                }
                yield break;
            }

            Debug.Log($"[AdditiveScene] ✓ Scene valid and loaded: {additiveSceneName}");

            // ✅ STEP 3: Wait for Start() methods to run
            for (int i = 0; i < 5; i++)
                yield return null;

            Debug.Log($"[AdditiveScene] ✓ Start() methods complete");

            // ✅ STEP 4: CRITICAL - Wait for physics to initialize
            Debug.Log($"[AdditiveScene] Waiting for physics initialization...");

            // Force physics update
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Debug.Log($"[AdditiveScene] ✓ Physics initialized");

            // ✅ STEP 5: Additional safety wait for complex scenes
            yield return new WaitForSeconds(0.5f);

            Debug.Log($"[AdditiveScene] ✓ Scene fully initialized");

            // ✅ STEP 6: Verify colliders exist
            if (!VerifySceneHasColliders(loadedScene))
            {
                Debug.LogWarning($"[AdditiveScene] ⚠ No colliders found in {additiveSceneName} - players may fall!");
            }

            // ✅ Mark as fully initialized (with lock)
            lock (sceneLock)
            {
                scenesFullyInitialized[additiveSceneName] = true;
                setSceneLoaded(additiveSceneName, true);
                scenesCurrentlyLoading.Remove(additiveSceneName);
            }

            Debug.Log($"[AdditiveScene] ════════════════════════════════");
            Debug.Log($"[AdditiveScene] COMPLETE: {additiveSceneName}");
            Debug.Log($"[AdditiveScene] ════════════════════════════════");

            // ✅ KEEP THESE COMMENTED - we send messages in WaitForLoadThenSendToPlayer instead
            // This prevents duplicate sends
            if (player != null && player.netIdentity != null)
            {
                // Don't send here - WaitForLoadThenSendToPlayer handles it
                //SceneMessage message = new SceneMessage { sceneName = additiveSceneName, sceneOperation = SceneOperation.LoadAdditive };
                //player.netIdentity.connectionToClient.Send(message);
                //player.GetComponent<PlayerAdditiveSceneController>().RpcClientLoadAdditiveScene(additiveSceneName);
            }
        }

        private bool VerifySceneHasColliders(Scene scene)
        {
            GameObject[] rootObjects = scene.GetRootGameObjects();

            foreach (GameObject obj in rootObjects)
            {
                Collider[] colliders = obj.GetComponentsInChildren<Collider>(true);
                if (colliders.Length > 0)
                {
                    Debug.Log($"[AdditiveScene] Found {colliders.Length} colliders in scene");
                    return true;
                }
            }

            return false;
        }

        public bool IsSceneFullyInitialized(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return false;

            lock (sceneLock)
            {
                return scenesFullyInitialized.ContainsKey(sceneName) &&
                       scenesFullyInitialized[sceneName] &&
                       getSceneLoaded(sceneName);
            }
        }

        public List<string> getAllSceneNamesAtPosition(Vector3 position)
        {
            List<string> scenes = new List<string>();

            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if ((additiveScenes[i].collider != null && additiveScenes[i].collider.bounds.Contains(position))
                    || additiveScenes[i].level > 0)
                {
                    scenes.Add(additiveScenes[i].name);
                }
            }

            return scenes;
        }

        public void UnloadAdditiveSceneAsync(string additiveSceneName, Player player = null)
        {
            if (string.IsNullOrWhiteSpace(additiveSceneName))
                return;

            // Remove player from scene first
            if (player)
                removePlayerFromScene(additiveSceneName, player);

            // Update level based on actual player count
            updateSceneLevel(additiveSceneName);

            // Only unload if scene is loaded AND has no players
            if (getSceneLoaded(additiveSceneName) && getSceneLevel(additiveSceneName) <= 0)
            {
                Debug.Log($"[AdditiveScene] Unloading scene: {additiveSceneName} (no players remaining)");

                lock (sceneLock)
                {
                    setSceneLoaded(additiveSceneName, false);

                    if (scenesFullyInitialized.ContainsKey(additiveSceneName))
                        scenesFullyInitialized.Remove(additiveSceneName);
                }

                StartCoroutine(UnloadAdditiveScene(additiveSceneName));

                if (player != null && player.netIdentity != null)
                {
                    SceneMessage message = new SceneMessage { sceneName = additiveSceneName, sceneOperation = SceneOperation.UnloadAdditive };
                    player.netIdentity.connectionToClient.Send(message);
                    player.GetComponent<PlayerAdditiveSceneController>().RpcClientUnloadAdditiveScene(additiveSceneName);
                }
            }
            else
            {
                Debug.Log($"[AdditiveScene] NOT unloading {additiveSceneName} - Players remaining: {getSceneLevel(additiveSceneName)}");
            }
        }

        IEnumerator UnloadAdditiveScene(string additiveSceneName)
        {
            Scene scene = SceneManager.GetSceneByName(additiveSceneName);
            if (!scene.IsValid())
                scene = SceneManager.GetSceneByPath(additiveSceneName);

            if (scene.IsValid())
            {
                Debug.Log($"[AdditiveScene] Actually unloading scene: {additiveSceneName}");
                yield return SceneManager.UnloadSceneAsync(additiveSceneName);
            }

            yield return Resources.UnloadUnusedAssets();
        }

        IEnumerator UnloadAllAdditiveScenes()
        {
            foreach (additiveScene sub in additiveScenes)
            {
                Scene scene = SceneManager.GetSceneByName(sub.name);
                if (!scene.IsValid())
                    scene = SceneManager.GetSceneByPath(sub.name);

                if (scene.IsValid())
                {
                    lock (sceneLock)
                    {
                        setSceneLoaded(sub.name, false);

                        if (scenesFullyInitialized.ContainsKey(sub.name))
                            scenesFullyInitialized.Remove(sub.name);
                    }

                    yield return SceneManager.UnloadSceneAsync(sub.name);
                }
            }

            yield return Resources.UnloadUnusedAssets();
        }

        // HELPER FUNCTIONS

        public bool getSceneLoaded(string additiveSceneName)
        {
            if (string.IsNullOrWhiteSpace(additiveSceneName))
                return false;

            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if (additiveScenes[i].name == additiveSceneName)
                    return additiveScenes[i].loaded;
            }

            return false;
        }

        public void setSceneLoaded(string additiveSceneName, bool loadStatus)
        {
            if (string.IsNullOrWhiteSpace(additiveSceneName))
                return;

            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if (additiveScenes[i].name == additiveSceneName)
                {
                    additiveScenes[i].loaded = loadStatus;
                    Debug.Log($"[AdditiveScene] Set {additiveSceneName} loaded status to: {loadStatus}");
                }
            }
        }

        public int getSceneLevel(string additiveSceneName)
        {
            if (string.IsNullOrWhiteSpace(additiveSceneName))
                return 0;

            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if (additiveScenes[i].name == additiveSceneName)
                    return additiveScenes[i].level;
            }

            return 0;
        }

        private void updateSceneLevel(string additiveSceneName)
        {
            if (string.IsNullOrWhiteSpace(additiveSceneName))
                return;

            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if (additiveScenes[i].name == additiveSceneName)
                {
                    additiveScenes[i].players.RemoveAll(p => p == null);
                    Debug.Log($"[AdditiveScene] Updated {additiveSceneName} level to: {additiveScenes[i].level}");
                }
            }
        }

        public void addPlayerToScene(string additiveSceneName, Player player)
        {
            if (string.IsNullOrEmpty(additiveSceneName) || player == null)
                return;

            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if (additiveScenes[i].name == additiveSceneName)
                {
                    if (!additiveScenes[i].players.Contains(player))
                    {
                        additiveScenes[i].players.Add(player);
                        Debug.Log($"[AdditiveScene] Added player to {additiveSceneName}, level now: {additiveScenes[i].level}");
                    }
                }
            }
        }

        public void removePlayerFromScene(string additiveSceneName, Player player)
        {
            if (string.IsNullOrEmpty(additiveSceneName) || player == null)
                return;

            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if (additiveScenes[i].name == additiveSceneName)
                {
                    additiveScenes[i].players.Remove(player);
                    Debug.Log($"[AdditiveScene] Removed player from {additiveSceneName}, level now: {additiveScenes[i].level}");
                }
            }
        }

        public string getSceneNameAtPosition(Vector3 position)
        {
            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if (additiveScenes[i].collider != null &&
                    additiveScenes[i].collider.bounds.Contains(position))
                {
                    return additiveScenes[i].name;
                }
            }
            return null;
        }

        public List<string> getSceneNamesContainingPosition(Vector3 position)
        {
            List<string> scenes = new List<string>();

            for (int i = 0; i < additiveScenes.Count(); ++i)
            {
                if (additiveScenes[i].collider != null &&
                    additiveScenes[i].collider.bounds.Contains(position))
                {
                    scenes.Add(additiveScenes[i].name);
                }
            }

            return scenes;
        }
    }
}