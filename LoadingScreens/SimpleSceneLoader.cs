using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Mirror;
using Fhiz;

public class SimpleSceneLoader : MonoBehaviour
{
    [Header("UI")]
    public Slider progressSlider;
    public Text progressText;
    private float maxDisplayedProgress = 0f;

    [Header("Scene")]
    [Tooltip("Scene name as listed in Build Settings")]
    public string sceneName = "Zone0";

    [Header("Performance")]
    [Tooltip("If scene takes longer than this, show warning in console")]
    public float expectedMaxLoadTime = 30f;

    [Header("Settings")]
    public bool disableNetworkManager = true;
    public float initialDelay = 0.5f;

    [Header("Additive Scene Loading")]
    [Tooltip("Wait for additive scenes at player spawn to fully initialize")]
    public bool waitForAdditiveScenes = true;
    [Tooltip("Maximum time to wait for additive scenes")]
    public float maxAdditiveSceneWaitTime = 10f;

    private bool isLoadingComplete = false;

    private void Awake()
    {
        // ✅ Make this object survive scene changes so it can monitor additive scenes
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        Debug.Log($"[SimpleSceneLoader] =================================");
        Debug.Log($"[SimpleSceneLoader] Started");
        Debug.Log($"[SimpleSceneLoader] Target Scene: {sceneName}");
        Debug.Log($"[SimpleSceneLoader] Current Scene: {SceneManager.GetActiveScene().name}");
        Debug.Log($"[SimpleSceneLoader] =================================");

        if (disableNetworkManager)
        {
            var nm = FindObjectOfType<Mirror.NetworkManager>();
            if (nm != null)
            {
                Debug.Log($"[SimpleSceneLoader] Disabling NetworkManager to prevent interference");
                nm.enabled = false;
            }
        }

        StartCoroutine(LoadSceneRoutine());
    }

    private IEnumerator LoadSceneRoutine()
    {
        yield return new WaitForSeconds(initialDelay);

        float startTime = Time.time;

        Debug.Log($"[SimpleSceneLoader] Loading scene: {sceneName}");

        int sceneIndex = SceneUtility.GetBuildIndexByScenePath(sceneName);
        if (sceneIndex == -1)
        {
            Debug.LogError($"[SimpleSceneLoader] Scene '{sceneName}' not found in Build Settings!");
            yield break;
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        if (op == null)
        {
            Debug.LogError($"[SimpleSceneLoader] Failed to start loading scene '{sceneName}'");
            yield break;
        }

        op.allowSceneActivation = true;

        bool warningShown = false;

        // Phase 1: Main scene loading (0% - 70%)
        Debug.Log($"[SimpleSceneLoader] Phase 1: Loading main scene (0% - 70%)");

        while (!op.isDone)
        {
            float elapsedTime = Time.time - startTime;
            float realProgress = op.progress;

            // Main scene uses 70% of the progress bar
            float adjustedProgress = Mathf.Clamp01(realProgress) * 0.7f;

            UpdateProgress(adjustedProgress);

            if (elapsedTime > expectedMaxLoadTime && !warningShown)
            {
                Debug.LogWarning($"[SimpleSceneLoader] Scene taking longer than expected ({elapsedTime:F1}s > {expectedMaxLoadTime}s)");
                warningShown = true;
            }

            yield return null;
        }

        Debug.Log($"[SimpleSceneLoader] Main scene loaded, now at 70%");

        // Phase 2: Wait for additive scenes (70% - 100%)
        if (waitForAdditiveScenes)
        {
            Debug.Log($"[SimpleSceneLoader] Phase 2: Waiting for additive scenes (70% - 100%)");
            yield return StartCoroutine(WaitForAdditiveScenes());
        }
        else
        {
            Debug.Log($"[SimpleSceneLoader] Skipping additive scene wait, filling to 100%");
            yield return FillProgressBar(0.7f, 1f);
        }

        // Final snap to 100%
        UpdateProgress(1f, force: true);

        float totalTime = Time.time - startTime;
        Debug.Log($"[SimpleSceneLoader] =================================");
        Debug.Log($"[SimpleSceneLoader] Scene Fully Loaded in {totalTime:F1}s");
        Debug.Log($"[SimpleSceneLoader] =================================");

        if (totalTime > 60f)
        {
            Debug.LogWarning($"[SimpleSceneLoader] CRITICAL: Scene took {totalTime:F1}s to load!");
        }

        // Tell UILoadingScreen we're done
        if (UILoadingScreen.singleton != null)
        {
            Debug.Log($"[SimpleSceneLoader] Calling UILoadingScreen.Finish()");
            yield return new WaitForSeconds(0.3f);
            UILoadingScreen.singleton.Finish();
        }

        isLoadingComplete = true;

        // Clean up
        yield return new WaitForSeconds(1f);
        Debug.Log($"[SimpleSceneLoader] Self-destructing");
        Destroy(gameObject);
    }

    private IEnumerator WaitForAdditiveScenes()
    {
        Debug.Log("[SimpleSceneLoader] WaitForAdditiveScenes START");

        // Wait for player to spawn
        Debug.Log("[SimpleSceneLoader] Waiting for local player...");
        float playerWaitStart = Time.time;

        while (uMMORPG.Player.localPlayer == null && (Time.time - playerWaitStart) < 5f)
        {
            yield return new WaitForSeconds(0.1f);
        }

        if (uMMORPG.Player.localPlayer == null)
        {
            Debug.LogWarning("[SimpleSceneLoader] ⚠ No local player found after 5s - skipping additive scene wait");
            yield return FillProgressBar(0.7f, 1f);
            yield break;
        }

        Debug.Log("[SimpleSceneLoader] ✓ Player found!");

        // Wait a moment for player to fully initialize
        yield return new WaitForSeconds(0.5f);

        AdditiveSceneManager sceneManager = AdditiveSceneManager.singleton;
        if (sceneManager == null)
        {
            Debug.LogWarning("[SimpleSceneLoader] ⚠ No AdditiveSceneManager found");
            yield return FillProgressBar(0.7f, 1f);
            yield break;
        }

        uMMORPG.Player player = uMMORPG.Player.localPlayer;
        Vector3 playerPosition = player.transform.position;

        // Try to get spawn position from NetworkManager
        var netManager = (uMMORPG.NetworkManagerMMO)Mirror.NetworkManager.singleton;
        if (netManager != null && netManager.pendingSpawnPosition != Vector3.zero)
        {
            playerPosition = netManager.pendingSpawnPosition;
            Debug.Log($"[SimpleSceneLoader] Using pendingSpawnPosition: {playerPosition}");
        }
        else
        {
            Debug.Log($"[SimpleSceneLoader] Using player.transform.position: {playerPosition}");
        }

        List<string> scenesAtPosition = sceneManager.getAllSceneNamesAtPosition(playerPosition);

        if (scenesAtPosition == null || scenesAtPosition.Count == 0)
        {
            Debug.Log("[SimpleSceneLoader] No additive scenes at player position");
            yield return FillProgressBar(0.7f, 1f);
            yield break;
        }

        Debug.Log($"[SimpleSceneLoader] Found {scenesAtPosition.Count} additive scenes:");
        foreach (string s in scenesAtPosition)
        {
            Debug.Log($"[SimpleSceneLoader]   - {s}");
        }

        float waitStartTime = Time.time;
        bool allScenesReady = false;
        int lastReadyCount = -1;
        int checkCount = 0;

        while (!allScenesReady && (Time.time - waitStartTime) < maxAdditiveSceneWaitTime)
        {
            checkCount++;
            int readyCount = 0;
            allScenesReady = true;

            foreach (string sceneName in scenesAtPosition)
            {
                bool isLoaded = sceneManager.getSceneLoaded(sceneName);
                bool isInitialized = sceneManager.IsSceneFullyInitialized(sceneName);

                if (isInitialized)
                {
                    readyCount++;
                }
                else
                {
                    allScenesReady = false;
                }

                // Log every 10 checks (every second)
                if (checkCount % 10 == 0)
                {
                    Debug.Log($"[SimpleSceneLoader] '{sceneName}' - Loaded: {isLoaded}, Initialized: {isInitialized}");
                }
            }

            // Update progress (70% to 100%)
            float sceneProgress = (float)readyCount / scenesAtPosition.Count;
            float targetProgress = 0.7f + (sceneProgress * 0.3f);

            if (readyCount != lastReadyCount)
            {
                Debug.Log($"[SimpleSceneLoader] Progress: {readyCount}/{scenesAtPosition.Count} scenes ready ({targetProgress * 100:F0}%)");
                lastReadyCount = readyCount;
            }

            UpdateProgress(targetProgress);

            if (!allScenesReady)
            {
                yield return new WaitForSeconds(0.1f);
            }
        }

        if (allScenesReady)
        {
            Debug.Log($"[SimpleSceneLoader] ✓ All {scenesAtPosition.Count} additive scenes initialized!");
        }
        else
        {
            float elapsed = Time.time - waitStartTime;
            Debug.LogWarning($"[SimpleSceneLoader] ⚠ Timeout after {elapsed:F1}s - {lastReadyCount}/{scenesAtPosition.Count} scenes ready");

            // Log which scenes aren't ready
            foreach (string sceneName in scenesAtPosition)
            {
                bool isLoaded = sceneManager.getSceneLoaded(sceneName);
                bool isInitialized = sceneManager.IsSceneFullyInitialized(sceneName);
                if (!isInitialized)
                {
                    Debug.LogWarning($"[SimpleSceneLoader]   ❌ '{sceneName}' - Loaded: {isLoaded}, Initialized: {isInitialized}");
                }
            }

            Debug.LogWarning($"[SimpleSceneLoader] Continuing anyway...");
        }

        // Fill to 100%
        yield return FillProgressBar(0.95f, 1f);
        Debug.Log("[SimpleSceneLoader] WaitForAdditiveScenes COMPLETE");
    }

    private IEnumerator FillProgressBar(float fromProgress, float toProgress)
    {
        float elapsed = 0f;
        float duration = 0.5f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float progress = Mathf.Lerp(fromProgress, toProgress, t);
            UpdateProgress(progress);
            yield return null;
        }

        UpdateProgress(toProgress);
    }

    private void UpdateProgress(float progress, bool force = false)
    {
        // Progress only moves forward
        progress = Mathf.Max(progress, maxDisplayedProgress);
        maxDisplayedProgress = progress;

        // Never show 100% until we're done (unless forced)
        if (!force)
            progress = Mathf.Min(progress, 0.99f);

        // Update local UI (may be null after scene transition)
        if (progressSlider != null)
            progressSlider.value = progress;
        if (progressText != null)
            progressText.text = $"{Mathf.RoundToInt(progress * 100f)}%";

        // Update UILoadingScreen
        if (UILoadingScreen.singleton != null)
        {
            UILoadingScreen.singleton.UpdateProgress(progress);
        }
    }

    private void OnDestroy()
    {
        if (!isLoadingComplete)
        {
            Debug.LogWarning("[SimpleSceneLoader] Destroyed before loading completed!");
        }
    }
}