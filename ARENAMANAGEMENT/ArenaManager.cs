using UnityEngine;
using UnityEngine.UI;
using Mirror;
using System.Collections.Generic;
using GameZero;

namespace uMMORPG
{
    [DisallowMultipleComponent]
    public class ArenaManager : NetworkBehaviour
    {
        [Header("Instances")]
        [SerializeField] private List<Instance> dungeonInstances = new List<Instance>();
        [SerializeField] private List<Instance> arenaInstances = new List<Instance>();

        [Header("UI")]
        [SerializeField] private Dropdown dungeonDropdown;
        [SerializeField] private Dropdown arenaDropdown;
        [SerializeField] private List<RawImage> dungeonPreviews = new List<RawImage>();
        [SerializeField] private List<RawImage> arenaPreviews = new List<RawImage>();
        public Instance SelectedArena => GetInstanceTemplate(instanceId);
        [SyncVar] public int instanceId = -1;
        [SerializeField] public bool allowSolo;

        public static ArenaManager singleton;

        private void Awake()
        {
            if (singleton == null) singleton = this;
        }

        private void Start()
        {
            HideAllPreviews();
            PopulateDropdowns();
        }

        private void PopulateDropdowns()
        {
            dungeonDropdown.ClearOptions();
            arenaDropdown.ClearOptions();

            List<string> dungeonOptions = dungeonInstances.ConvertAll(i => i.name);
            List<string> arenaOptions = arenaInstances.ConvertAll(i => i.name);

            dungeonDropdown.AddOptions(dungeonOptions);
            arenaDropdown.AddOptions(arenaOptions);

            dungeonDropdown.onValueChanged.AddListener(OnDungeonDropdownChanged);
            arenaDropdown.onValueChanged.AddListener(OnArenaDropdownChanged);
        }

        private void OnDungeonDropdownChanged(int index)
        {
            if (index >= 0 && index < dungeonInstances.Count)
            {
                Instance selected = dungeonInstances[index];
                int id = GetInstanceId(selected);
                instanceId = id;

                if (isClient)
                    CmdSetSelectedArena(instanceId);
            }
        }

        private void OnArenaDropdownChanged(int index)
        {
            if (index >= 0 && index < arenaInstances.Count)
            {
                Instance selected = arenaInstances[index];
                int id = GetInstanceId(selected);
                instanceId = id;

                if (isClient)
                    CmdSetSelectedArena(instanceId);
            }
        }

        private int GetInstanceId(Instance instance)
        {
            InstanceId comp = instance.GetComponent<InstanceId>();
            return comp != null ? comp.instanceId : -1;
        }

        [Command(requiresAuthority = false)]
        public void CmdSetSelectedArena(int instanceId)
        {
            this.instanceId = instanceId;
            RpcUpdatePreviews(instanceId);
        }

        [ClientRpc]
        private void RpcUpdatePreviews(int instanceId)
        {
            HideAllPreviews();

            Instance instance = GetInstanceTemplate(instanceId);
            if (instance != null)
            {
                if (dungeonInstances.Contains(instance))
                {
                    int index = dungeonInstances.IndexOf(instance);
                    if (index >= 0 && index < dungeonPreviews.Count)
                        dungeonPreviews[index].gameObject.SetActive(true);
                }
                else if (arenaInstances.Contains(instance))
                {
                    int index = arenaInstances.IndexOf(instance);
                    if (index >= 0 && index < arenaPreviews.Count)
                        arenaPreviews[index].gameObject.SetActive(true);
                }
            }
        }

        private void HideAllPreviews()
        {
            foreach (var preview in dungeonPreviews)
                preview.gameObject.SetActive(false);

            foreach (var preview in arenaPreviews)
                preview.gameObject.SetActive(false);
        }

        public Instance GetInstanceTemplate(int instanceId)
        {
            Debug.Log($"[GetInstanceTemplate] Looking for instanceId: {instanceId}");

            foreach (var instance in dungeonInstances)
            {
                if (instance == null)
                {
                    Debug.LogWarning("[GetInstanceTemplate] Null dungeonInstance in list!");
                    continue;
                }

                InstanceId comp = instance.GetComponent<InstanceId>();
                if (comp != null)
                {
                    Debug.Log($"[Dungeon] Found instanceId: {comp.instanceId}");
                    if (comp.instanceId == instanceId)
                    {
                        Debug.Log("[Dungeon] Match found, returning instance.");
                        return instance;
                    }
                }
                else
                {
                    Debug.LogWarning("[Dungeon] Instance missing InstanceId component.");
                }
            }

            foreach (var instance in arenaInstances)
            {
                if (instance == null)
                {
                    Debug.LogWarning("[GetInstanceTemplate] Null arenaInstance in list!");
                    continue;
                }

                InstanceId comp = instance.GetComponent<InstanceId>();
                if (comp != null)
                {
                    Debug.Log($"[Arena] Found instanceId: {comp.instanceId}");
                    if (comp.instanceId == instanceId)
                    {
                        Debug.Log("[Arena] Match found, returning instance.");
                        return instance;
                    }
                }
                else
                {
                    Debug.LogWarning("[Arena] Instance missing InstanceId component.");
                }
            }

            Debug.LogError("[GetInstanceTemplate] No matching instance found.");
            return null;
        }

        public void RandomDungeonOnly()
        {
            if (dungeonInstances.Count == 0) return;
            int index = Random.Range(0, dungeonInstances.Count);
            dungeonDropdown.value = index;
            OnDungeonDropdownChanged(index);
        }

        public void RandomArenaOnly()
        {
            if (arenaInstances.Count == 0) return;
            int index = Random.Range(0, arenaInstances.Count);
            arenaDropdown.value = index;
            OnArenaDropdownChanged(index);
        }
    }
}
