using UnityEngine;

namespace uMMORPG
{
    public class WeaponEnchantEffect : MonoBehaviour
    {
        public enum EnchantType { NONE, Fire, Ice, Holy, Poison, Blood }

        [Header("Type & VFX")]
        public EnchantType enchantType = EnchantType.Fire;
        public GameObject effectPrefab;

        private GameObject activeEffect;
        public void ApplyToSlot(ItemSlot slot, Transform weaponMesh)
        {
            if (slot.item.data == null) return;

            // 1️⃣ Update the slot's enchant value
            slot.item.enchant = enchantType;

            // 2️⃣ Apply the visual effect to the weapon
            ApplyEffect(weaponMesh);

            // ⚠️ Optional: log for debugging
            Debug.Log($"Applied {enchantType} enchant to {slot.item.name}");
        }
        public void ApplyEffect(Transform weaponMesh)
        {
            Cleanup();
            if (effectPrefab == null || weaponMesh == null || enchantType == EnchantType.NONE)
                return;

            activeEffect = Instantiate(effectPrefab, weaponMesh, false);
            activeEffect.transform.localPosition = Vector3.zero;
            activeEffect.transform.localRotation = Quaternion.identity;
            activeEffect.name = $"Effect_{enchantType}";

            // Try to get mesh from either MeshFilter or SkinnedMeshRenderer
            Mesh targetMesh = null;

            MeshFilter mf = weaponMesh.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                targetMesh = mf.sharedMesh;
            }
            else
            {
                SkinnedMeshRenderer smr = weaponMesh.GetComponent<SkinnedMeshRenderer>();
                if (smr != null && smr.sharedMesh != null)
                {
                    targetMesh = smr.sharedMesh;
                }
            }

            Debug.Log(targetMesh != null ? $"Using mesh: {targetMesh.name} with {targetMesh.vertexCount} vertices" : "NO MESH FOUND");

            foreach (ParticleSystem ps in activeEffect.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var shape = ps.shape;

                if (targetMesh != null)
                {
                    shape.shapeType = ParticleSystemShapeType.Mesh;
                    shape.mesh = targetMesh;
                }

                ps.Clear(true);
                ps.Play(true);
            }
        }


        public void Cleanup()
        {
            if (activeEffect != null)
            {
                Destroy(activeEffect);
                activeEffect = null;
            }
        }
    }
}
