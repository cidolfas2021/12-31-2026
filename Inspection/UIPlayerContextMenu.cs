// Right-click context menu for player interactions - PERFECT VERSION
// Works with uMMORPG's trade, party, and guild systems
using UnityEngine;
using UnityEngine.UI;

namespace uMMORPG
{
    public class UIPlayerContextMenu : MonoBehaviour
    {
        public static UIPlayerContextMenu Instance;

        public GameObject panel;
        public Button inspectButton;
        public Button tradeButton;
        public Button partyInviteButton;
        public Button guildInviteButton;
        public Button whisperButton;

        Player targetPlayer;

        void Awake()
        {
            Instance = this;

            // Setup button listeners
            if (inspectButton) inspectButton.onClick.AddListener(OnInspectClicked);
            if (tradeButton) tradeButton.onClick.AddListener(OnTradeClicked);
            if (partyInviteButton) partyInviteButton.onClick.AddListener(OnPartyInviteClicked);
            if (guildInviteButton) guildInviteButton.onClick.AddListener(OnGuildInviteClicked);
            if (whisperButton) whisperButton.onClick.AddListener(OnWhisperClicked);
        }

        void Update()
        {
            // Close menu if player clicks elsewhere or target disappears
            if (panel.activeSelf)
            {
                // Close on left click outside menu
                if (Input.GetMouseButtonDown(0) && !RectTransformUtility.RectangleContainsScreenPoint(
                    panel.GetComponent<RectTransform>(), Input.mousePosition))
                {
                    panel.SetActive(false);
                }

                // Close if target is gone or too far
                Player localPlayer = Player.localPlayer;
                if (localPlayer == null || targetPlayer == null ||
                    Vector3.Distance(localPlayer.transform.position, targetPlayer.transform.position) > 20f)
                {
                    panel.SetActive(false);
                }
            }

            // Right-click detection on players
            if (Input.GetMouseButtonDown(1)) // Right mouse button
            {
                Player localPlayer = Player.localPlayer;
                if (!localPlayer) return;

                // Don't open menu while typing in chat
                if (UIUtils.AnyInputActive()) return;

                // Raycast to find what we clicked on
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;

                if (Physics.Raycast(ray, out hit, 100f))
                {
                    Player clickedPlayer = hit.collider.GetComponentInParent<Player>();

                    if (clickedPlayer != null && clickedPlayer != localPlayer)
                    {
                        ShowMenu(clickedPlayer);
                    }
                }
            }
        }

        public void ShowMenu(Player target)
        {
            if (target == null) return;

            targetPlayer = target;
            panel.SetActive(true);

            // Position menu at mouse cursor
            Vector2 mousePos = Input.mousePosition;
            RectTransform rect = panel.GetComponent<RectTransform>();

            // Keep menu on screen
            Vector2 adjustedPos = mousePos;
            if (mousePos.x + rect.rect.width > Screen.width)
                adjustedPos.x = Screen.width - rect.rect.width;
            if (mousePos.y - rect.rect.height < 0)
                adjustedPos.y = rect.rect.height;

            rect.position = adjustedPos;

            // Update button states based on conditions
            UpdateButtonStates();
        }

        void UpdateButtonStates()
        {
            Player localPlayer = Player.localPlayer;
            if (localPlayer == null || targetPlayer == null) return;

            // Inspect - always available
            if (inspectButton)
                inspectButton.interactable = true;

            // Trade - only if not already trading and systems support it
            if (tradeButton)
            {
                bool canTrade = localPlayer.trading.CanStartTrade() &&
                                targetPlayer.trading.CanStartTrade();
                tradeButton.interactable = canTrade;
            }

            // Party Invite - only if not in same party
            if (partyInviteButton)
            {
                bool inSameParty = localPlayer.party.InParty() &&
                                   localPlayer.party.party.Contains(targetPlayer.name);
                bool alreadyInvited = targetPlayer.party.inviteFrom == localPlayer.name;
                partyInviteButton.interactable = !inSameParty && !alreadyInvited;
            }

            // Guild Invite - only if you're in a guild and target isn't
            if (guildInviteButton)
            {
                bool inGuild = localPlayer.guild.InGuild();
                bool targetInGuild = targetPlayer.guild.InGuild();
                bool inSameGuild = inGuild && targetInGuild &&
                                   localPlayer.guild.guild.name == targetPlayer.guild.guild.name;
                guildInviteButton.interactable = inGuild && !inSameGuild;
            }

            // Whisper - always available
            if (whisperButton)
                whisperButton.interactable = true;
        }

        void OnInspectClicked()
        {
            if (targetPlayer != null && UIInspect.Instance != null)
            {
                UIInspect.Instance.Show(targetPlayer);
            }
            panel.SetActive(false);
        }

        void OnTradeClicked()
        {
            Player localPlayer = Player.localPlayer;
            if (targetPlayer != null && localPlayer != null)
            {
                // Set target first (required by uMMORPG)
                localPlayer.CmdSetTarget(targetPlayer.netIdentity);

                // Send trade request
                localPlayer.trading.CmdSendRequest();

                Debug.Log($"Sent trade request to {targetPlayer.name}");
            }
            panel.SetActive(false);
        }

        void OnPartyInviteClicked()
        {
            Player localPlayer = Player.localPlayer;
            if (targetPlayer != null && localPlayer != null)
            {
                // Use existing party invite command
                localPlayer.party.CmdInvite(targetPlayer.name);

                Debug.Log($"Invited {targetPlayer.name} to party");
            }
            panel.SetActive(false);
        }

        void OnGuildInviteClicked()
        {
            Player localPlayer = Player.localPlayer;
            if (targetPlayer != null && localPlayer != null)
            {
                // Set target first (required by uMMORPG)
                localPlayer.CmdSetTarget(targetPlayer.netIdentity);

                // Send guild invite
                localPlayer.guild.CmdInviteTarget();

                Debug.Log($"Invited {targetPlayer.name} to guild");
            }
            panel.SetActive(false);
        }

        void OnWhisperClicked()
        {
            // Open chat with whisper to this player
            if (UIChat.singleton != null && targetPlayer != null)
            {
                UIChat.singleton.gameObject.SetActive(true);
                UIChat.singleton.messageInput.text = $"/w {targetPlayer.name} ";
                UIChat.singleton.messageInput.ActivateInputField();
            }
            panel.SetActive(false);
        }
    }
}