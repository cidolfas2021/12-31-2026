using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using Mirror;
using uMMORPG;
using Fhiz;

public class UILoadingScreen : MonoBehaviour
{
    public static UILoadingScreen singleton;

    [Header("Loading Screen UI")]
    public GameObject panel;
    public Slider progressBar;
    public Text progressText;
    public GameObject defaultBGObject;
    public GameObject orcBGObject;
    public GameObject humanBGObject;
    public bool enteringArena = false;

    [Header("World UI")]
    public Canvas worldUICanvas;

    [Header("Race-Specific Backgrounds")]
    [Tooltip("Background image component to swap")]
    public Image backgroundImage;

    [Tooltip("Background for Orc characters")]
    public Sprite orcBackground;

    [Tooltip("Background for Human characters")]
    public Sprite humanBackground;

    [Tooltip("Default background (fallback)")]
    public Sprite defaultBackground;

    [Header("Optional: Race-Specific Progress Bars")]
    [Tooltip("Optional: Different colored progress bar for Orcs")]
    public Sprite orcProgressBarFill;

    [Tooltip("Optional: Different colored progress bar for Humans")]
    public Sprite humanProgressBarFill;

    [Tooltip("Default progress bar fill")]
    public Sprite defaultProgressBarFill;

    [Header("Additive Scene Loading")]
    [Tooltip("Wait for additive scenes to fully initialize")]
    public bool waitForAdditiveScenes = true;

    [Tooltip("Maximum time to wait for additive scenes")]
    public float maxAdditiveSceneWaitTime = 10f;

    [Header("Debug")]
    [Tooltip("Enable detailed logging")]
    public bool debugMode = true;

    // Internal state
    private AsyncOperation sceneLoadOp;
    private bool waitingForNetwork;
    private bool playerSpawned;

    // Track active coroutines to prevent conflicts
    private Coroutine activeProgressRoutine;
    private Coroutine activeFinishRoutine;
    private bool isFinishing;
    private string rememberedRace = "default";
    private string currentRace = "default";

    // ✅ NEW: Track if we've already sent the ready message
    private bool sentReadyToServer = false;

    private void Awake()
    {
        if (singleton == null)
        {
            singleton = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[UILoadingScreen] Initialized as singleton");
        }
        else if (singleton != this)
        {
            Debug.Log("[UILoadingScreen] Duplicate found, destroying");
            Destroy(gameObject);
        }
    }

    public void Show()
    {
        if (debugMode) Debug.Log($"[UILoadingScreen] Show() called with no race parameter, using remembered race: {rememberedRace}");
        Show(rememberedRace);
    }

    public void Show(string raceName)
    {
        Debug.Log($"[UILoadingScreen] ========================================");
        Debug.Log($"[UILoadingScreen] SHOW CALLED");
        Debug.Log($"[UILoadingScreen] Race parameter: '{raceName}'");
        Debug.Log($"[UILoadingScreen] ========================================");

        rememberedRace = raceName;
        StopAllRoutines();

        // ✅ Reset ready flag when showing loading screen
        sentReadyToServer = false;

        isFinishing = false;
        sceneLoadOp = null;
        waitingForNetwork = false;
        playerSpawned = false;

        SetRaceTheme(raceName);

        panel.SetActive(true);
        if (worldUICanvas != null)
            worldUICanvas.gameObject.SetActive(false);

        GateScript gate = FindObjectOfType<GateScript>();
        if (gate != null && NetworkServer.active)
        {
            gate.ResetTimer();
        }

        UpdateProgress(0f);
    }

    private void SetRaceTheme(string raceName)
    {
        currentRace = raceName.ToLower();

        Debug.Log($"[UILoadingScreen] SetRaceTheme called with: '{raceName}'");
        Debug.Log($"[UILoadingScreen] currentRace (lowercase): '{currentRace}'");

        defaultBGObject.SetActive(false);
        orcBGObject.SetActive(false);
        humanBGObject.SetActive(false);

        if (currentRace.Contains("orc"))
        {
            orcBGObject.SetActive(true);
            Debug.Log("[UILoadingScreen] ✓ ACTIVATED ORC BACKGROUND");
        }
        else if (currentRace.Contains("glad") || currentRace.Contains("human"))
        {
            humanBGObject.SetActive(true);
            Debug.Log("[UILoadingScreen] ✓ ACTIVATED HUMAN BACKGROUND");
        }
        else
        {
            defaultBGObject.SetActive(true);
            Debug.Log($"[UILoadingScreen] ✓ ACTIVATED DEFAULT BACKGROUND (race '{currentRace}' didn't match orc/glad/human)");
        }
    }

    public void TrackSceneLoad(AsyncOperation op)
    {
        Debug.Log("[UILoadingScreen] Tracking scene load");
        sceneLoadOp = op;
        sceneLoadOp.allowSceneActivation = false;
        StopAllRoutines();
        activeProgressRoutine = StartCoroutine(SceneProgressRoutine());
    }

    public void WaitingForNetwork()
    {
        Debug.Log("[UILoadingScreen] WaitingForNetwork called");
        waitingForNetwork = true;

        if (activeProgressRoutine == null)
        {
            Debug.Log("[UILoadingScreen] Starting network progress routine");
            activeProgressRoutine = StartCoroutine(NetworkProgressRoutine());
        }
    }

    private IEnumerator NetworkProgressRoutine()
    {
        Debug.Log("[UILoadingScreen] ========================================");
        Debug.Log("[UILoadingScreen] NetworkProgressRoutine STARTED");
        Debug.Log("[UILoadingScreen] ========================================");

        float fakeProgress = 0f;

        // PHASE 1: Load additive scenes FIRST (0% - 90%)
        if (waitForAdditiveScenes)
        {
            Debug.Log("[UILoadingScreen] Phase 1: Loading additive scenes BEFORE player spawn (0% - 90%)");
            yield return StartCoroutine(PreloadAdditiveScenes());
        }
        else
        {
            Debug.Log("[UILoadingScreen] Skipping additive scene preload");
            fakeProgress = 0f;
            while (fakeProgress < 0.9f)
            {
                fakeProgress = Mathf.Lerp(fakeProgress, 0.9f, Time.deltaTime * 2f);
                UpdateProgress(fakeProgress);
                yield return null;
            }
        }

        UpdateProgress(0.9f);
        Debug.Log("[UILoadingScreen] ✓ Additive scenes loaded! Scenes are safe, now waiting for player spawn");

        // ✅ CRITICAL: Send ready message ONLY ONCE
        if (!sentReadyToServer)
        {
            SendClientScenesReadyToServer();
            sentReadyToServer = true;
        }

        // PHASE 2: Wait for player spawn (90% - 100%)
        Debug.Log("[UILoadingScreen] Phase 2: Waiting for player spawn (90% - 100%)");

        float elapsed = 0f;
        float maxTimeout = 10f;

        while (Player.localPlayer == null && elapsed < maxTimeout)
        {
            elapsed += Time.deltaTime;
            fakeProgress = Mathf.Lerp(0.9f, 0.99f, elapsed / maxTimeout);
            UpdateProgress(fakeProgress);

            if ((int)elapsed % 1 == 0 && elapsed > 0 && debugMode)
            {
                Debug.Log($"[UILoadingScreen] Waiting for player to spawn... ({elapsed:F1}s)");
            }

            yield return null;
        }

        if (Player.localPlayer == null)
        {
            Debug.LogWarning("[UILoadingScreen] ⚠ Player spawn timeout after scenes loaded!");
        }
        else
        {
            Debug.Log("[UILoadingScreen] ✓ Player spawned successfully on loaded ground!");
        }

        playerSpawned = true;
        UpdateProgress(1f);

        Debug.Log("[UILoadingScreen] ========================================");
        Debug.Log("[UILoadingScreen] NetworkProgressRoutine COMPLETE");
        Debug.Log("[UILoadingScreen] ========================================");

        activeProgressRoutine = null;
    }

    private IEnumerator PreloadAdditiveScenes()
    {
        Debug.Log($"════════════════════════════════════════════════════════");
        Debug.Log($"⭐ CLIENT PreloadAdditiveScenes CALLED ⭐");
        Debug.Log($"Time: {Time.time}");
        Debug.Log($"CALL STACK:");
        Debug.Log(System.Environment.StackTrace);
        Debug.Log($"════════════════════════════════════════════════════════");
        Debug.Log("[UILoadingScreen] PreloadAdditiveScenes START");

        AdditiveSceneManager sceneManager = AdditiveSceneManager.singleton;
        if (sceneManager == null)
        {
            Debug.LogWarning("[UILoadingScreen] ⚠ No AdditiveSceneManager found");
            yield return FillProgressBar(0f, 0.9f);
            yield break;
        }

        var netManager = (NetworkManagerMMO)NetworkManager.singleton;
        if (netManager == null || netManager.pendingSpawnPosition == Vector3.zero)
        {
            Debug.LogWarning("[UILoadingScreen] ⚠ No pendingSpawnPosition in NetworkManager!");
            yield return FillProgressBar(0f, 0.9f);
            yield break;
        }

        Vector3 spawnPosition = netManager.pendingSpawnPosition;
        Debug.Log($"[UILoadingScreen] Loading scenes at position: {spawnPosition}");

        List<string> scenesAtPosition = sceneManager.getAllSceneNamesAtPosition(spawnPosition);

        if (scenesAtPosition == null || scenesAtPosition.Count == 0)
        {
            Debug.Log("[UILoadingScreen] No additive scenes at spawn position");
            yield return FillProgressBar(0f, 0.9f);
            yield break;
        }

        Debug.Log($"[UILoadingScreen] Found {scenesAtPosition.Count} additive scenes to load:");
        foreach (string s in scenesAtPosition)
        {
            Debug.Log($"[UILoadingScreen]   - {s}");
        }

        // ✅ CLIENT-SIDE: Just wait for scenes to be loaded by server
        // Don't call LoadAdditiveSceneAsync here - server handles that
        Debug.Log("[UILoadingScreen] Waiting for server to load scenes...");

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

                if (checkCount % 10 == 0 && debugMode)
                {
                    Debug.Log($"[UILoadingScreen] '{sceneName}' - Loaded: {isLoaded}, Initialized: {isInitialized}");
                }
            }

            float sceneProgress = (float)readyCount / scenesAtPosition.Count;
            float targetProgress = sceneProgress * 0.9f;

            if (readyCount != lastReadyCount)
            {
                Debug.Log($"[UILoadingScreen] Additive scenes: {readyCount}/{scenesAtPosition.Count} ready ({targetProgress * 100:F0}%)");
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
            Debug.Log($"[UILoadingScreen] ✓ All {scenesAtPosition.Count} additive scenes initialized!");
        }
        else
        {
            float elapsed = Time.time - waitStartTime;
            Debug.LogWarning($"[UILoadingScreen] ⚠ Timeout after {elapsed:F1}s - {lastReadyCount}/{scenesAtPosition.Count} scenes ready");

            foreach (string sceneName in scenesAtPosition)
            {
                bool isLoaded = sceneManager.getSceneLoaded(sceneName);
                bool isInitialized = sceneManager.IsSceneFullyInitialized(sceneName);
                if (!isInitialized)
                {
                    Debug.LogWarning($"[UILoadingScreen]   ❌ '{sceneName}' - Loaded: {isLoaded}, Init: {isInitialized}");
                }
            }
        }

        UpdateProgress(0.9f);
        Debug.Log("[UILoadingScreen] PreloadAdditiveScenes COMPLETE - Ground is ready!");
    }

    // ✅ FIXED: Only send once, and add protection
    private void SendClientScenesReadyToServer()
    {
        if (sentReadyToServer)
        {
            Debug.LogWarning("[UILoadingScreen] Already sent ClientScenesReady, skipping duplicate");
            return;
        }

        Debug.Log("[UILoadingScreen] ⭐ Sending ClientScenesReady to server...");

        if (NetworkClient.active && NetworkClient.connection != null)
        {
            var message = new uMMORPG.NetworkManagerMMO.ClientScenesReadyMsg();
            NetworkClient.Send(message);
            sentReadyToServer = true;
            Debug.Log("[UILoadingScreen] ✓ ClientScenesReady sent to server");
        }
        else
        {
            Debug.LogWarning("[UILoadingScreen] NetworkClient not active, cannot send ClientScenesReady");
        }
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

    public void PlayerSpawned()
    {
        Debug.Log("[UILoadingScreen] PlayerSpawned called");
        playerSpawned = true;
    }

    public void Finish()
    {
        Debug.Log("[UILoadingScreen] Finish called");

        if (isFinishing)
        {
            Debug.Log("[UILoadingScreen] Already finishing, ignoring duplicate call");
            return;
        }

        isFinishing = true;

        if (activeProgressRoutine != null)
        {
            StopCoroutine(activeProgressRoutine);
            activeProgressRoutine = null;
        }

        if (!panel.activeSelf)
        {
            Debug.LogWarning("[UILoadingScreen] Panel not active, already hidden");
            isFinishing = false;
            return;
        }

        activeFinishRoutine = StartCoroutine(FinishAndHide());
    }

    private IEnumerator SceneProgressRoutine()
    {
        Debug.Log("[UILoadingScreen] SceneProgressRoutine started");
        float fakeProgress = 0f;
        float elapsed = 0f;
        float maxTimeout = 15f;

        while (fakeProgress < 0.99f && elapsed < maxTimeout)
        {
            elapsed += Time.deltaTime;

            if (sceneLoadOp != null)
            {
                float opProgress = Mathf.Clamp01(sceneLoadOp.progress / 0.9f);
                fakeProgress = Mathf.Lerp(fakeProgress, opProgress * 0.9f, Time.deltaTime * 3f);

                if (sceneLoadOp.isDone)
                    fakeProgress = Mathf.Lerp(fakeProgress, 0.95f, Time.deltaTime * 3f);
            }
            else
            {
                fakeProgress += Time.deltaTime * 0.1f;
            }

            UpdateProgress(fakeProgress);
            yield return null;
        }

        if (waitingForNetwork)
        {
            Debug.Log("[UILoadingScreen] Waiting for network client and player spawn");
            yield return new WaitUntil(() => NetworkClient.active && playerSpawned);
        }

        UpdateProgress(1f);

        if (!isFinishing)
        {
            Debug.Log("[UILoadingScreen] SceneProgressRoutine completed, auto-finishing");
            Finish();
        }
    }

    public void UpdateProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (progressBar != null)
            progressBar.value = progress;

        if (progressText != null)
        {
            if (progress < 0.9f)
                progressText.text = $"{(int)(progress * 100)}%";
            else if (progress < 0.99f)
                progressText.text = "Finalizing...";
            else
                progressText.text = "Complete!";
        }
    }

    private IEnumerator FinishAndHide(float fillSpeed = 2.5f)
    {
        Debug.Log("[UILoadingScreen] FinishAndHide started");

        float current = progressBar != null ? progressBar.value : 0f;

        while (current < 1f)
        {
            current = Mathf.MoveTowards(current, 1f, Time.deltaTime * fillSpeed);
            if (progressBar != null) progressBar.value = current;
            if (progressText != null) progressText.text = "Complete!";
            yield return null;
        }

        yield return new WaitForSeconds(0.3f);

        Debug.Log("[UILoadingScreen] Hiding loading screen");
        Hide();
    }

    public void Hide()
    {
        if (debugMode) Debug.Log("[UILoadingScreen] Hide called");

        panel.SetActive(false);
        if (worldUICanvas != null)
            worldUICanvas.gameObject.SetActive(true);

        if (NetworkServer.active && enteringArena)
        {
            GateScript gate = FindObjectOfType<GateScript>();
            if (gate != null)
            {
                gate.timeText.enabled = true;
                gate.StartTimer();
            }
        }

        sceneLoadOp = null;
        waitingForNetwork = false;
        playerSpawned = false;
        isFinishing = false;
        currentRace = "default";
        sentReadyToServer = false; // ✅ Reset for next load

        StopAllRoutines();
    }

    private void StopAllRoutines()
    {
        if (activeProgressRoutine != null)
        {
            StopCoroutine(activeProgressRoutine);
            activeProgressRoutine = null;
        }

        if (activeFinishRoutine != null)
        {
            StopCoroutine(activeFinishRoutine);
            activeFinishRoutine = null;
        }
    }

    private void OnDestroy()
    {
        if (singleton == this)
            singleton = null;
    }
}