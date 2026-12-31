using UnityEngine;
using Mirror;
using System.Collections;
using uMMORPG;

public class BobberAttractor : NetworkBehaviour
{
    [Header("Fishing Settings")]
    public float attractionRadius = 12f;
    public float biteDelay = 2f;
    public float reelSpeed = 3f;
    public ScriptableItem fishItem;
    [SerializeField] LayerMask Fish;

    public BoidScript bitingFish = null;
    private bool hasBite = false;

    [Header("Visuals")]
    public LineRenderer line;

    [Header("References")]
    public Transform bobberTransform;

    [SyncVar]
    public bool isReeling = false;

    [SyncVar]
    public uint casterNetId;

    private Player _caster;
    private static readonly Collider[] hitBuffer = new Collider[32];

    public Player caster
    {
        get
        {
            if (_caster == null && casterNetId != 0)
            {
                if (NetworkClient.spawned.ContainsKey(casterNetId))
                {
                    NetworkIdentity netId = NetworkClient.spawned[casterNetId];
                    _caster = netId.GetComponent<Player>();
                }
            }
            return _caster;
        }
        set
        {
            _caster = value;
            if (value != null && value.netIdentity != null)
                casterNetId = value.netIdentity.netId;
        }
    }

    void Start()
    {
        Debug.Log($"🎣 Bobber Y position: {bobberTransform.position.y}");
        Debug.Log($"🎣 Fish LayerMask: {Fish.value} (should NOT be 0)");
        Debug.Log($"🎣 Attraction radius: {attractionRadius}");

        // Find any fish in scene
        BoidScript[] allFish = FindObjectsOfType<BoidScript>();
        Debug.Log($"🐟 Total fish in scene: {allFish.Length}");

        if (allFish.Length > 0)
        {
            Debug.Log($"🐟 Sample fish position: {allFish[0].transform.position}");
            Debug.Log($"🐟 Sample fish layer: {LayerMask.LayerToName(allFish[0].gameObject.layer)}");
        }
        // ✅ Log the Fish LayerMask value
        Debug.Log($"🎣 Fish LayerMask value: {Fish.value}");

        NetworkTransform nt = GetComponent<NetworkTransform>();
        if (nt != null)
        {
            Debug.Log($"✅ NetworkTransform found! Sync Position: {nt.syncPosition}, Interval: {nt.syncInterval}");
        }

        NetworkTransformUnreliable ntu = GetComponent<NetworkTransformUnreliable>();
        if (ntu != null)
        {
            Debug.Log($"✅ NetworkTransformUnreliable found!");
        }

        if (nt == null && ntu == null)
        {
            Debug.LogError("❌ NO NetworkTransform component on bobber!");
        }

        Debug.Log($"Bobber Start - isServer: {isServer}, isClient: {isClient}");
    }

    void OnEnable()
    {
        Debug.Log($"BobberAttractor OnEnable - isServer: {isServer}, NetworkServer.active: {NetworkServer.active}");
        // Don't start scanning here - wait for OnStartServer
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        Debug.Log("🟢 OnStartServer called - starting fish scanning");
        InvokeRepeating(nameof(ScanForFish), 0.5f, 0.5f);
    }

    void OnDisable()
    {
        CancelInvoke(nameof(ScanForFish));
    }

    void LateUpdate()
    {
        DrawFishingLine();
    }

    private void DrawFishingLine()
    {
        if (!caster || !line || !bobberTransform) return;

        fishingpoletip tip = caster.GetComponentInChildren<fishingpoletip>();
        if (tip == null || tip.fishingrodtip == null) return;

        Transform rodTip = tip.fishingrodtip.transform;

        line.positionCount = 2;
        line.useWorldSpace = true;
        line.SetPosition(0, rodTip.position);
        line.SetPosition(1, bobberTransform.position);
    }

    [Server]
    void FixedUpdate()
    {
        if (isReeling && bobberTransform != null && caster != null)
        {
            Vector3 targetPos = caster.transform.position;
            Vector3 oldPos = bobberTransform.position;

            bobberTransform.position = Vector3.MoveTowards(
                bobberTransform.position,
                targetPos,
                reelSpeed * Time.fixedDeltaTime
            );

            RpcSyncBobberPosition(bobberTransform.position);

            if (bitingFish != null)
            {
                bitingFish.myPosition = bobberTransform.position + Vector3.down * 0.3f;
                bitingFish.transform.position = bitingFish.myPosition;

                if (Vector3.Distance(bobberTransform.position, targetPos) < 0.5f)
                {
                    CatchFish();
                }
            }
            else if (Vector3.Distance(bobberTransform.position, targetPos) < 0.5f)
            {
                NetworkServer.Destroy(gameObject);
                hasBite = false;
            }
        }
    }

    [ClientRpc]
    void RpcSyncBobberPosition(Vector3 newPosition)
    {
        if (!isServer && bobberTransform != null)
        {
            bobberTransform.position = newPosition;
        }
    }

    [Server]
    void ScanForFish()
    {
        if (hasBite || bobberTransform == null)
        {
            Debug.Log($"⏭️ Scan skipped - hasBite: {hasBite}, bobber null: {bobberTransform == null}");
            return;
        }

        Vector3 pos = bobberTransform.position;

        Debug.Log($"🔍 [Frame {Time.frameCount}] Scanning at Y={pos.y:F2}, radius={attractionRadius}");

        int count = Physics.OverlapSphereNonAlloc(
            pos,
            attractionRadius,
            hitBuffer,
            Fish,
            QueryTriggerInteraction.Collide
        );

        Debug.Log($"📊 Found {count} colliders (LayerMask={Fish.value})");

        // ✅ Log ALL colliders found, even invalid ones
        for (int i = 0; i < count; i++)
        {
            var c = hitBuffer[i];
            if (c != null)
            {
                Debug.Log($"  Collider {i}: '{c.gameObject.name}' | Layer: {LayerMask.LayerToName(c.gameObject.layer)} | HasBoidScript: {c.GetComponent<BoidScript>() != null}");
            }
        }

        BoidScript nearest = null;
        float nearestDistSq = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            var c = hitBuffer[i];
            if (!c) continue;

            var fish = c.GetComponent<BoidScript>();
            if (!fish)
            {
                Debug.Log($"⚠️ '{c.name}' has no BoidScript");
                continue;
            }

            if (fish.isHooked)
            {
                Debug.Log($"⚠️ '{fish.name}' already hooked");
                continue;
            }

            float distSq = (fish.transform.position - pos).sqrMagnitude;
            float dist = Mathf.Sqrt(distSq);

            Debug.Log($"🐟 VALID: '{fish.name}' at {dist:F2}m (Y={fish.transform.position.y:F2})");

            if (distSq < nearestDistSq)
            {
                nearest = fish;
                nearestDistSq = distSq;
            }
        }

        if (nearest != null)
        {
            Debug.Log($"✅ Attracting: {nearest.name} at {Mathf.Sqrt(nearestDistSq):F2}m");

            // ✅ DON'T call AttractTo here - let BeginBite handle it
            // nearest.AttractTo(bobberTransform); // <-- REMOVED

            StartCoroutine(BiteAfterDelay(nearest));
        }
        else
        {
            Debug.Log("❌ No valid fish in range");
        }
    }

    [Server]
    IEnumerator BiteAfterDelay(BoidScript fish)
    {
        Debug.Log($"⏳ Waiting {biteDelay}s for bite...");
        yield return new WaitForSeconds(biteDelay);

        if (!hasBite && fish != null && !fish.isHooked)
        {
            Debug.Log($"✅ Bite delay complete, hooking fish: {fish.name}");
            HookFish(fish);
        }
        else
        {
            Debug.Log($"❌ Bite cancelled - hasBite:{hasBite}, fish null:{fish == null}, already hooked:{fish?.isHooked}");
        }
    }

    [Server]
    private void HookFish(BoidScript fish)
    {
        Debug.Log($"🎣 HookFish called for: {fish.name}");

        bitingFish = fish;
        hasBite = true;

        fish.BeginBite(bobberTransform); // This calls AttractTo internally

        RpcOnBite();

        Debug.Log($"✅ Fish hooked successfully: isHooked={fish.isHooked}");
    }

    [ClientRpc]
    void RpcOnBite()
    {
        Debug.Log("🎣 CLIENT: A fish is biting!");
        StopCoroutine("BobberBiteJolt");
        StartCoroutine("BobberBiteJolt");
    }

    IEnumerator BobberBiteJolt()
    {
        if (bobberTransform == null) yield break;

        Vector3 originalPos = bobberTransform.localPosition;
        Vector3 downPos = originalPos + Vector3.down * 0.25f;
        float speed = 10f;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime * speed;
            bobberTransform.localPosition = Vector3.Lerp(originalPos, downPos, t);
            yield return null;
        }

        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * speed;
            bobberTransform.localPosition = Vector3.Lerp(downPos, originalPos, t);
            yield return null;
        }
    }

    [Server]
    public void CatchFish()
    {
        Debug.Log("🎉 CatchFish() STARTED");

        if (bitingFish != null)
        {
            bitingFish.ReleaseAttraction();
            GiveFishToPlayer();
            Destroy(bitingFish.gameObject);
        }

        bitingFish = null;
        hasBite = false;

        if (bobberTransform != null)
        {
            NetworkServer.Destroy(bobberTransform.gameObject);
        }

        Debug.Log("✅ CatchFish() COMPLETE");
    }

    [Server]
    private void GiveFishToPlayer()
    {
        if (caster == null || fishItem == null)
        {
            Debug.LogWarning("Cannot give fish - caster or fishItem is null");
            return;
        }

        PlayerInventory inv = caster.GetComponent<PlayerInventory>();
        if (inv == null)
        {
            Debug.LogWarning("Player has no inventory component");
            return;
        }

        Item item = new Item(fishItem);
        bool added = inv.Add(item, 1);

        if (added)
        {
            Debug.Log($"🎁 Player received: {fishItem.name}");
        }
        else
        {
            Debug.LogWarning("❌ Inventory full - fish not added");
        }
    }

    [Server]
    public void ReleaseFish()
    {
        if (bitingFish != null)
        {
            bitingFish.ReleaseAttraction();
            bitingFish = null;
        }
        hasBite = false;
    }

    public BoidScript GetBitingFish() => bitingFish;

    [Server]
    public void ServerSetPosition(Vector3 pos)
    {
        if (bobberTransform != null)
        {
            bobberTransform.position = pos;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (bobberTransform == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(bobberTransform.position, attractionRadius);
    }
}