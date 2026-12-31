using System;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
namespace uMMORPG
{
    public class WaveHealEffect : MonoBehaviour
    {
        [Header("Set by skill at runtime")]
        public Entity caster;
        public Type casterType;
        public int healthAmount = 0;
        public int manaAmount = 0;
        [Header("Match these to ExpandingFireRingGroup values")]
        public float startRadius = 1f;
        public float maxRadius = 12.5f;
        public float expandDuration = 1.5f;
        private float timer = 0f;
        private float currentRadius = 0f;
        [Header("Wave settings")]
        public float expandSpeed = 8f;
        private HashSet<Entity> alreadyHealed = new HashSet<Entity>();
        private bool casterHealed = false;
        static Collider[] hitsBuffer = new Collider[10000];

        void Update()
        {
            if (!NetworkServer.active) return;
            if (caster == null) { Destroy(gameObject); return; }

            // heal caster on first update frame once caster reference is set
            if (!casterHealed)
            {
                casterHealed = true;
                alreadyHealed.Add(caster);
                caster.health.current += healthAmount;
                caster.mana.current += manaAmount;
                Debug.Log($"[WaveHeal] Healed caster {caster.name} immediately. healthAmount={healthAmount}");
            }

            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / expandDuration);
            float previousRadius = currentRadius;
            currentRadius = Mathf.Lerp(startRadius, maxRadius, t);
            int hits = Physics.OverlapSphereNonAlloc(transform.position, currentRadius, hitsBuffer);
            for (int i = 0; i < hits; ++i)
            {
                Entity candidate = hitsBuffer[i].GetComponentInParent<Entity>();
                if (candidate == null) continue;
                if (alreadyHealed.Contains(candidate)) continue;
                if (candidate.health.current <= 0) continue;
                if (candidate.GetType() != casterType) continue;
                float dist = Vector3.Distance(transform.position, candidate.transform.position);
                if (dist < previousRadius) continue;
                alreadyHealed.Add(candidate);
                candidate.health.current += healthAmount;
                candidate.mana.current += manaAmount;
                Debug.Log($"[WaveHeal] Healed {candidate.name}");
            }
            if (timer >= expandDuration)
                Destroy(gameObject);
        }
    }
}