using UnityEngine;
using UnityEngine.UI;

namespace uMMORPG
{
    // Note: this script must be on an always-active UI parent
    public partial class UINpcCostumeDialogue : MonoBehaviour
    {
        public static UINpcCostumeDialogue singleton;

        [Header("UI Elements")]
        public GameObject panel;
        public UINpcCostumeSlot slotPrefab;
        public Transform content;
        public UIDragAndDropable buySlot;
        public Text buyCostsText;
        public Button repairButton;

        [HideInInspector] public int inventoryIndex = -1;
        [HideInInspector] public int costumeIndex = -1;

        private void Awake()
        {
            if (singleton == null) singleton = this;
        }

        private bool AreCategoriesCompatible(string playerCategory, string playerCategory2, string costumeCategory, string costumeCategory2)
        {
            if (playerCategory == costumeCategory) return true;
            if (!string.IsNullOrEmpty(playerCategory2) && playerCategory2 == costumeCategory) return true;
            if (!string.IsNullOrEmpty(playerCategory) && playerCategory == costumeCategory2) return true;
            if (!string.IsNullOrEmpty(playerCategory2) && !string.IsNullOrEmpty(costumeCategory2) && playerCategory2 == costumeCategory2) return true;

            // main/off hand interchangeable
            if ((playerCategory.ToLower() == "offhand" && costumeCategory.ToLower() == "mainhand") ||
                (playerCategory.ToLower() == "mainhand" && costumeCategory.ToLower() == "offhand"))
                return true;

            return false;
        }

        private void Update()
        {
            Player player = Player.localPlayer;
            if (!panel.activeSelf)
                return;
            if (player == null || player.target == null || !(player.target is Npc) || Utils.ClosestDistance(player, player.target) > player.interactionRange)
            {
                panel.SetActive(false);
                return;
            }

            panel.SetActive(true);

            // build costume list
            UIUtils.BalancePrefabs(slotPrefab.gameObject, player.bs.sortedCostume.Count, content);

            for (int i = 0; i < player.bs.sortedCostume.Count; i++)
            {
                UINpcCostumeSlot slot = content.GetChild(i).GetComponent<UINpcCostumeSlot>();
                int costumeHash = player.bs.sortedCostume[i];
                ScriptableItem itemData = ScriptableItem.All[costumeHash];

                slot.gameObject.SetActive(true);

                // filter by category if an inventory item is selected
                if (inventoryIndex != -1)
                {
                    ItemSlot invSlot = player.inventory.slots[inventoryIndex];
                    if (invSlot.item.data is EquipmentItem eq && itemData is EquipmentItem costumeEq &&
                        !AreCategoriesCompatible(eq.category, eq.category2, costumeEq.category, costumeEq.category2))
                    {
                        slot.gameObject.SetActive(false);
                        continue;
                    }
                }

                int indexCopy = i;
                slot.button.interactable = inventoryIndex != -1;
                slot.button.onClick.SetListener(() => { costumeIndex = indexCopy; });

                // highlight selection
                slot.background.color = Color.white;
                if (inventoryIndex != -1 && player.inventory.slots[inventoryIndex].item.costumeHash == costumeHash)
                {
                    slot.background.color = Color.green;
                    slot.button.interactable = false;
                }
                else if (costumeIndex == i)
                {
                    slot.background.color = Color.yellow;
                }

                slot.image.sprite = itemData.image;

                slot.tooltip.enabled = true;
                if (slot.tooltip.IsVisible())
                    slot.tooltip.text = new ItemSlot(new Item(itemData)).ToolTip();
            }

            // build buy panel
            if (inventoryIndex != -1 && inventoryIndex < player.inventory.slots.Count)
            {
                Item playerItem = player.inventory.slots[inventoryIndex].item;
                ScriptableItem itemData = playerItem.data;

                long price = itemData.buyPrice;

                buySlot.GetComponent<Image>().color = Color.white;
                buySlot.GetComponent<Image>().sprite = itemData.image;
                buySlot.GetComponent<UIShowToolTip>().enabled = true;
                if (buySlot.GetComponent<UIShowToolTip>().IsVisible())
                    buySlot.GetComponent<UIShowToolTip>().text = new ItemSlot(new Item(itemData)).ToolTip();
                buySlot.dragable = true;

                repairButton.interactable = false;
                repairButton.onClick.SetListener(() =>
                {
                    player.bs.CmdCustomizeEquip(inventoryIndex, costumeIndex);
                    costumeIndex = -1;
                });

                if (costumeIndex != -1)
                {
                    int selectedCostumeHash = player.bs.sortedCostume[costumeIndex];
                    price += ScriptableItem.All[selectedCostumeHash].buyPrice;
                    repairButton.interactable = playerItem.costumeHash != selectedCostumeHash && price <= player.gold;
                }

                buyCostsText.text = price.ToString();
            }
            else
            {
                buySlot.GetComponent<Image>().color = Color.clear;
                buySlot.GetComponent<Image>().sprite = null;
                buySlot.GetComponent<UIShowToolTip>().enabled = false;
                buySlot.dragable = false;
                buyCostsText.text = "0";
                repairButton.interactable = false;
            }
        }

        public void Show() => panel.SetActive(true);
    }
}
