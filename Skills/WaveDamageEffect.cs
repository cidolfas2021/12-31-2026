using System;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
namespace uMMORPG
{
    public class WaveDamageEffect : MonoBehaviour
    {
        public enum ArcMode { Full360, Front180 }
        [Header("Set by skill at runtime")]
        public Entity caster;
        public Type casterType;
        public int damageAmount = 0;
        [Header("Match these to ExpandingFireRingGroup values")]
        public float startRadius = 1f;
        public float maxRadius = 12.5f;
        public float expandDuration = 1.5f;
        [Header("Arc")]
        public ArcMode arcMode = ArcMode.Full360;
        private bool initialized = false;
        private Vector3 damageForward; // stored separately from the rotated transform
        private float timer = 0f;
        private float currentRadius = 0f;
        private HashSet<Entity> alreadyHit = new HashSet<Entity>();
        static Collider[] hitsBuffer = new Collider[10000];

        void Update()
        {
            if (!NetworkServer.active) return;
            if (caster == null) { Destroy(gameObject); return; }

            if (!initialized)
            {
                initialized = true;
                if (arcMode == ArcMode.Front180)
                {
                    Vector3 facing = caster.transform.forward;
                    facing.y = 0f;
                    facing.Normalize();

                    // Store the true facing for damage checks
                    damageForward = facing;

                    // Rotate 90 degrees to align particle arc to face correctly
                    if (facing != Vector3.zero)
                        transform.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(0, 90, 0);

                    foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var shape = ps.shape;
                        if (shape.enabled && shape.shapeType == ParticleSystemShapeType.Circle)
                            shape.arc = 180f;
                    }
                }
            }

            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / expandDuration);
            float previousRadius = currentRadius;
            currentRadius = Mathf.Lerp(startRadius, maxRadius, t);

            int hits = Physics.OverlapSphereNonAlloc(
                            transform.position, currentRadius, hitsBuffer);

            for (int i = 0; i < hits; ++i)
            {
                Entity candidate = hitsBuffer[i].GetComponentInParent<Entity>();
                if (candidate == null) continue;
                if (alreadyHit.Contains(candidate)) continue;
                if (candidate.health.current <= 0) continue;
                if (candidate == caster) continue;
                if (!caster.CanAttack(candidate)) continue;

                float dist = Vector3.Distance(transform.position,
                                              candidate.transform.position);
                if (dist < previousRadius) continue;

                if (arcMode == ArcMode.Front180)
                {
                    Vector3 toCandidate = candidate.transform.position - transform.position;
                    toCandidate.y = 0f;
                    if (Vector3.Angle(damageForward, toCandidate) > 90f) continue;
                }

                alreadyHit.Add(candidate);
                caster.combat.DealDamageAt(candidate, damageAmount);
                Debug.Log($"[WaveDamage] Hit {candidate.name} for {damageAmount}");
            }

            if (timer >= expandDuration)
                Destroy(gameObject);
        }
    }
}