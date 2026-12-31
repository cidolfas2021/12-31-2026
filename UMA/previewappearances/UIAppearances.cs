using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using uMMORPG;
namespace uMMORPG
{
    public enum AppearanceTab
    {
        Helmets,
        Masks,
        Shoulders,
        Chests,
        Capes,
        Legs,
        Boots,
        Gloves,
        Belts,
        Mainhand,
        Offhand
    }

    public partial class UIAppearances : MonoBehaviour
    {
        [Header("Tab System")]
        public AppearanceTab currentTab = AppearanceTab.Helmets;
        public static string LastClickedItemName = string.Empty;
        public static UIAppearances singleton;
        [Header("Appearance Library")]
        public AppearanceLibrary library;

        public Button helmetTabButton;
        public Button maskTabButton;
        public Button shoulderTabButton;
        public Button chestTabButton;
        public Button capeTabButton;
        public Button legTabButton;
        public Button bootTabButton;
        public Button gloveTabButton;
        public Button beltTabButton;
        public Dropdown mainhandDropdown;
        public Dropdown offhandDropdown;

        private string selectedMainhandType = "All";
        private string selectedOffhandType = "All";

        public KeyCode hotKey = KeyCode.I;
        public GameObject panel;


        public UIInventorySlot slotPrefab;


        public Transform content;
        public Text goldText;
        public UIDragAndDropable trash;
        public Image trashImage;
        public GameObject trashOverlay;
        public Text trashAmountText;

        [Header("Durability Colors")]
        public Color brokenDurabilityColor = Color.red;
        public Color lowDurabilityColor = Color.magenta;
        [Range(0.01f, 0.99f)] public float lowDurabilityThreshold = 0.1f;

        void Awake()
        {
            if (singleton == null) singleton = this;
            else Destroy(gameObject);
        }




        void Start()
        {
            helmetTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Helmets));
            maskTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Masks));
            shoulderTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Shoulders));
            chestTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Chests));
            capeTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Capes));
            legTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Legs));
            bootTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Boots));
            gloveTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Gloves));
            beltTabButton.onClick.AddListener(() => SwitchTab(AppearanceTab.Belts));

            if (mainhandDropdown != null)
            {
                mainhandDropdown.ClearOptions();
                var mainhandOptions = new List<Dropdown.OptionData>
            {
                new Dropdown.OptionData("All"),
                new Dropdown.OptionData("1hSword"),
                new Dropdown.OptionData("1hAxe"),
                new Dropdown.OptionData("1hMace"),
                new Dropdown.OptionData("2hSword"),
                new Dropdown.OptionData("2hAxe"),
                new Dropdown.OptionData("2hMace"),
                new Dropdown.OptionData("Staff"),
                new Dropdown.OptionData("Polearm"),
                new Dropdown.OptionData("Scythe"),
                new Dropdown.OptionData("Wand"),
                new Dropdown.OptionData("Ranged"),
                new Dropdown.OptionData("Dagger"),
                new Dropdown.OptionData("Fist")

            };
                mainhandDropdown.AddOptions(mainhandOptions);
                mainhandDropdown.onValueChanged.AddListener(index =>
                {
                    selectedMainhandType = mainhandDropdown.options[index].text;
                    currentTab = AppearanceTab.Mainhand;
                    RefreshCurrentTab();
                });
                mainhandDropdown.value = 0;
                selectedMainhandType = "All";
            }

            if (offhandDropdown != null)
            {
                offhandDropdown.ClearOptions();
                var offhandOptions = new List<Dropdown.OptionData>
            {
                new Dropdown.OptionData("All"),
                new Dropdown.OptionData("1hSword"),
                new Dropdown.OptionData("1hAxe"),
                new Dropdown.OptionData("1hMace"),
                new Dropdown.OptionData("2hSword"),
                new Dropdown.OptionData("2hAxe"),
                new Dropdown.OptionData("2hMace"),
                new Dropdown.OptionData("Polearm"),
                new Dropdown.OptionData("Scythe"),
                new Dropdown.OptionData("Wand"),
                new Dropdown.OptionData("Ranged"),
                new Dropdown.OptionData("Dagger"),
                new Dropdown.OptionData("Fist"),
                new Dropdown.OptionData("Shield"),
                 new Dropdown.OptionData("Tome")

            };
                offhandDropdown.AddOptions(offhandOptions);
                offhandDropdown.onValueChanged.AddListener(index =>
                {
                    selectedOffhandType = offhandDropdown.options[index].text;
                    currentTab = AppearanceTab.Offhand;
                    RefreshCurrentTab();
                });
                offhandDropdown.value = 0;
                selectedOffhandType = "All";
            }

            // Always keep both dropdowns visible
            if (mainhandDropdown != null) mainhandDropdown.gameObject.SetActive(true);
            if (offhandDropdown != null) offhandDropdown.gameObject.SetActive(true);
        }

        void SwitchTab(AppearanceTab tab)
        {
            currentTab = tab;
            RefreshCurrentTab();
        }

        // Returns slots from source where the slot's item data matches any item in arr
        List<(ItemSlot slot, int realIndex)> GetSlotsFrom(ScriptableItemAndAmount[] arr, List<ItemSlot> source)
        {
            List<(ItemSlot, int)> result = new();
            if (arr == null) return result;

            // Create a HashSet of ScriptableItems for fast lookup
            HashSet<ScriptableItem> allowedItems = new(arr.Select(x => x.item));

            for (int i = 0; i < source.Count; ++i)
            {
                ItemSlot s = source[i];
                if (s.amount > 0 && s.item.data != null && allowedItems.Contains(s.item.data))
                {
                    result.Add((s, i));
                }
            }
            return result;
        }

        List<(ItemSlot slot, int realIndex, ScriptableItem scriptable)> GetSlotsForCurrentTab(Player player)
        {
            var result = new List<(ItemSlot slot, int realIndex, ScriptableItem scriptable)>();
            if (library == null) return result;

            void AddAppearances(ScriptableItemAndAmount[] arr)
            {
                if (arr == null) return;
                foreach (var a in arr)
                {
                    if (a.item != null)
                    {
                        // Wrap into Item
                        ItemSlot slot = new ItemSlot { item = new Item(a.item), amount = a.amount };

                        // Make sure the scriptable reference is correct (EquipmentItem or WeaponItem)
                        ScriptableItem scriptable = a.item;

                        result.Add((slot, -1, scriptable));
                    }
                }
            }

            switch (currentTab)
            {
                case AppearanceTab.Helmets: AddAppearances(library.helmetAppearances); break;
                case AppearanceTab.Masks: AddAppearances(library.maskAppearances); break;
                case AppearanceTab.Shoulders: AddAppearances(library.shoulderAppearances); break;
                case AppearanceTab.Chests: AddAppearances(library.chestAppearances); break;
                case AppearanceTab.Capes: AddAppearances(library.capesAppearances); break;
                case AppearanceTab.Legs: AddAppearances(library.legsAppearances); break;
                case AppearanceTab.Boots: AddAppearances(library.bootsAppearances); break;
                case AppearanceTab.Gloves: AddAppearances(library.glovesAppearances); break;
                case AppearanceTab.Belts: AddAppearances(library.beltsAppearances); break;
                case AppearanceTab.Mainhand:
                    foreach (var group in library.mainhandGroups ?? Array.Empty<WeaponAppearanceGroup>())
                        if (selectedMainhandType == "All" || group.type.Equals(selectedMainhandType, StringComparison.OrdinalIgnoreCase))
                            AddAppearances(group.appearances);
                    break;
                case AppearanceTab.Offhand:
                    foreach (var group in library.offhandGroups ?? Array.Empty<WeaponAppearanceGroup>())
                        if (selectedOffhandType == "All" || group.type.Equals(selectedOffhandType, StringComparison.OrdinalIgnoreCase))
                            AddAppearances(group.appearances);
                    break;
            }

            return result;
        }
        void AddAppearances(List<(ItemSlot slot, int realIndex)> result, ScriptableItemAndAmount[] arr)
        {
            if (arr == null) return;
            foreach (var a in arr)
                if (a.item != null)
                    result.Add((new ItemSlot { item = new Item(a.item), amount = a.amount }, -1));
        }

        void Update()
        {
            Player player = Player.localPlayer;
            if (player != null)
            {
                if (Input.GetKeyDown(hotKey) && !UIUtils.AnyInputActive())
                {
                    panel.SetActive(!panel.activeSelf);
                    if (panel.activeSelf) RefreshCurrentTab();
                }
            }
            else panel.SetActive(false);
        }

        public void RefreshCurrentTab()
        {
            Player player = Player.localPlayer;
            battlescripts bs = player.GetComponent<battlescripts>();
            if (!panel.activeSelf || player == null) return;

            // Get current slots with the new tuple structure
            List<(ItemSlot slot, int realIndex, ScriptableItem scriptable)> currentSlots = GetSlotsForCurrentTab(player);

            // Make sure the prefab count matches
            UIUtils.BalancePrefabs(slotPrefab.gameObject, currentSlots.Count, content);

            for (int i = 0; i < currentSlots.Count; ++i)
            {
                UIInventorySlot slotUI = content.GetChild(i).GetComponent<UIInventorySlot>();
                var (itemSlot, realIndex, scriptable) = currentSlots[i];

                slotUI.dragAndDropable.name = i.ToString();
                ItemSlot capturedSlot = itemSlot;
                int capturedIndex = realIndex; // needed for Ctrl+Click logic

                if (capturedSlot.amount > 0)
                {
                    slotUI.button.onClick.RemoveAllListeners();
                    slotUI.button.onClick.AddListener(() =>
                    {
                        LastClickedItemName = capturedSlot.item.name;

                        if (Input.GetKey(KeyCode.LeftControl))
                        {
                            if (capturedIndex >= 0 && capturedIndex < MyDatabases.singleton.slots.Count)
                            {
                                ItemSlot slotInner = MyDatabases.singleton.slots[capturedIndex];
                                if (slotInner.amount > 0 && slotInner.item.data is EquipmentItem equipmentItem)
                                    bs.CtrlClickPreview(equipmentItem);
                            }
                            else if (capturedSlot.item.data is EquipmentItem equipmentItem)
                            {
                                bs.CtrlClickPreview(equipmentItem);
                            }
                        }
                    });

                    // Tooltip
                    slotUI.tooltip.enabled = true;
                    slotUI.tooltip.GetComponent<UIShowToolTip>().text = capturedSlot.ToolTip();
                    slotUI.dragAndDropable.dragable = true;

                    // Durability color
                    if (capturedSlot.item.maxDurability > 0)
                    {
                        if (capturedSlot.item.durability == 0)
                            slotUI.image.color = brokenDurabilityColor;
                        else if (capturedSlot.item.DurabilityPercent() < lowDurabilityThreshold)
                            slotUI.image.color = lowDurabilityColor;
                        else
                            slotUI.image.color = Color.white;
                    }
                    else
                        slotUI.image.color = Color.white;

                    // ✅ Use sprite from ScriptableItem for all items
                    slotUI.image.sprite = scriptable != null ? scriptable.image : null;

                    // ✅ UPDATE RARITY VISUALS WITH 2X SCALE FOR 64x64 ICONS
                    slotUI.UpdateRarityVisuals(capturedSlot.item.rarity, 2.0f);

                    // Cooldown circle
                    if (capturedSlot.item.data is UsableItem usable)
                    {
                        float cooldown = player.GetItemCooldown(usable.cooldownCategory);
                        slotUI.cooldownCircle.fillAmount = usable.cooldown > 0 ? cooldown / usable.cooldown : 0;
                    }
                    else
                    {
                        slotUI.cooldownCircle.fillAmount = 0;
                    }

                    // Amount overlay
                    slotUI.amountOverlay.SetActive(capturedSlot.amount > 1);
                    slotUI.amountText.text = capturedSlot.amount.ToString();
                }
                else
                {
                    // Empty slot
                    slotUI.button.onClick.RemoveAllListeners();
                    slotUI.tooltip.enabled = false;
                    slotUI.dragAndDropable.dragable = false;
                    slotUI.image.color = Color.clear;
                    slotUI.image.sprite = null;
                    slotUI.cooldownCircle.fillAmount = 0;
                    slotUI.amountOverlay.SetActive(false);

                    // ✅ CLEAR RARITY VISUALS
                    slotUI.ClearRarityVisuals();
                }
            }
        }

    }
}