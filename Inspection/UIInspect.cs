// Inspect UI - Shows another player's equipment (read-only)
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace uMMORPG
{
    public class UIInspect : MonoBehaviour
    {
        public static UIInspect Instance;

        public GameObject panel;
        public UIEquipmentSlot slotPrefab;
        public Transform content;

        [Header("Player Info Display")]
        public TextMeshProUGUI playerNameText;
        public TextMeshProUGUI classNameText;
        public TextMeshProUGUI levelText;

        [Header("Durability Colors")]
        public Color brokenDurabilityColor = Color.red;
        public Color lowDurabilityColor = Color.magenta;
        [Range(0.01f, 0.99f)] public float lowDurabilityThreshold = 0.1f;

        Player inspectedPlayer;

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            Player localPlayer = Player.localPlayer;
            if (!localPlayer) return;

            // Close if inspected player is gone or too far away
            if (panel.activeSelf)
            {
                if (inspectedPlayer == null ||
                    Vector3.Distance(localPlayer.transform.position, inspectedPlayer.transform.position) > 20f)
                {
                    panel.SetActive(false);
                    return;
                }

                RefreshInspectPanel();
            }
        }

        public void Show(Player target)
        {
            if (target == null) return;

            inspectedPlayer = target;
            panel.SetActive(true);

            // Update player info
            playerNameText.text = target.name;
            levelText.text = $"Level {target.level.current}";

            // Get class name
            var classSystem = target.GetComponent<battlescripts>();
            if (classSystem != null && classSystem.ClassData != null)
            {
                classNameText.text = classSystem.ClassData.className;
                classNameText.color = classSystem.ClassData.classColor;
            }
            else
            {
                classNameText.text = "Adventurer";
                classNameText.color = Color.white;
            }

            RefreshInspectPanel();
        }

        void RefreshInspectPanel()
        {
            if (inspectedPlayer == null) return;

            // Instantiate/destroy enough slots
            UIUtils.BalancePrefabs(slotPrefab.gameObject, inspectedPlayer.equipment.slots.Count, content);

            // Refresh all slots
            for (int i = 0; i < inspectedPlayer.equipment.slots.Count; ++i)
            {
                UIEquipmentSlot slot = content.GetChild(i).GetComponent<UIEquipmentSlot>();
                slot.dragAndDropable.name = i.ToString();
                ItemSlot itemSlot = inspectedPlayer.equipment.slots[i];

                // Set category overlay
                EquipmentInfo slotInfo = ((PlayerEquipment)inspectedPlayer.equipment).slotInfo[i];
                slot.categoryOverlay.SetActive(slotInfo.requiredCategory != "");
                string overlay = Utils.ParseLastNoun(slotInfo.requiredCategory);
                slot.categoryText.text = overlay != "" ? overlay : "?";

                if (itemSlot.amount > 0)
                {
                    // Show item
                    slot.tooltip.enabled = true;
                    if (slot.tooltip.IsVisible())
                    {
                        slot.tooltip.SetItemTooltip(itemSlot.item);
                    }

                    // ⛔ DISABLE DRAGGING - This is inspect only!
                    slot.dragAndDropable.dragable = false;

                    // Durability colors
                    if (itemSlot.item.maxDurability > 0)
                    {
                        if (itemSlot.item.durability == 0)
                            slot.image.color = brokenDurabilityColor;
                        else if (itemSlot.item.DurabilityPercent() < lowDurabilityThreshold)
                            slot.image.color = lowDurabilityColor;
                        else
                            slot.image.color = Color.white;
                    }
                    else slot.image.color = Color.white;

                    slot.image.sprite = itemSlot.item.image;

                    // Update rarity visuals
                    slot.UpdateRarityVisuals(itemSlot.item.rarity);

                    slot.cooldownCircle.fillAmount = 0; // No cooldowns in inspect
                    slot.amountOverlay.SetActive(itemSlot.amount > 1);
                    slot.amountText.text = itemSlot.amount.ToString();
                }
                else
                {
                    // Empty slot
                    slot.tooltip.enabled = false;
                    slot.dragAndDropable.dragable = false;
                    slot.image.color = Color.clear;
                    slot.image.sprite = null;
                    slot.cooldownCircle.fillAmount = 0;
                    slot.amountOverlay.SetActive(false);
                    slot.ClearRarityVisuals();
                }
            }
        }

        public void Close()
        {
            panel.SetActive(false);
            inspectedPlayer = null;
        }
    }
}