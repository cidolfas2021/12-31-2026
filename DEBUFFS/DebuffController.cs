using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace uMMORPG
{
    public class DebuffController : NetworkBehaviour
    {


        Entity entity;
        public readonly SyncList<DebuffSlot> debuffs = new SyncList<DebuffSlot>();

        void Awake()
        {
            entity = GetComponent<Entity>();
        }

        void Update()
        {
            if (!isServer) return;
            CleanupExpired();
        }

        [Server]
        public void Apply(ScriptableDebuff debuff, int level, float magnitude)
        {
            Debug.Log($"DebuffController.Apply called for {debuff.name}, isServer: {isServer}");
            int index = GetIndex(debuff.name);
            if (index != -1)
            {
                // refresh duration, increment stacks
                DebuffSlot existing = debuffs[index];
                existing.timeEnd = NetworkTime.time + debuff.duration.Get(level);
                existing.stacks++;
                debuffs[index] = existing;
            }
            else
            {
                DebuffSlot slot = new DebuffSlot(debuff, level, magnitude);
                debuffs.Add(slot);
                debuff.OnApply(entity, level, magnitude);
            }
        }

        [Server]
        public void Remove(string debuffName)
        {
            int index = GetIndex(debuffName);
            if (index != -1)
            {
                debuffs[index].data?.OnRemove(entity, debuffs[index].level, debuffs[index].magnitude);
                debuffs.RemoveAt(index);
            }
        }

        [Server]
        void CleanupExpired()
        {
            for (int i = 0; i < debuffs.Count; ++i)
            {
                if (!debuffs[i].IsActive())
                {
                    debuffs[i].data?.OnRemove(entity, debuffs[i].level, debuffs[i].magnitude);
                    debuffs.RemoveAt(i);
                    --i;
                }
            }
        }

        public bool Has(string debuffName) => GetIndex(debuffName) != -1;

        public int GetIndex(string debuffName)
        {
            for (int i = 0; i < debuffs.Count; ++i)
                if (debuffs[i].name == debuffName)
                    return i;
            return -1;
        }
    }
}