using UnityEngine;
using uMMORPG;
namespace GameZero
{
    [CreateAssetMenu(menuName = "uMMORPG Skill/Wave AOE Damage", order = 999)]
    public class WaveAOEDamageSkill : aoedamageskillend
    {
        [Header("Wave Damage")]
        public GameObject waveDamagePrefab; // empty prefab with WaveDamageEffect only
        public LinearInt damage;
        public float expandDuration = 1.5f; // match ExpandingFireRingGroup

        public override void Apply(Entity caster, int skillLevel)
        {
            // spawn visual exactly as before
            Vector3 spawnPos = caster.collider.bounds.center + new Vector3(0, 1, 0);
            GameObject go = Instantiate(aoe.gameObject, spawnPos, Quaternion.identity, caster.transform);
            Destroy(go, expandDuration + 0.5f);

            // spawn invisible wave damage logic
            if (waveDamagePrefab != null)
            {
                GameObject logic = Instantiate(waveDamagePrefab,
                                               caster.transform.position,
                                               Quaternion.identity);
                WaveDamageEffect wave = logic.GetComponent<WaveDamageEffect>();
                if (wave != null)
                {
                    wave.caster = caster;
                    wave.casterType = caster.GetType();
                    wave.damageAmount = damage.Get(skillLevel);
                    wave.expandDuration = expandDuration;
                }
            }
        }
    }
}