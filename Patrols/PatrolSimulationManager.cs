using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Mirror;

public class PatrolSimulationManager : MonoBehaviour
{
    public static PatrolSimulationManager Instance { get; private set; }

    [System.Serializable]
    public class PatrolData
    {
        public string entityId;           // Unique ID for this entity
        public string sceneName;          // Which scene this entity belongs to
        public Vector3[] waypoints;       // Stored waypoint positions
        public float movementSpeed;       // Entity movement speed
        public float waypointWaitTime;    // Wait time at each waypoint
        public float waypointReachedDist; // Distance to consider "reached"

        // Runtime state
        public int currentWaypointIndex;
        public float distanceAlongPath;   // Distance traveled on current segment
        public float waitTimer;           // Time remaining to wait at waypoint
        public bool isWaiting;
        public double lastUpdateTime;
    }

    private Dictionary<string, PatrolData> activePatrols = new Dictionary<string, PatrolData>();
    private HashSet<string> loadedScenes = new HashSet<string>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Track scene loading/unloading
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Track which scenes are currently loaded
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded)
            {
                loadedScenes.Add(scene.name);
            }
        }
    }

    void Update()
    {
        double currentTime = Time.timeAsDouble;

        foreach (var kvp in activePatrols)
        {
            PatrolData patrol = kvp.Value;

            // 🔒 Do NOT simulate patrols for loaded scenes
            if (IsSceneLoaded(patrol.sceneName))
                continue;

            float deltaTime = (float)(currentTime - patrol.lastUpdateTime);
            patrol.lastUpdateTime = currentTime;

            if (patrol.waypoints == null || patrol.waypoints.Length == 0)
                continue;

            SimulatePatrol(patrol, deltaTime);
        }
    }

    void SimulatePatrol(PatrolData patrol, float deltaTime)
    {
        if (patrol.isWaiting)
        {
            patrol.waitTimer -= deltaTime;
            if (patrol.waitTimer <= 0f)
            {
                patrol.isWaiting = false;
                patrol.waitTimer = 0f;
                patrol.distanceAlongPath = 0f;

                // Move to next waypoint
                patrol.currentWaypointIndex = (patrol.currentWaypointIndex + 1) % patrol.waypoints.Length;
            }
            return;
        }

        // Calculate segment
        int nextIndex = (patrol.currentWaypointIndex + 1) % patrol.waypoints.Length;
        Vector3 currentWP = patrol.waypoints[patrol.currentWaypointIndex];
        Vector3 nextWP = patrol.waypoints[nextIndex];
        float segmentLength = Vector3.Distance(currentWP, nextWP);

        // Move along path
        float distanceToMove = patrol.movementSpeed * deltaTime;
        patrol.distanceAlongPath += distanceToMove;

        // Check if reached next waypoint
        if (patrol.distanceAlongPath >= segmentLength - patrol.waypointReachedDist)
        {
            patrol.isWaiting = true;
            patrol.waitTimer = patrol.waypointWaitTime;
            patrol.currentWaypointIndex = nextIndex;
            patrol.distanceAlongPath = 0f;
        }
    }

    // Register a new patrol (called when entity spawns)
    public void RegisterPatrol(string entityId, string sceneName, Vector3[] waypoints,
                               float moveSpeed, float waitTime, float reachedDist)
    {
        if (activePatrols.ContainsKey(entityId))
        {
            Debug.LogWarning($"[PatrolSim] Entity {entityId} already registered");
            return;
        }

        PatrolData patrol = new PatrolData
        {
            entityId = entityId,
            sceneName = sceneName,
            waypoints = waypoints,
            movementSpeed = moveSpeed,
            waypointWaitTime = waitTime,
            waypointReachedDist = reachedDist,
            currentWaypointIndex = 0,
            distanceAlongPath = 0f,
            waitTimer = 0f,
            isWaiting = false,
            lastUpdateTime = Time.timeAsDouble
        };

        activePatrols[entityId] = patrol;
        Debug.Log($"[PatrolSim] Registered patrol for {entityId} in scene {sceneName}");
    }

    // Get current calculated position on patrol path
    public Vector3 GetCurrentPatrolPosition(string entityId)
    {
        if (!activePatrols.TryGetValue(entityId, out PatrolData patrol))
        {
            return Vector3.zero;
        }

        if (patrol.waypoints == null || patrol.waypoints.Length == 0)
            return Vector3.zero;

        if (patrol.isWaiting)
        {
            // Return current waypoint position when waiting
            return patrol.waypoints[patrol.currentWaypointIndex];
        }

        // Calculate position between current and next waypoint
        int nextIndex = (patrol.currentWaypointIndex + 1) % patrol.waypoints.Length;
        Vector3 currentWP = patrol.waypoints[patrol.currentWaypointIndex];
        Vector3 nextWP = patrol.waypoints[nextIndex];
        float segmentLength = Vector3.Distance(currentWP, nextWP);

        float t = Mathf.Clamp01(patrol.distanceAlongPath / segmentLength);
        return Vector3.Lerp(currentWP, nextWP, t);
    }

    // Get patrol state for spawning
    public bool TryGetPatrolState(string entityId, out int waypointIndex, out float distanceAlong,
                                   out bool waiting, out float waitTime)
    {
        if (activePatrols.TryGetValue(entityId, out PatrolData patrol))
        {
            waypointIndex = patrol.currentWaypointIndex;
            distanceAlong = patrol.distanceAlongPath;
            waiting = patrol.isWaiting;
            waitTime = patrol.waitTimer;
            return true;
        }

        waypointIndex = 0;
        distanceAlong = 0f;
        waiting = false;
        waitTime = 0f;
        return false;
    }

    // Update patrol state when entity enters/exits combat
    public void UpdatePatrolSpeed(string entityId, float newSpeed)
    {
        if (activePatrols.TryGetValue(entityId, out PatrolData patrol))
        {
            patrol.movementSpeed = newSpeed;
        }
    }

    public void PausePatrol(string entityId)
    {
        if (activePatrols.TryGetValue(entityId, out PatrolData patrol))
        {
            patrol.movementSpeed = 0f;
        }
    }

    public void ResumePatrol(string entityId, float originalSpeed)
    {
        if (activePatrols.TryGetValue(entityId, out PatrolData patrol))
        {
            patrol.movementSpeed = originalSpeed;
        }
    }

    public void UnregisterPatrol(string entityId)
    {
        activePatrols.Remove(entityId);
    }

    public bool IsSceneLoaded(string sceneName)
    {
        return loadedScenes.Contains(sceneName);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        loadedScenes.Add(scene.name);
        Debug.Log($"[PatrolSim] Scene loaded: {scene.name}");
    }

    void OnSceneUnloaded(Scene scene)
    {
        loadedScenes.Remove(scene.name);
        Debug.Log($"[PatrolSim] Scene unloaded: {scene.name}");
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }
}