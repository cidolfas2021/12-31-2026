using UnityEngine;
namespace uMMORPG
{
    [CreateAssetMenu(menuName = "uMMORPG Skill/Wave Heal", order = 999)]
    public class WaveHealSkill : HealSkill
    {
        [Header("Wave")]
        public GameObject waveEffectPrefab;

        public override bool CheckTarget(Entity caster)
        {
            caster.target = caster;
            return true;
        }

        public override bool CheckDistance(Entity caster, int skillLevel, out Vector3 destination)
        {
            destination = caster.transform.position;
            return true;
        }

        // called at START of cast - spawn wave immediately
        public override void OnCastStarted(Entity caster)
        {
            if (waveEffectPrefab == null) return;

            int skillLevel = 1;
            // find the actual skill level
            int index = caster.skills.GetSkillIndexByName(name);
            if (index != -1) skillLevel = caster.skills.skills[index].level;

            GameObject go = Instantiate(waveEffectPrefab, caster.transform.position, Quaternion.identity);
            WaveHealEffect wave = go.GetComponent<WaveHealEffect>();
            wave.caster = caster;
            wave.casterType = caster.GetType();
            wave.maxRadius = castRange.Get(skillLevel);
            wave.healthAmount = healsHealth.Get(skillLevel);
            wave.manaAmount = healsMana.Get(skillLevel);
        }

        // called at END of cast - nothing needed, wave already handled it
        public override void Apply(Entity caster, int skillLevel) { }
    }
}