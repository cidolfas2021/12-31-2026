using System.Collections.Generic;
using UnityEngine;
using Mirror;
using uMMORPG;

namespace GameZero
{
    public class AoeEffect : MonoBehaviour
    {
        public List<Entity> targets = new List<Entity>();
        public Player caster;
        public int skillLevel;
        public LinearInt damage;
        public LinearInt stunChance;
        public LinearInt stunTime;
        private float remainingCooldown = 0.25f;
        private int monsterLayer;
        private int playerLayer;

        private void Awake()
        {
            monsterLayer = LayerMask.NameToLayer("Monster");
            playerLayer = LayerMask.NameToLayer("Player");

            if (monsterLayer == -1 || playerLayer == -1)
                Debug.LogError("Monster or Player layer not found!");
        }



        private void OnTriggerEnter(Collider co)
        {
            if (!NetworkServer.active)
                return;

            int layer = co.gameObject.layer;

            if (layer != monsterLayer && layer != playerLayer)
                return;

            Combat combat = co.GetComponentInParent<Combat>();
            if (combat == null)
                return;

            Entity entity = combat.entity;
            if (entity == null)
                return;

            if (caster == null)
                caster = GetComponentInParent<Player>();
            if (caster == null)
                return;

            if (!caster.CanAttack(entity))
                return;

            if (targets.Contains(entity))
                return;

            if (entity.health.current <= 0)
                return;

            targets.Add(entity);
            Apply();
        }


        private void OnTriggerExit(Collider co)
        {
            Combat combat = co.GetComponentInParent<Combat>();
            if (combat == null)
                return;

            Entity entity = combat.entity;
            if (entity != null && targets.Contains(entity))
            {
                targets.Remove(entity);
                Debug.Log($"Removed {entity.name} from targets.");
            }
        }

        private void Apply()
        {
            caster = GetComponentInParent<Player>();
            Debug.Log("ApplyDamage method called");

            foreach (Entity co in targets)
            {
                if (co != null && caster != null && caster.combat != null)
                {
                    int damageAmount = caster.combat.damage + damage.Get(skillLevel);
                    Debug.Log($"Dealing {damageAmount} damage to {co.name}");
                    caster.combat.DealDamageAt(co,
                        damageAmount,
                        stunChance.Get(skillLevel),
                        stunTime.Get(skillLevel));
                }
                else
                {
                    Debug.LogWarning("Invalid Entity or caster/combat is null.");
                }
            }
        }
    }
}