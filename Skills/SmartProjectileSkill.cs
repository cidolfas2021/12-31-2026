using UnityEngine;
using UnityEngine.SceneManagement;
using Mirror;
using uMMORPG;

[CreateAssetMenu(menuName = "uMMORPG Skill/Smart Projectile", order = 999)]
public class SmartProjectileSkill : DamageSkill
{
    [Header("Projectile")]
    public ProjectileSkillEffect projectilePrefab;
    public GameObject impactEffectPrefab;

    [Header("Turret Settings")]
    public TurretType turretType = TurretType.LeftRocket;
    public bool cycleTurrets = true;

    [Header("Targetless Settings")]
    public float targetlessSpeed = 50f;
    public float targetlessDistance = 1000f;
    public float targetHeightOffset = 1.5f;

    public override bool CheckTarget(Entity caster) => true;

    public override bool CheckDistance(Entity caster, int skillLevel, out Vector3 destination)
    {
        if (caster.target != null)
        {
            destination = uMMORPG.Utils.ClosestPoint(caster.target, caster.transform.position);
            return uMMORPG.Utils.ClosestDistance(caster, caster.target) <= castRange.Get(skillLevel);
        }

        destination = caster.transform.position + caster.transform.forward * targetlessDistance;
        return true;
    }

    public override void Apply(Entity caster, int skillLevel)
    {
        if (!NetworkServer.active || projectilePrefab == null) return;

        Vector3 targetPos;
        uint targetNetId = 0;

        // Check if has a valid target
        if (caster.target != null && caster.target != caster && caster.target.health.current > 0)
        {
            NetworkIdentity targetIdentity = caster.target.GetComponent<NetworkIdentity>();
            if (targetIdentity != null)
            {
                targetNetId = targetIdentity.netId;
            }

            targetPos = uMMORPG.Utils.ClosestPoint(caster.target, caster.transform.position);
            targetPos.y += targetHeightOffset;
            Debug.Log($"[Skill] Targeting entity: {caster.target.name} at {targetPos}");
        }
        else
        {
            // No target - use mouse position
            Player player = caster as Player;
            if (player != null && player.lastTargetlessPosition != Vector3.zero)
            {
                // Use the stored mouse world position
                targetPos = player.lastTargetlessPosition;
                Debug.Log($"[Skill] Using mouse position: {targetPos}");
            }
            else
            {
                // Fallback: shoot forward
                targetPos = caster.transform.position + caster.transform.forward * targetlessDistance;
                Debug.Log($"[Skill] Fallback - shooting forward to: {targetPos}");
            }
        }

        PlayerSkills skills = caster.GetComponent<PlayerSkills>();
        if (skills == null) return;

        ConsumeRequiredWeaponsAmmo(caster);

        // Determine mount
        Transform mount;
        bool isRocket = turretType == TurretType.LeftRocket || turretType == TurretType.RightRocket;
        mount = (cycleTurrets && isRocket) ? skills.GetNextRocketTurret() : skills.GetTurretByType(turretType);

        if (mount == null)
        {
            mount = caster.transform;
        }

        Transform originalMount = caster.skills.effectMount;
        caster.skills.effectMount = mount;

        // Spawn projectile
        Vector3 spawnPos = mount.position + mount.forward * 2f;
        Vector3 direction = (targetPos - spawnPos).normalized;

        if (direction == Vector3.zero)
        {
            direction = mount.forward;
        }

        GameObject go = Instantiate(projectilePrefab.gameObject, spawnPos, Quaternion.LookRotation(direction));
        SceneManager.MoveGameObjectToScene(go, caster.gameObject.scene);

        // Disable original effect
        ProjectileSkillEffect effect = go.GetComponent<ProjectileSkillEffect>();
        if (effect != null)
        {
            effect.enabled = false;
        }

        // Disable physics
        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.detectCollisions = false;
        }

        // Setup mover with networked data
        TargetlessMover mover = go.GetComponent<TargetlessMover>();
        if (mover == null)
        {
            mover = go.AddComponent<TargetlessMover>();
        }

        // Get caster's netId
        NetworkIdentity casterIdentity = caster.GetComponent<NetworkIdentity>();
        uint casterNetId = casterIdentity != null ? casterIdentity.netId : 0;

        // Set synced variables BEFORE spawning
        mover.casterNetId = casterNetId;
        mover.targetNetId = targetNetId;
        mover.damage = damage.Get(skillLevel);
        mover.stunChance = stunChance.Get(skillLevel);
        mover.stunTime = stunTime.Get(skillLevel);
        mover.moveDirection = direction;
        mover.speed = targetlessSpeed;
        mover.impactEffectPrefab = impactEffectPrefab;

        // NOW spawn on network
        NetworkServer.Spawn(go);

        caster.skills.effectMount = originalMount;
    }

    void ConsumeRequiredWeaponsAmmo(Entity caster)
    {
        if (string.IsNullOrWhiteSpace(requiredWeaponCategory)) return;

        int weaponIndex = caster.equipment.GetEquippedWeaponIndex();
        if (weaponIndex == -1) return;

        WeaponItem itemData = (WeaponItem)caster.equipment.slots[weaponIndex].item.data;
        if (itemData.requiredAmmo == null) return;

        int ammoIndex = caster.equipment.GetItemIndexByName(itemData.requiredAmmo.name);
        if (ammoIndex == -1) return;

        ItemSlot slot = caster.equipment.slots[ammoIndex];
        slot.amount--;
        caster.equipment.slots[ammoIndex] = slot;
    }
}


public class TargetlessMover : NetworkBehaviour
{
    [SyncVar] public uint casterNetId;
    [SyncVar] public uint targetNetId;
    [SyncVar] public int damage;
    [SyncVar] public float stunChance;
    [SyncVar] public float stunTime;
    [SyncVar] public Vector3 moveDirection;
    [SyncVar] public float speed;

    public GameObject impactEffectPrefab; // Set before spawn, not synced

    Vector3 startPosition;
    bool hasHit = false;
    bool colliderReenabled = false;
    bool initialized = false;
    Entity cachedCaster;

    void Start()
    {
        startPosition = transform.position;

        Debug.Log($"[Mover] Start - NetId: {casterNetId}, Direction: {moveDirection}, Speed: {speed}");

        // Cache caster reference
        if (casterNetId != 0)
        {
            if (NetworkServer.spawned.ContainsKey(casterNetId))
            {
                NetworkIdentity identity = NetworkServer.spawned[casterNetId];
                if (identity != null)
                {
                    cachedCaster = identity.GetComponent<Entity>();
                    Debug.Log($"[Mover] Found caster: {(cachedCaster != null ? cachedCaster.name : "null")}");
                }
                else
                {
                    Debug.LogWarning("[Mover] NetworkIdentity was null!");
                }
            }
            else
            {
                Debug.LogWarning($"[Mover] NetId {casterNetId} not found in spawned objects!");
            }
        }
        else
        {
            Debug.LogWarning("[Mover] CasterNetId is 0!");
        }

        // Mark as initialized
        initialized = true;

        // Re-enable collider after brief delay
        Invoke(nameof(ReenableCollider), 0.1f);
    }

    void ReenableCollider()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = true;
            colliderReenabled = true;
        }
    }

    void FixedUpdate()
    {
        // Safety check - if not initialized yet, wait
        if (!initialized)
            return;

        // Only run on server - use NetworkServer.active instead of isServer for safety
        if (!NetworkServer.active || hasHit)
            return;

        // Validate we have required data
        if (moveDirection == Vector3.zero || speed <= 0)
        {
            Debug.LogError($"[Mover] Invalid movement data! Direction: {moveDirection}, Speed: {speed}");
            NetworkServer.Destroy(gameObject);
            return;
        }

        // If caster is null or invalid, destroy
        if (cachedCaster == null || cachedCaster.transform == null)
        {
            Debug.LogError("[Mover] Cached caster is null or destroyed! Destroying projectile.");
            NetworkServer.Destroy(gameObject);
            return;
        }

        // Check if caster's combat component exists
        if (cachedCaster.combat == null)
        {
            Debug.LogError("[Mover] Caster's combat component is null! Destroying projectile.");
            NetworkServer.Destroy(gameObject);
            return;
        }

        float distanceThisFrame = speed * Time.fixedDeltaTime;
        Vector3 currentPos = transform.position;
        Vector3 nextPos = currentPos + moveDirection * distanceThisFrame;

        // Check collisions only after collider enabled
        if (colliderReenabled)
        {
            Vector3 castDirection = nextPos - currentPos;
            float castDistance = castDirection.magnitude;

            RaycastHit[] hits = Physics.SphereCastAll(
                currentPos,
                0.5f,
                castDirection.normalized,
                castDistance,
                ~0,
                QueryTriggerInteraction.Ignore
            );

            foreach (var hit in hits)
            {
                // Ignore caster
                if (hit.collider.transform.root == cachedCaster.transform.root)
                    continue;

                Entity hitEntity = hit.collider.GetComponentInParent<Entity>();

                if (hitEntity != null)
                {
                    // **FIX: Check if caster can actually attack this entity**
                    // This respects PvP zones, flags, and party relationships
                    if (!cachedCaster.CanAttack(hitEntity))
                        continue;

                    if (hitEntity.health != null && hitEntity.health.current > 0)
                    {
                        cachedCaster.combat.DealDamageAt(hitEntity, damage, stunChance, stunTime);
                        hasHit = true;
                        HitTarget(hit.point);
                        return;
                    }
                }

                // Terrain / wall
                if (IsObstacleLayer(hit.collider.gameObject.layer))
                {
                    hasHit = true;
                    HitTarget(hit.point);
                    return;
                }
            }
        }

        // Move projectile
        transform.position = nextPos;

        // Destroy if traveled too far
        if (Vector3.Distance(startPosition, transform.position) > 1000f)
        {
            Debug.Log("[Mover] Max distance reached, destroying");
            NetworkServer.Destroy(gameObject);
        }
    }

    bool IsObstacleLayer(int layer)
    {
        return layer == LayerMask.NameToLayer("Default") ||
               layer == LayerMask.NameToLayer("Terrain") ||
               layer == LayerMask.NameToLayer("Water") ||
               layer == LayerMask.NameToLayer("Environment");
    }

    bool IsFriendly(Entity a, Entity b)
    {
        if (a == null || b == null) return false;

        Player pa = a as Player;
        Player pb = b as Player;
        if (pa != null && pb != null)
        {
            if (pa.party != null && pa.party.InParty() && pb.party != null && pb.party.InParty())
            {
                return pa.party.party.Contains(pb.name);
            }
        }
        return false;
    }

    void HitTarget(Vector3 position)
    {
        Debug.Log($"[Mover] Hit at {position}");

        if (impactEffectPrefab != null && NetworkServer.active && cachedCaster != null)
        {
            GameObject go = Instantiate(impactEffectPrefab, position, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(go, cachedCaster.gameObject.scene);
            NetworkServer.Spawn(go);
            Destroy(go, 5f);
        }

        if (NetworkServer.active)
        {
            NetworkServer.Destroy(gameObject);
        }
    }
}