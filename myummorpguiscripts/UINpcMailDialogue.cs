using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using GameZero;
using UnityEngine.EventSystems;

namespace uMMORPG
{
    public class UINpcMailDialogue : MonoBehaviour
    {
        public GameObject panelHome;
        public GameObject panelSend;
        public GameObject panelReceive;

        public InputField subjectInput;
        public Transform mailListParent;
        public GameObject mailListEntryPrefab;

        public InputField recipientInput;
        public InputField goldInput;
        public InputField sendMessageBodyInput;

        public Text receiveMessageText;
        public Text subjectText;
        public Text senderText;
        public Text receiveGoldText;

        public Button sendButton;
        public Button saveDraftButton;
        public Button deleteDraftButton;
        public Button composeButton;
        public Button deleteMailButton;
        public Button claimItemsButton;

        public Transform sendSlotParent;
        public Transform receiveSlotParent;

        public UIPlayerTradingSlot[] sendItemSlots;    // for composing mail
        public UIPlayerTradingSlot[] receiveItemSlots; // for reading mail

        private ItemSlot[] mailSendItems;
        public MailMessage selectedMessage;

        public static UINpcMailDialogue singleton;
        public KeyCode hotKey = KeyCode.U; // 'E' is already used for rotating
        

        [Header("Durability Colors")]
        public Color brokenDurabilityColor = Color.red;
        public Color lowDurabilityColor = Color.magenta;
        [Range(0.01f, 0.99f)] public float lowDurabilityThreshold = 0.1f;
        public static UIEquipment Instance;

     
        
    
    void Awake()
        {
            singleton = this;

            sendItemSlots = sendSlotParent.GetComponentsInChildren<UIPlayerTradingSlot>();
            receiveItemSlots = receiveSlotParent.GetComponentsInChildren<UIPlayerTradingSlot>();

            mailSendItems = new ItemSlot[sendItemSlots.Length];
            for (int i = 0; i < mailSendItems.Length; i++)
                mailSendItems[i] = new ItemSlot();

            if (sendItemSlots == null || sendItemSlots.Length == 0)
                Debug.LogError("sendItemSlots not properly initialized. Make sure sendSlotParent has children with UIInventorySlot.");
            for (int i = 0; i < sendItemSlots.Length; i++)
                if (sendItemSlots[i] == null)
                    Debug.LogError($"sendItemSlots[{i}] is null");

            composeButton.onClick.AddListener(OnComposeClicked);
            sendButton.onClick.AddListener(OnSendClicked);
            saveDraftButton.onClick.AddListener(OnSaveDraftClicked);
            deleteDraftButton.onClick.AddListener(OnDeleteDraftClicked);
            deleteMailButton.onClick.AddListener(OnDeleteMail);
            claimItemsButton.onClick.AddListener(OnClaimItems);

            ClearSendForm();
        }
       

        bool HasItems()
        {
            foreach (var slot in mailSendItems)
                if (slot.amount > 0)
                    return true;
            return false;
        }

        bool HasGold()
        {
            return !string.IsNullOrWhiteSpace(goldInput.text) && int.TryParse(goldInput.text, out int value) && value > 0;
        }
        public void Show()
        {
            panelHome.SetActive(true);
            panelSend.SetActive(false);
            panelReceive.SetActive(false);
            RefreshInbox();
        }

        public void ShowSend()
        {
            panelHome.SetActive(false);
            panelSend.SetActive(true);
            panelReceive.SetActive(false);
            ClearSendForm();
        }

        public void ShowReceive(MailMessage message)
        {
            selectedMessage = message;
            panelHome.SetActive(false);
            panelSend.SetActive(false);
            panelReceive.SetActive(true);
            PopulateReceiveView(message);
        }

        public void RefreshInbox()
        {
            foreach (Transform child in mailListParent)
                Destroy(child.gameObject);

            List<MailMessage> messages = Database.LoadMailForPlayer(Player.localPlayer.name);
            foreach (var mail in messages.Where(m => !m.isDraft))
            {
                GameObject go = Instantiate(mailListEntryPrefab, mailListParent);
                go.GetComponent<MailEntryUI>().Setup(mail, () => ShowReceive(mail));
            }
        }

        void ClearSendForm()
        {
            recipientInput.text = "";
            goldInput.text = "0";
            sendMessageBodyInput.text = "";
            subjectInput.text = "";

            for (int i = 0; i < sendItemSlots.Length; i++)
            {
                mailSendItems[i] = new ItemSlot();
                UpdateSlotVisual(sendItemSlots[i], mailSendItems[i]);
            }
        }

        public void PopulateReceiveView(MailMessage mail)
        {
            receiveMessageText.text = mail.message;
            senderText.text = "From: " + mail.sender;
            subjectText.text = mail.subject;

            for (int i = 0; i < receiveItemSlots.Length; i++)
            {
                if (i < mail.items.Length && mail.items[i].amount > 0 && !mail.items[i].item.Equals(default(Item)))
                    UpdateSlotVisual(receiveItemSlots[i], mail.items[i]);
                else
                    ClearSlot(receiveItemSlots[i]);  // explicitly clear slot if empty
            }

            receiveGoldText.text = $"Gold: {mail.gold}";
            claimItemsButton.interactable = !mail.isRead;
        }



        public void OnSendClicked()
        {
            long g = long.TryParse(goldInput.text, out long parsedGold) ? parsedGold : 0;

            // Ensure a deep copy so nothing gets overwritten mid-network-serialization
            ItemSlot[] safeCopy = mailSendItems.Select(slot => new ItemSlot(slot.item, slot.amount)).ToArray();

            Player.localPlayer.CmdSendMail(
                recipientInput.text,
                g,
                safeCopy,
                sendMessageBodyInput.text,
                subjectInput.text
            );

            ClearSendForm(); // <-- add this
            //Show();
        }

        public void OnSaveDraftClicked()
        {
            var mail = new MailMessage(
                Player.localPlayer.name,
                recipientInput.text,
                long.TryParse(goldInput.text, out long g) ? g : 0,
                mailSendItems,
                true,
                sendMessageBodyInput.text,
                subjectInput.text
            );
            Database.SaveMailMessage(mail);
            Debug.Log("Draft saved successfully.");
        }

        public void OnDeleteDraftClicked()
        {
            if (selectedMessage != null && selectedMessage.isDraft)
            {
                Database.DeleteMail(selectedMessage);
                Show();
            }
        }

        public void OnClaimItems()
        {
            Player player = Player.localPlayer;
            if (selectedMessage == null || selectedMessage.isRead)
            {
                Debug.Log("No message selected or message already claimed.");
                return;
            }

            Debug.Log("Claiming items from mail sent at: " + selectedMessage.sentAt);

            player.CmdClaimMailItems(selectedMessage.sentAt);
        }

        public void OnDeleteMail()
        {
            if (selectedMessage != null)
            {
                Database.DeleteMail(selectedMessage);
                Show();
            }
        }

        public static void SendAuctionWinnerMail(string winnerName, ItemSlot wonItem, long goldSpent)
        {
            var mail = new MailMessage(
                "Auction House",
                winnerName,
                0,
                new ItemSlot[] { wonItem },
                false,
                $"You have won the auction for {wonItem.item.name}.\nAmount Paid: {goldSpent}",
                $"Auction Result: {wonItem.item.name}"
            );
            Database.SaveMailMessage(mail);
        }

        // Called by drag and drop messages from Player.localPlayer
        

        // Slot visual helpers:
        void ClearSlot(UIPlayerTradingSlot slotUI)
        {
            UpdateSlotVisual(slotUI, new ItemSlot()); // pass an empty/default struct instead of null
        }
        void OnComposeClicked()
        {
            ShowSend();
        }

        void UpdateSlotVisual(UIPlayerTradingSlot slotUI, ItemSlot slot)
        {
            if (slot.amount > 0 && !slot.item.Equals(default(Item)))  // or a better check for your Item type
            {
                slotUI.image.enabled = true;
                slotUI.image.sprite = slot.item.image;
                slotUI.amountOverlay.SetActive(slot.amount > 1);
                slotUI.amountText.text = slot.amount > 1 ? slot.amount.ToString() : "";
                
            }
            else
            {
                
                slotUI.image.sprite = null;
                slotUI.amountOverlay.SetActive(false);
                slotUI.amountText.text = "";
                
            }
        }

        public void HandleDragAndDrop_InventorySlot_MailSlot(int[] fromTo)
        {
            int fromIndex = fromTo[0];
            Player player = Player.localPlayer;

            if (fromIndex >= 0 && fromIndex < player.inventory.slots.Count)
            {
                var invSlot = player.inventory.slots[fromIndex];
                if (invSlot.amount > 0)
                {
                    // Find first empty slot in mailSendItems
                    int emptyIndex = -1;
                    for (int i = 0; i < mailSendItems.Length; i++)
                    {
                        if (mailSendItems[i].amount == 0)
                        {
                            emptyIndex = i;
                            break;
                        }
                    }

                    if (emptyIndex != -1)
                    {
                        mailSendItems[emptyIndex] = invSlot;
                        player.inventory.slots[fromIndex] = new ItemSlot();

                        UpdateSlotVisual(sendItemSlots[emptyIndex], mailSendItems[emptyIndex]);
                        UIInventory.singleton.RefreshInventory();

                        // Save inventory change
                        Database.singleton.SaveInventory(player.inventory);
                        Database.singleton.SaveCostumeInventory(player.inventory);
                    }
                    else
                    {
                        Debug.LogWarning("No empty mail send slot available!");
                    }
                }
            }
        }

        public void HandleDragAndDrop_MailSlot_InventorySlot(int[] fromTo)
        {
            int fromIndex = fromTo[0];
            int toIndex = fromTo[1];

            Player player = Player.localPlayer;

            if (selectedMessage != null)
            {
                player.CmdMoveMailItemToInventory(selectedMessage.id, fromIndex, toIndex);
            }
            else
            {
                Debug.LogWarning("No mail selected for moving item.");
            }
        }
    }
}
