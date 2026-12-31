using Mirror;
using System;
using System.Collections.Generic;
using System.Linq;
using uMMORPG;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace uMMORPG
{
    public partial class UINpcAuctionDialogue : MonoBehaviour
    {
        public static UINpcAuctionDialogue singleton;

        [Header("Main UI")]
        public GameObject panel;
        public InputField inputPrice;
        [Header("Search")]
        public InputField searchInputField;
        public Button searchButton;
        [Header("Auction List")]
        public Transform auctionsContent;
        public GameObject auctionEntryPrefab;

        [Header("Sell UI")]
        public UIDragAndDropable sellSlot;

        [HideInInspector] public int inventoryIndex = -1;

        public Button buttonRefresh;
        public Button buttonBuy;
        public Button buttonSell;

        // Track which auction is selected
        int selectedAuctionIndex = -1;

        void Awake()
        {
            if (singleton == null) singleton = this;
            searchButton.onClick.AddListener(OnClickSearch);
            buttonBuy.onClick.AddListener(OnClickBuy);
            buttonSell.onClick.AddListener(OnClickSell);
            buttonRefresh.onClick.AddListener(OnClickRefresh);

            buttonBuy.interactable = false;
        }
        void OnClickSearch()
        {
            Show(); // This will internally call LoadAuctionsFromDB and filter
        }
        public void OnClickRefresh()
        {
            MyDatabases.singleton.LoadAuctionsFromDB();
            Show();
        }

        public void OnClickBuy()
        {
            Player player = Player.localPlayer;
            if (player == null)
            {
                Debug.LogError("Player.localPlayer is null.");
                return;
            }

            if (selectedAuctionIndex < 0 || selectedAuctionIndex >= MyDatabases.singleton.auctions.Count)
            {
                Debug.LogWarning("No auction selected to buy.");
                return;
            }

            player.bs.Cmd_AuctionBuyItem(selectedAuctionIndex);

            // Reset selection & disable buy button after purchase
            selectedAuctionIndex = -1;
            buttonBuy.interactable = false;
        }

        long ParsePriceInput(string input)
        {
            if (long.TryParse(input, out long price))
                return price;
            return 0;
        }

        public void OnClickSell()
        {
            if (inventoryIndex < 0)
            {
                Debug.LogWarning("No inventory item selected to sell.");
                return;
            }

            long price = ParsePriceInput(inputPrice.text);

            if (price <= 0)
            {
                Debug.LogWarning("Invalid price entered.");
                return;
            }

            Player player = Player.localPlayer;
            if (player == null)
            {
                Debug.LogError("Player.localPlayer is null.");
                return;
            }

            player.bs.Cmd_AuctionSellItem(inventoryIndex, price);
        }
        public bool IsAnyInputFieldFocused()
        {
            if (EventSystem.current == null) return false;

            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null) return false;

            // Check for any InputField in selected GameObject or its parents
            return selected.GetComponentInParent<InputField>() != null;
        }
        void Update()
        {
            Player player = Player.localPlayer;

            // Always update the auction UI when open, regardless of input focus
            if (player != null &&
                panel.activeSelf &&
                player.target != null &&
                player.target is Npc npc &&
                Utils.ClosestDistance(player, player.target) <= player.interactionRange)
            {
                // Ensure the auction entry count matches auction list count
                UIUtils.BalancePrefabs(auctionEntryPrefab, MyDatabases.singleton.auctions.Count, auctionsContent);

                string query = searchInputField != null ? searchInputField.text.ToLower() : "";
                List<CharacterAuction> filteredAuctions = MyDatabases.singleton.auctions.ToList();

                if (!string.IsNullOrWhiteSpace(query))
                {
                    filteredAuctions = MyDatabases.singleton.auctions.FindAll(
                        a => a.itemName.ToLower().Contains(query)
                    );
                }

                UIUtils.BalancePrefabs(auctionEntryPrefab, filteredAuctions.Count, auctionsContent);

                for (int i = 0; i < filteredAuctions.Count; ++i)
                {

                    CharacterAuction auction = filteredAuctions[i];
                    GameObject go = auctionsContent.GetChild(i).gameObject;
                    UINpcAuctionSlot slot = go.GetComponent<UINpcAuctionSlot>();

                    if (slot == null)
                        continue;

                    // Update slot texts
                    slot.textItemName.text = auction.itemName + (auction.amount > 1 ? $" x{auction.amount}" : "");
                    slot.textPrice.text = auction.gold.ToString("N0");
                    slot.textOwner.text = auction.seller;

                    // Safely set icon sprite only if valid
                    if (auction.slot.item.image != null)
                    {
                        slot.imageIcon.sprite = auction.slot.item.image;
                        slot.imageIcon.enabled = true;
                    }
                    else
                    {
                        slot.imageIcon.sprite = null;
                        slot.imageIcon.enabled = false;
                    }

                    bool isSeller = auction.seller == player.name;

                    // We hide per-slot buy buttons because using main buy button
                    slot.buttonBuy.gameObject.SetActive(false);
                    slot.buttonUnregister.gameObject.SetActive(isSeller);

                    slot.buttonBuy.onClick.RemoveAllListeners();
                    slot.buttonUnregister.onClick.RemoveAllListeners();

                    if (isSeller)
                    {
                        int idx = i;
                        slot.buttonUnregister.onClick.AddListener(() =>
                        {
                            player.bs.Cmd_AuctionUnregister(idx);
                        });
                    }

                    // Selection handling - requires Button component on root slot GameObject
                    Button slotButton = slot.GetComponent<Button>();
                    if (slotButton != null)
                    {
                        slotButton.onClick.RemoveAllListeners();
                        int idx = i;
                        slotButton.onClick.AddListener(() =>
                        {
                            SelectAuction(idx);
                        });
                    }
                    else
                    {
                        Debug.LogWarning("Auction slot missing Button component on root GameObject");
                    }

                    // Highlight selected slot background if background exists
                    if (slot.background != null)
                    {
                        slot.background.color = (selectedAuctionIndex == i) ? Color.yellow : Color.white;
                    }
                }

                UpdateSellSlotUI(player);
            }
            else
            {
                panel.SetActive(false);
            }
        }

        void SelectAuction(int index)
        {
            selectedAuctionIndex = index;

            CharacterAuction auction = MyDatabases.singleton.auctions[selectedAuctionIndex];
            Player player = Player.localPlayer;

            bool isSeller = auction.seller == player.name;
            bool canBuy = !isSeller && player.gold >= auction.gold;

            Debug.Log($"SelectAuction called with index {index}, seller: {auction.seller}, player: {player.name}, player.gold: {player.gold}, auction.gold: {auction.gold}, canBuy: {canBuy}");

            buttonBuy.interactable = canBuy;
        }

        public void UpdateSellSlotUI(Player player)
        {
            if (inventoryIndex < 0 || inventoryIndex >= player.inventory.slots.Count)
            {
                sellSlot.GetComponent<Image>().sprite = null;
                sellSlot.GetComponent<Image>().color = Color.clear;
                var tooltip = sellSlot.GetComponent<UIShowToolTip>();
                if (tooltip != null)
                {
                    tooltip.enabled = false;
                    tooltip.text = "";
                }
                sellSlot.dragable = false;
                return;
            }

            ItemSlot slot = player.inventory.slots[inventoryIndex];

            if (slot.amount > 0)
            {
                var img = sellSlot.GetComponent<Image>();
                img.sprite = slot.item.image;
                img.color = Color.white;

                var tooltip = sellSlot.GetComponent<UIShowToolTip>();
                if (tooltip != null)
                {
                    tooltip.enabled = true;
                    if (tooltip.IsVisible())
                        tooltip.text = slot.item.ToolTip();
                }

                sellSlot.dragable = true;
            }
            else
            {
                sellSlot.GetComponent<Image>().sprite = null;
                sellSlot.GetComponent<Image>().color = Color.clear;

                var tooltip = sellSlot.GetComponent<UIShowToolTip>();
                if (tooltip != null)
                {
                    tooltip.enabled = false;
                    tooltip.text = "";
                }

                sellSlot.dragable = false;
            }
        }

        public void Show()
        {
            MyDatabases.singleton.LoadAuctionsFromDB();
            panel.SetActive(true);

            selectedAuctionIndex = -1;
            buttonBuy.interactable = false;
        }
    }
}
