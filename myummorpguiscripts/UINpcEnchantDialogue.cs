using UnityEngine;
using UnityEngine.UI;

namespace uMMORPG
{
    // NOTE: must live on always-active UI parent
    public partial class UINpcEnchantDialogue : MonoBehaviour
    {
        public static UINpcEnchantDialogue singleton;
        
        [Header("UI Elements")]
        public GameObject panel;
        public UINpcEnchantSlot slotPrefab;
        public Transform content;
        public UIDragAndDropable buySlot;
        public Text buyCostsText;
        public Button applyButton;

        [HideInInspector] public int inventoryIndex = -1;
        [HideInInspector] public int selectedEnchantIndex = -1;

        private readonly string[] enchantNames =
        {
            "Fire",
            "Ice",
            "Holy",
            "Poison",
            "Blood"
        };

        private const long enchantCost = 100;

        // Assign your skills in the inspector
        public TargetBuffSkill fireEnchantSkill;
        public TargetBuffSkill iceEnchantSkill;
        public TargetBuffSkill holyEnchantSkill;
        public TargetBuffSkill poisonEnchantSkill;
        public TargetBuffSkill bloodEnchantSkill;

        private void Awake()
        {
            if (singleton == null)
                singleton = this;
        }

        void Update()
        {
            Player player = Player.localPlayer;
            if (!panel.activeSelf)
                return;
            if (player == null ||
                player.target == null ||
                !(player.target is Npc) ||
                Utils.ClosestDistance(player, player.target) > player.interactionRange)
            {
                panel.SetActive(false);
                return;
            }

            panel.SetActive(true);

            DrawEnchantList();
            DrawBuyPanel(player);
        }

        void DrawEnchantList()
        {
            UIUtils.BalancePrefabs(slotPrefab.gameObject, enchantNames.Length, content);

            for (int i = 0; i < enchantNames.Length; i++)
            {
                UINpcEnchantSlot slot = content.GetChild(i).GetComponent<UINpcEnchantSlot>();
                int index = i;

                slot.gameObject.SetActive(true);
                slot.button.interactable = inventoryIndex != -1;
                slot.button.onClick.SetListener(() =>
                {
                    selectedEnchantIndex = index;
                });

                slot.background.color =
                    selectedEnchantIndex == i ? Color.yellow : Color.white;

                slot.image.sprite = GetEnchantIcon(i);

                slot.tooltip.enabled = true;
                if (slot.tooltip.IsVisible())
                    slot.tooltip.text = enchantNames[i] + " Enchant";
            }
        }

        void DrawBuyPanel(Player player)
        {
            if (inventoryIndex < 0 || inventoryIndex >= player.inventory.slots.Count)
            {
                ClearBuyPanel();
                return;
            }

            Item item = player.inventory.slots[inventoryIndex].item;

            // Enchants only apply to weapons
            if (!(item.data is WeaponItem))
            {
                inventoryIndex = -1;
                ClearBuyPanel();
                return;
            }

            // Show item in buy slot
            Image img = buySlot.GetComponent<Image>();
            img.color = Color.white;
            img.sprite = item.data.image;

            UIShowToolTip tooltip = buySlot.GetComponent<UIShowToolTip>();
            tooltip.enabled = true;
            if (tooltip.IsVisible())
                tooltip.text = new ItemSlot(item).ToolTip();

            buySlot.dragable = true;

            buyCostsText.text = enchantCost.ToString();

            applyButton.interactable = selectedEnchantIndex != -1 && enchantCost <= player.gold;

            applyButton.onClick.SetListener(() =>
            {
                if (inventoryIndex == -1 || selectedEnchantIndex == -1)
                    return;

                Player player = Player.localPlayer;
                if (player == null)
                    return;

                WeaponEnchantEffect.EnchantType newEnchant =
                    (WeaponEnchantEffect.EnchantType)(selectedEnchantIndex + 1);

                if (player.gold < enchantCost)
                    return;

                // SERVER AUTHORITY
                player.bs.CmdApplyEnchant(inventoryIndex, newEnchant);

                // Reset UI
                inventoryIndex = -1;
                selectedEnchantIndex = -1;
            });


        }

        void ClearBuyPanel()
        {
            Image img = buySlot.GetComponent<Image>();
            img.color = Color.clear;
            img.sprite = null;

            buySlot.dragable = false;
            buySlot.GetComponent<UIShowToolTip>().enabled = false;

            buyCostsText.text = "0";
            applyButton.interactable = false;
        }



        Sprite GetEnchantIcon(int index)
        {
            TargetBuffSkill skill = null;
            switch (index)
            {
                case 0: skill = fireEnchantSkill; break;
                case 1: skill = iceEnchantSkill; break;
                case 2: skill = holyEnchantSkill; break;
                case 3: skill = poisonEnchantSkill; break;
                case 4: skill = bloodEnchantSkill; break;
            }
            return skill?.image; // directly use the ScriptableSkill's sprite
        }

        TargetBuffSkill GetSelectedSkill()
        {
            switch (selectedEnchantIndex)
            {
                case 0: return fireEnchantSkill;
                case 1: return iceEnchantSkill;
                case 2: return holyEnchantSkill;
                case 3: return poisonEnchantSkill;
                case 4: return bloodEnchantSkill;
                default: return null;
            }
        }

        public void Show() => panel.SetActive(true);
    }
}
