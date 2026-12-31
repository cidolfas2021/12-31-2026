using Heathen.SteamworksIntegration;
using Heathen.SteamworksIntegration.API;
using Heathen.SteamworksIntegration.UI;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using GameZero;
using uMMORPG;

namespace GameZero
{
    public class SessionLobby_UIController : MonoBehaviour
    {
        [Header("References")]
        public battlescripts bs;

        public static SessionLobby_UIController singleton;
        public MyLobbyManager lobbyManager;

        [Header("UI Panels")]
        public GameObject sessionPanel;
        public GameObject panel;

        [Header("Slot UI")]
        public GameObject[] ownerPip;
        // Ready pips removed - no longer needed
        // public GameObject[] readyPip;
        // public GameObject[] waitingPip;
        public SteamUserAvatar[] memberSlotAvatars;
        public GameObject[] emptySlotButtons;

        [Header("UI Text")]
        public TextMeshProUGUI peerMessage;
        public TextMeshProUGUI gameCreatedMessage;

        [Header("Buttons")]
        public GameObject readyButton;
        public GameObject readyButtonWaiting;

        private List<LobbyMemberData> partyMembersOtherThanMe = new List<LobbyMemberData>();
        public bool timerstarted = false;
        public bool gamestarted = false;
        public bool isPanelOpened = false;

        void Awake()
        {
            if (singleton == null)
                singleton = this;
        }

        #region Lobby Commands

        public void LobbyCreator()
        {
            bs = Player.localPlayer.GetComponent<battlescripts>();
            bs.CmdLobbyCreator();
        }

        public void LobbyJoiner()
        {
            bs = Player.localPlayer.GetComponent<battlescripts>();
            bs.CmdLobbyJoiner();
        }

        public void PartySetup()
        {
            bs = Player.localPlayer.GetComponent<battlescripts>();
            bs.CmdPartySetup();
        }

        #endregion

        #region Lobby Events

        public void OnLobbyCreated()
        {
            if (lobbyManager.Lobby.IsOwner)
            {
                LobbyCreator();
            }

            gameCreatedMessage.text = string.Empty;
            UpdateSlotInfo();
        }

        public void OnJoinedALobby()
        {
            if (!lobbyManager.Lobby.IsOwner)
            {
                LobbyJoiner();
            }

            peerMessage.text = "... Waiting ...";
            UpdateSlotInfo();

            if (lobbyManager.HasServer)
                OnGameCreated(lobbyManager.GameServer);
        }

        public void HandleOnMemberLeft(UserLobbyLeaveData lobbyLeaveData)
        {
            Debug.Log($"A user named {lobbyLeaveData.user.Nickname} left the lobby");
            UpdateSlotInfo();
        }

        // SetReady method removed - no longer needed
        /*public void SetReady()
        {
            lobbyManager.IsPlayerReady = !lobbyManager.IsPlayerReady;
        }*/

        public void StartGame()
        {
            if (!lobbyManager.Lobby.IsOwner) return;

            // Ready check removed - game can start immediately
            PartySetup();

            try
            {
                CSteamID lobbyId = lobbyManager.Lobby.SteamId;
                LobbyMemberData owner = lobbyManager.Lobby.Owner;
                CSteamID ownerId = owner.user.id;

                SteamMatchmaking.SetLobbyGameServer(lobbyId, 0, 0, ownerId);
                Debug.Log("Game server set for P2P session");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error setting game server: {ex}");
            }
        }

        public void OnGameCreated(LobbyGameServer server)
        {
            if (lobbyManager.Lobby.IsOwner) return;

            peerMessage.text = "... Connecting ...";

            gameCreatedMessage.text =
                $"The owner has notified us that the server is ready:\n" +
                $"CSteamID: {server.id}\n" +
                $"IP: {server.IpAddress}\n" +
                $"Port: {server.port}\n\n" +
                $"Yes, it's normal for the IP and Port to be 0 in a P2P session.";
        }

        #endregion

        #region UI Updates

        public void UpdateSlotInfo()
        {
            if (!lobbyManager.HasLobby)
            {
                ClearAllSlots();
                return;
            }

            LobbyData lobby = lobbyManager.Lobby;
            sessionPanel.SetActive(true);

            UpdateLocalPlayerUI(lobby);

            // Track other members
            partyMembersOtherThanMe.Clear();
            foreach (var member in lobby.Members)
            {
                if (member.user != UserData.Me)
                    partyMembersOtherThanMe.Add(member);
            }

            ClearNonLocalSlots();

            // Fill slots with members
            for (int slot = 0; slot < partyMembersOtherThanMe.Count && slot < 3; slot++)
            {
                var member = partyMembersOtherThanMe[slot];
                UpdateSlot(slot + 1, member);
            }
        }

        private void ClearAllSlots()
        {
            sessionPanel.SetActive(false);
            peerMessage.text = "... Waiting ...";
            gameCreatedMessage.text = string.Empty;

            for (int i = 0; i < ownerPip.Length; i++)
            {
                ownerPip[i].SetActive(false);
                // Ready pips no longer used

                if (i < emptySlotButtons.Length)
                    emptySlotButtons[i].SetActive(true);
            }
        }

        private void UpdateLocalPlayerUI(LobbyData lobby)
        {
            if (lobby.IsOwner)
            {
                peerMessage.gameObject.SetActive(false);
                readyButtonWaiting.SetActive(false);
                readyButton.SetActive(true);
            }
            else
            {
                peerMessage.gameObject.SetActive(true);
                readyButtonWaiting.SetActive(false);
                readyButton.SetActive(false);
            }

            ownerPip[0].SetActive(lobby.IsOwner);
            // Ready status no longer displayed
        }

        private void ClearNonLocalSlots()
        {
            for (int slot = 0; slot < 3; slot++)
            {
                ownerPip[slot + 1].SetActive(false);
                // Ready pips no longer used

                if (slot < emptySlotButtons.Length)
                    emptySlotButtons[slot].SetActive(true);
            }
        }

        private void UpdateSlot(int slotIndex, LobbyMemberData member)
        {
            Debug.Log($"Updating slot {slotIndex} for member {member.user.Nickname} (SteamID: {member.user.id})");

            ownerPip[slotIndex].SetActive(member.IsOwner);
            // Ready status no longer displayed

            // Load avatar directly using UserData
            if (slotIndex - 1 < memberSlotAvatars.Length)
            {
                StartCoroutine(LoadAvatarWithRetry(memberSlotAvatars[slotIndex - 1], member.user));
            }

            if (slotIndex - 1 < emptySlotButtons.Length)
                emptySlotButtons[slotIndex - 1].SetActive(false);
        }

        private IEnumerator LoadAvatarWithRetry(SteamUserAvatar avatar, UserData user)
        {
            if (avatar == null || user == null) yield break;

            avatar.LoadAvatar(user);

            yield return new WaitForSeconds(1f);
            avatar.LoadAvatar(user); // retry
        }

        #endregion

        [ContextMenu("Test Running On Steam Deck")]
        public void TestIsOnSteamDeck()
        {
            try
            {
                Debug.Log($"Running on Steamdeck: {Heathen.SteamworksIntegration.API.Utilities.Client.IsSteamRunningOnSteamDeck}");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        public void OnLobbyLeave()
        {
            Debug.Log("Lobby leave invoked!");
        }
    }
}