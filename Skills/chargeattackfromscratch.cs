using System.Collections;
using UnityEngine;
using Mirror;
using GameZero;
using UnityEngine.AI;

namespace uMMORPG
{
    [CreateAssetMenu(menuName = "uMMORPG Skill/chargeattack", order = 999)]
    public class chargeattackfromscratch : BuffSkill
    {
        [Header("Charge Settings")]
        public float chargeSpeed = 15f;
        public float chargeDuration = 2f;
        public float stopDistance = 2f;

        [Header("Animation")]
        public float speedMultiplier = 1.75f; // 🔥 makes it feel fast

        public override bool CheckTarget(Entity caster)
        {
            return caster.target != null && caster.CanAttack(caster.target);
        }

        public override bool CheckDistance(Entity caster, int skillLevel, out Vector3 destination)
        {
            if (caster.target != null)
            {
                destination = Utils.ClosestPoint(caster.target, caster.transform.position);
                return Utils.ClosestDistance(caster, caster.target) <= castRange.Get(skillLevel);
            }

            destination = caster.transform.position;
            return false;
        }

        public override void Apply(Entity caster, int skillLevel)
        {
            caster.skills.AddOrRefreshBuff(new Buff(this, skillLevel));
            SpawnEffect(caster, caster.target);

            if (caster.isServer)
            {
                Player player = caster as Player;
                if (player != null)
                {
                    battlescripts bs = player.GetComponent<battlescripts>();
                    if (bs != null)
                    {
                        // ✅ Pass netId to RPC — includes ALL clients now
                        bs.RpcChargeAttack(caster.target.netIdentity.netId);
                    }
                    else
                    {
                        Debug.LogError("[ChargeSkill] battlescripts component not found on player!");
                    }
                }
            }
        }

        public IEnumerator ChargeToTarget(Entity casterEntity, Entity target)
        {
            if (target == null) { Debug.LogError("[Charge] Target is null"); yield break; }

            Player player = casterEntity as Player;
            if (player == null) { Debug.LogError("[Charge] Player is null"); yield break; }

            battlescripts bs = player.GetComponent<battlescripts>();
            Animator[] animators = bs != null ? bs.cachedAnimators : null;

            NavMeshAgent agent = player.GetComponent<NavMeshAgent>();
            CharacterController controller = player.GetComponent<CharacterController>();

            if (agent != null)
            {
                agent.isStopped = true;
                agent.updatePosition = false;
                agent.updateRotation = false;
            }

            if (bs != null) bs.charging = true;
            StartChargeAnim(animators); // ✅ this was removed at some point
            float distance = Vector3.Distance(player.transform.position, target.transform.position);
            float travelTime = distance / (chargeSpeed * speedMultiplier);
            float elapsed = 0f;

            while (elapsed < travelTime && target != null && target.health.current > 0)
            {
                Vector3 toTarget = target.transform.position - player.transform.position;
                float dist = toTarget.magnitude;

                if (dist <= stopDistance) break;

                Vector3 direction = toTarget.normalized;

                // ✅ Clamp movement so we never travel further than the remaining distance
                float moveDistance = Mathf.Min(chargeSpeed * speedMultiplier * Time.deltaTime, dist - stopDistance);
                Vector3 move = direction * moveDistance;

                if (controller != null)
                    controller.Move(move);
                else
                    player.transform.position += move;

                player.transform.forward = Vector3.Slerp(
                    player.transform.forward,
                    direction,
                    Time.deltaTime * 20f
                );

                elapsed += Time.deltaTime;
                yield return null;
            }

            if (animators != null)
                foreach (Animator anim in animators)
                    if (anim != null) anim.SetBool("CHARGING", false);

            if (bs != null) bs.charging = false;

            

            // Server deals damage
            if (casterEntity.isServer && target != null)
            {
                if (Vector3.Distance(player.transform.position, target.transform.position) <= stopDistance + 0.5f)
                {
                    target.health.current -= 120;
                }
            }

            // Restore NavMeshAgent
            if (agent != null)
            {
                agent.updatePosition = true;
                agent.updateRotation = true;
                agent.isStopped = false;
                agent.Warp(player.transform.position);
            }

            yield return null;

            if (player.isLocalPlayer)
            {
                Debug.Log("[Charge] isLocalPlayer confirmed — calling TryUse(0)");
                ((PlayerSkills)player.skills).TryUse(0, true);
            }
        }

        void TriggerArrivalAttack(Animator[] animators, Player player)
        {
            
            // ✅ Resume auto-attack by re-engaging the player's target
            // uMMORPG will pick up from here naturally once agent is restored
            if (player != null)
            {
                Debug.Log("[ChargeSkill] Arrived at target — attack triggered.");
            }
        }
        void StartChargeAnim(Animator[] animators)
        {
            if (animators == null) return;
            foreach (Animator anim in animators)
            {
                if (anim == null) continue;
                anim.applyRootMotion = false;

                // ✅ Check if CHARGING parameter actually exists in this animator
                bool paramExists = false;
                foreach (var param in anim.parameters)
                {
                    if (param.name == "CHARGING") { paramExists = true; break; }
                }
                Debug.Log($"[Charge] {anim.gameObject.name} — CHARGING param exists: {paramExists}");

                anim.SetBool("CHARGING", true);
                Debug.Log($"[Charge] {anim.gameObject.name} — CHARGING value after set: {anim.GetBool("CHARGING")}");
            }
        }

        void StopChargeAnim(Animator[] animators)
        {
            if (animators == null) return;
            foreach (Animator anim in animators)
            {
                if (anim == null) continue;
                anim.SetBool("CHARGING", false);
            }
        }

    }
    }

