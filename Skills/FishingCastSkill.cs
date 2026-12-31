using Mirror;
using System.Collections.Generic;
using uMMORPG;
using UnityEngine;

[CreateAssetMenu(menuName = "uMMORPG Skill/FishingCastSkill", order = 999)]
public class FishingCastSkill : DamageSkill
{
    public GameObject bobberPrefab;

    public override bool CheckSelf(Entity caster, int skillLevel)
    {
        return base.CheckSelf(caster, skillLevel);
    }

    public override bool CheckTarget(Entity caster)
    {
        caster.target = caster; // needed for LookAt
        return true;
    }

    public override bool CheckDistance(Entity caster, int skillLevel, out Vector3 destination)
    {
        destination = caster.transform.position;
        return true;
    }

    public override void Apply(Entity casterEntity, int skillLevel)
    {
        Player player = (Player)casterEntity;
        Vector3 spawnPos = battlescripts.singleton.storedMousePosition;
        Quaternion rot = Quaternion.LookRotation((spawnPos - player.transform.position).normalized);

        // Destroy previous bobber if exists
        if (player.currentBobber != null)
        {
            NetworkServer.Destroy(player.currentBobber.gameObject);
            player.currentBobber = null;
        }

        GameObject go = Instantiate(bobberPrefab, spawnPos, rot);
        NetworkServer.Spawn(go); // Remove player.connectionToClient - let server keep authority

        BobberAttractor bob = go.GetComponent<BobberAttractor>();
        if (bob == null)
        {
            Debug.LogError("Fishing prefab missing BobberAttractor component");
            return;
        }

        bob.caster = player; // This will now set the SyncVar
        bob.bobberTransform = go.transform;
        player.currentBobber = bob; // This will sync to client if currentBobber is a SyncVar

        AttractNearbyFish(go.transform.position, go.transform);
    }

    [Server]
    void AttractNearbyFish(Vector3 bobberPos, Transform bobberTransform)
    {
        float attractionRadius = 20f;

        // Search for all FishEntity in the scene
        EntityScript.FishEntity[] allFish = FindObjectsOfType<EntityScript.FishEntity>();
        foreach (var fish in allFish)
        {
            if (fish == null || !fish.gameObject.activeInHierarchy) continue;

            float dist = Vector3.Distance(fish.transform.position, bobberPos);
            if (dist <= attractionRadius)
            {
                fish.AttractTo(bobberTransform);
            }
        }
    }
}
