using UnityEngine;
using Mirror;
using UnityEngine.AI;
using System.Collections.Generic;
using uMMORPG;
using System.Linq;

[RequireComponent(typeof(Entity))]
[RequireComponent(typeof(NavMeshAgent))]
public class CombatPatrolController : NetworkBehaviour
{
    [Header("Waypoint Settings")]
    public string pathsParentName = "paths";
    public float movementSpeed = 3f;
    public float waypointReachedDistance = 0.5f;
    public float waitTimeAtWaypoint = 2f;
    private bool patrolStarted = false;
    private int lastTargetedWaypoint = 0;

    [Header("Position Tracking")]
    private Vector3 startPatrolPosition;
    private Vector3 originalSpawnPosition;
    private Vector3 leaderSpawnPosition;

    [Header("Animation")]
    public Animator animator;
    private string movingBoolName = "MOVING";

    [Header("Formation Settings")]
    public bool isLeader = true;
    public string formationGroupId;
    private Vector3 combatAnchor;
    public Vector3 formationOffset = Vector3.zero;
    public enum FormationType { Circle, Line, VFormation, Box }
    public FormationType formationType = FormationType.Circle;
    public float formationRadius = 5f;

    [Header("Optimization")]
    [Tooltip("How often to run update logic (in seconds). Lower = more responsive but more CPU. 0.1 = 10 times per second")]
    
    private float updateTimer = 0f;
    private float updateInterval = 0.2f; // Update 5 times per second
    private float lastUpdate = 0f;
    [Header("Debug")]
    public bool debugWaypoints = false;
    public bool showDebugLogs = false;

    public enum MinionBehaviorOnLeaderDeath { ReturnToSpawn, WaitAtLastPosition, PatrolIndependently }
    public MinionBehaviorOnLeaderDeath minionBehavior = MinionBehaviorOnLeaderDeath.ReturnToSpawn;

    // Runtime - CACHED COMPONENTS (avoid GetComponent every frame)
    private NavMeshAgent agent;
    private Entity entity;
    private Monster monster;
    private Npc npc;
    private Health monsterHealth; // ✅ CACHE THIS
    private MonsterSkills monsterSkills; // ✅ CACHE THIS

    private Transform[] waypoints;
    private int currentWaypointIndex = 0;
    private bool waiting = false;
    private float waitTimer = 0f;
    private bool wasInCombat = false;
    private int savedWaypointIndex = -1;
    private int patrolTargetIndex = -1;
    private Vector3 savedPatrolDestination;
    private Vector3 targetFormationPosition;

    [SyncVar(hook = nameof(OnMovingStateChanged))]
    private bool isMoving = false;

    [SyncVar]
    public bool isPausedForDialogue = false;

    bool waypointsInitialized;

    // ✅ CACHE the combat check instead of computing every frame
    private bool cachedInCombat = false;
    private float combatCheckTimer = 0f;
    private const float COMBAT_CHECK_INTERVAL = 0.2f; // Check combat status 5 times per second

    bool InCombat
    {
        get
        {
            // Only recalculate if enough time has passed
            if (Time.time - combatCheckTimer > COMBAT_CHECK_INTERVAL)
            {
                combatCheckTimer = Time.time;
                cachedInCombat = monster != null &&
                                 monster.target != null &&
                                 monster.target.gameObject != null &&
                                 monster.target.health != null &&
                                 monster.target.health.current > 0;
            }
            return cachedInCombat;
        }
    }

    public CombatPatrolController leader;
    private bool waitingForLeader = false;

    private static Dictionary<string, CombatPatrolController> leadersByGroup = new();
    private readonly List<CombatPatrolController> minions = new();

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        entity = GetComponent<Entity>();
        monster = GetComponent<Monster>();
        npc = GetComponent<Npc>();
        animator = animator != null ? animator : GetComponent<Animator>();

        // ✅ CACHE THESE COMPONENTS
        if (monster != null)
        {
            monsterHealth = monster.health;
            monsterSkills = monster.skills as MonsterSkills;
        }

        agent.autoBraking = false;
        agent.autoRepath = true;
        agent.stoppingDistance = waypointReachedDistance;
        agent.speed = movementSpeed;

        // ✅ Randomize initial update timer to stagger entity updates
        updateTimer = Random.Range(0f, updateInterval);
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        AssignLeader();

        if (monster != null)
            originalSpawnPosition = transform.position;

        if (!isLeader)
        {
            startPatrolPosition = transform.position;
            if (leader != null)
                leaderSpawnPosition = leader.transform.position;
        }
    }

    void LateUpdate()
    {
        if (!isServer && !isClient) return;

        // ✅ Only update animation, keep this in LateUpdate for smooth visuals
        if (monster != null && animator != null)
        {
            bool shouldMove = isMoving || agent.velocity.sqrMagnitude > 0.0025f; // sqrMagnitude is faster
            animator.SetBool("MOVING", shouldMove);
            animator.SetBool("IDLE", !shouldMove);
        }

        if (npc != null && animator != null)
        {
            animator.SetBool("MOVING", isMoving || agent.velocity.sqrMagnitude > 0.0025f);
        }
    }

    #region Leader / Minion

    [Server]
    public void AssignLeader()
    {
        if (!string.IsNullOrEmpty(formationGroupId))
        {
            if (isLeader)
            {
                leader = this;
                leadersByGroup[formationGroupId] = this;
            }
            else
            {
                if (!leadersByGroup.TryGetValue(formationGroupId, out leader))
                {
                    Invoke(nameof(RetryAssignLeader), 0.1f);
                    return;
                }

                if (leader != null)
                {
                    leader.RegisterMinion(this);
                    leaderSpawnPosition = leader.transform.position;
                    formationOffset = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f));
                }
            }
        }
    }

    [Server]
    void RetryAssignLeader()
    {
        if (leader == null && !isLeader)
        {
            if (leadersByGroup.TryGetValue(formationGroupId, out leader) && leader != null)
            {
                leader.RegisterMinion(this);
                leaderSpawnPosition = leader.transform.position;
                formationOffset = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f));
            }
        }
    }

    [Server]
    public void RegisterMinion(CombatPatrolController minion)
    {
        if (!minions.Contains(minion))
            minions.Add(minion);
    }

    [Server]
    public void UnregisterMinion(CombatPatrolController minion)
    {
        minions.Remove(minion);
    }

    [Server]
    public List<CombatPatrolController> GetMinions()
    {
        return minions;
    }

    #endregion

    #region Animation

    void OnMovingStateChanged(bool oldVal, bool newVal)
    {
        if (animator != null)
            animator.SetBool(movingBoolName, newVal);
    }

    [Server]
    void SetMovingState(bool moving)
    {
        if (isMoving != moving)
            isMoving = moving;
    }

    #endregion

    #region Waypoints

    public void InitializeWaypoints()
    {
        GameObject pathsParent = GameObject.Find(pathsParentName);
        if (!pathsParent)
        {
            if (debugWaypoints)
                Debug.LogWarning($"[{gameObject.name}] Paths parent '{pathsParentName}' not found - skipping patrol");
            return;
        }

        string pathName = gameObject.name.Replace("(Clone)", "").Replace(" ", "") + "Path";
        Transform pathTransform = pathsParent.transform.Cast<Transform>()
                                 .FirstOrDefault(t => t.name.ToLower() == pathName.ToLower());

        if (!pathTransform)
        {
            if (debugWaypoints)
                Debug.LogWarning($"[{gameObject.name}] Path '{pathName}' not found under '{pathsParentName}' - skipping patrol");
            return;
        }

        waypoints = pathTransform.GetComponentsInChildren<Transform>()
                                 .Where(t => t != pathTransform).ToArray();

        if (waypoints.Length == 0)
        {
            if (debugWaypoints)
                Debug.LogWarning($"[{gameObject.name}] Path '{pathName}' has no waypoints");
            return;
        }

        for (int i = 0; i < waypoints.Length; i++)
            waypoints[i].position = SnapToNavMesh(waypoints[i].position);

        if (debugWaypoints)
            Debug.Log($"[{gameObject.name}] ✓ Initialized {waypoints.Length} waypoints from '{pathName}'");
    }

    public void GoToClosestWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        int closest = 0;
        float minDist = float.MaxValue;

        for (int i = 0; i < waypoints.Length; i++)
        {
            float dist = Vector3.Distance(transform.position, waypoints[i].position);
            if (dist < minDist)
            {
                minDist = dist;
                closest = i;
            }
        }

        currentWaypointIndex = closest;
        agent.SetDestination(waypoints[currentWaypointIndex].position);
        agent.isStopped = false;
    }

    Vector3 SnapToNavMesh(Vector3 pos)
    {
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            return hit.position;
        return pos;
    }

    #endregion

    #region Update Loop

    [ServerCallback]
    void Update()
    {
        if (Time.time - lastUpdate < updateInterval) return;
        lastUpdate = Time.time;
        // ✅ THROTTLE UPDATE - Only run logic every updateInterval seconds
        updateTimer += Time.deltaTime;
        if (updateTimer < updateInterval)
            return;

        updateTimer = 0f;

        // Safety check
        if (agent == null || !agent.isOnNavMesh)
            return;

        if (!waypointsInitialized && isLeader)
        {
            Instance instance = GetComponentInParent<Instance>();
            if (instance != null || GameObject.Find(pathsParentName) != null)
            {
                InitializeWaypoints();

                if (waypoints != null && waypoints.Length > 0)
                {
                    GoToClosestWaypoint();
                    patrolStarted = false;
                    agent.isStopped = false;
                    waypointsInitialized = true;
                }
            }
        }

        // ✅ Use cached health reference
        if (monster != null && monsterHealth != null && monsterHealth.current <= 0)
        {
            if (monster.startPosition != originalSpawnPosition)
                monster.startPosition = originalSpawnPosition;

            agent.isStopped = true;
            SetMovingState(false);
            return;
        }

        if (!isLeader && leader != null && monster != null)
        {
            if (monster.target == null && leader.monster != null && leader.monster.target != null)
                monster.target = leader.monster.target;
        }

        if (npc != null)
        {
            UpdateNpc();
            UpdateNpcPatrol();
            return;
        }

        if (isLeader && !InCombat)
            UpdateLeaderPatrol();

        if (!isLeader && leader != null)
            UpdateMinionFormation();
    }

    #endregion

    #region Leader Patrol

    void UpdateNpcPatrol()
    {
        if (waypoints == null || waypoints.Length == 0 || agent == null)
            return;

        if (isPausedForDialogue)
            return;

        if (!patrolStarted)
        {
            patrolStarted = true;
            agent.SetDestination(waypoints[currentWaypointIndex].position);
        }

        if (!waiting && agent.remainingDistance <= waypointReachedDistance)
        {
            waiting = true;
            waitTimer = waitTimeAtWaypoint;
            SetMovingState(false);
        }

        if (waiting)
        {
            waitTimer -= updateInterval; // ✅ Use updateInterval instead of Time.deltaTime
            if (waitTimer <= 0f)
            {
                waiting = false;
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
        }

        SetMovingState(agent.velocity.sqrMagnitude > 0.0025f);
    }

    [Server]
    void UpdateLeaderPatrol()
    {
        if (monster == null || agent == null || !agent.isOnNavMesh || monsterHealth == null)
            return;

        if (monster.state != "CASTING")
            monster.animator.SetBool("MOVING", true);

        if (waypoints == null || waypoints.Length == 0)
            return;

        if (monster.target != null && monster.target.gameObject == null)
            monster.target = null;

        bool inCombat = InCombat;

        if (inCombat && monsterHealth.current > 0)
        {
            if (!wasInCombat)
            {
                if (isLeader)
                    startPatrolPosition = transform.position;

                if (isLeader)
                    combatAnchor = startPatrolPosition;

                foreach (var minion in minions)
                {
                    if (minion.monster != null)
                    {
                        minion.startPatrolPosition = combatAnchor;
                        minion.combatAnchor = combatAnchor;
                        minion.agent.SetDestination(combatAnchor);
                    }
                }
            }

            if (monster.target != null)
            {
                agent.isStopped = false;
                agent.SetDestination(monster.target.transform.position);
                SetMovingState(agent.velocity.sqrMagnitude > 0.0025f);
            }
        }

        if (!inCombat && wasInCombat && monsterHealth.current > 0)
        {
            agent.isStopped = false;
            currentWaypointIndex = (savedWaypointIndex + 1) % waypoints.Length;

            if (monster != null)
            {
                monster.startPosition = transform.position;
            }

            Vector3 returnPos = isLeader ? waypoints[(savedWaypointIndex + 1) % waypoints.Length].position : combatAnchor;
            agent.SetDestination(returnPos);
        }

        if (!inCombat && monsterHealth.current > 0)
        {
            if (monster != null && monster.target != null)
            {
                return;
            }

            if (monster != null)
                monster.startPosition = transform.position;

            if (!waiting && !agent.pathPending && agent.remainingDistance <= waypointReachedDistance)
            {
                waiting = true;
                waitTimer = waitTimeAtWaypoint;
                SetMovingState(false);
            }

            if (waiting)
            {
                waitTimer -= updateInterval; // ✅ Use updateInterval
                if (waitTimer <= 0f)
                {
                    waiting = false;
                    currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                    savedWaypointIndex = currentWaypointIndex;
                    agent.SetDestination(waypoints[currentWaypointIndex].position);
                }
            }

            SetMovingState(agent.velocity.sqrMagnitude > 0.0025f);
        }

        wasInCombat = inCombat;
    }

    #endregion

    #region Minion Formation

    void UpdateMinionFormation()
    {
        if (agent == null || !agent.isOnNavMesh || monster == null || monsterHealth == null)
            return;

        if (startPatrolPosition == Vector3.zero)
            startPatrolPosition = transform.position;

        if (monster != null && monster.state != "CASTING")
        {
            monster.animator.SetBool("MOVING", true);
        }

        bool leaderIsDead = leader == null ||
                           (leader.monster != null && leader.monsterHealth != null && leader.monsterHealth.current <= 0) ||
                           leader.gameObject == null;

        if (leaderIsDead)
        {
            HandleLeaderDeath();
            return;
        }
        else if (waitingForLeader)
        {
            waitingForLeader = false;
            leaderSpawnPosition = leader.transform.position;
            if (showDebugLogs)
                Debug.Log($"{name}: Leader respawned! Resuming formation.");
        }

        Vector3 leaderPosition = leader.transform.position;
        var siblings = leader.GetMinions();
        if (siblings.Count == 0) return;

        int index = siblings.IndexOf(this);
        if (index < 0) index = 0;
        int total = siblings.Count;

        Vector3 offset = formationOffset;

        switch (formationType)
        {
            case FormationType.Circle:
                float angle = (360f / total) * index * Mathf.Deg2Rad;
                offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * formationRadius;
                break;
            case FormationType.Line:
                offset = new Vector3((index - total / 2f) * formationRadius, 0, -formationRadius);
                break;
            case FormationType.VFormation:
                float side = (index % 2 == 0) ? -1 : 1;
                int row = index / 2;
                offset = new Vector3(side * (row + 1) * formationRadius * 0.5f, 0, -(row + 1) * formationRadius);
                break;
            case FormationType.Box:
                int size = Mathf.CeilToInt(Mathf.Sqrt(total));
                int r = index / size;
                int c = index % size;
                offset = new Vector3((c - size / 2f) * formationRadius, 0, (r - size / 2f) * formationRadius);
                break;
        }

        targetFormationPosition = leaderPosition + leader.transform.rotation * offset;

        if (NavMesh.SamplePosition(targetFormationPosition, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            targetFormationPosition = hit.position;

        if (monster != null)
        {
            monster.startPosition = leader.transform.position;
        }

        bool hasTarget = monster != null && monster.target != null && monster.target.health.current > 0;

        if (hasTarget)
        {
            float attackRange = monsterSkills != null ? monsterSkills.CurrentCastRange() : 5f;
            float distanceToTarget = Vector3.Distance(transform.position, monster.target.transform.position);

            if (distanceToTarget <= attackRange)
            {
                agent.isStopped = true;
                agent.ResetPath();
                SetMovingState(false);
            }
            else
            {
                Vector3 destination = uMMORPG.Utils.ClosestPoint(monster.target, transform.position);
                agent.isStopped = false;
                agent.SetDestination(destination);
                SetMovingState(true);
            }
        }
        else
        {
            agent.isStopped = false;
            agent.SetDestination(targetFormationPosition);
            SetMovingState(true);
        }

        if (monster != null && monster.state == "IDLE")
        {
            monster.animator.SetBool("IDLE", true);
        }
    }

    [Server]
    void HandleLeaderDeath()
    {
        if (!waitingForLeader)
        {
            waitingForLeader = true;
            if (showDebugLogs)
                Debug.Log($"{name}: Leader died! Behavior: {minionBehavior}");
        }

        if (monster != null && monster.target != null)
        {
            monster.target = null;
        }

        switch (minionBehavior)
        {
            case MinionBehaviorOnLeaderDeath.ReturnToSpawn:
                float distanceToSpawn = Vector3.Distance(transform.position, originalSpawnPosition);
                if (distanceToSpawn > waypointReachedDistance)
                {
                    agent.isStopped = false;
                    agent.SetDestination(originalSpawnPosition);
                    SetMovingState(true);
                }
                else
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                    SetMovingState(false);
                }
                break;

            case MinionBehaviorOnLeaderDeath.WaitAtLastPosition:
                agent.isStopped = true;
                agent.ResetPath();
                SetMovingState(false);
                break;

            case MinionBehaviorOnLeaderDeath.PatrolIndependently:
                if (waypoints != null && waypoints.Length > 0)
                {
                    if (!waiting && !agent.pathPending && agent.remainingDistance <= waypointReachedDistance)
                    {
                        waiting = true;
                        waitTimer = waitTimeAtWaypoint;
                        SetMovingState(false);
                    }

                    if (waiting)
                    {
                        waitTimer -= updateInterval;
                        if (waitTimer <= 0f)
                        {
                            waiting = false;
                            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                            agent.SetDestination(waypoints[currentWaypointIndex].position);
                        }
                    }

                    SetMovingState(agent.velocity.sqrMagnitude > 0.0025f);
                }
                else
                {
                    agent.isStopped = true;
                    SetMovingState(false);
                }
                break;
        }
    }

    #endregion

    #region Monster / NPC

    void UpdateMonster()
    {
        if (monster.target != null && monster.target.health.current > 0)
        {
            agent.SetDestination(monster.target.transform.position);
            SetMovingState(agent.velocity.sqrMagnitude > 0.0025f);
        }
    }

    [Server]
    public void SetNpcPauseServer(bool pause)
    {
        isPausedForDialogue = pause;
        if (pause)
        {
            agent.isStopped = true;
            agent.ResetPath();
            waiting = false;
            waitTimer = 0f;
        }
        else
        {
            agent.isStopped = false;
            if (waypoints != null && waypoints.Length > 0)
            {
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
        }
        SetMovingState(false);
    }

    void UpdateMonsterIdle()
    {
        SetMovingState(agent.velocity.sqrMagnitude > 0.0025f);
    }

    [Command]
    public void CmdSetNpcPause(bool pause)
    {
        isPausedForDialogue = pause;
    }

    [Server]
    void UpdateNpc()
    {
        if (isPausedForDialogue)
        {
            agent.isStopped = true;
            SetMovingState(false);
        }
        else
        {
            agent.isStopped = false;
            SetMovingState(agent.velocity.sqrMagnitude > 0.0025f);
        }
    }

    #endregion

    #region Waypoints Public API

    public void InitializeWaypointsPublic()
    {
        InitializeWaypoints();
    }

    public void GoToClosestWaypointPublic()
    {
        GoToClosestWaypoint();
    }

    public Transform[] GetWaypoints()
    {
        return waypoints ?? new Transform[0];
    }

    #endregion
}