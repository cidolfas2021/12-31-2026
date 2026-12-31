using Heathen.SteamworksIntegration;
using Heathen.SteamworksIntegration.API;
using Heathen.SteamworksIntegration.UI;
using Steamworks;
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace GameZero
{
    public class MyLobbyManager : MonoBehaviour
    {
        [Tooltip("The values to be used when searching for a lobby")]
        public SearchArguments searchArguments = new SearchArguments();
        [Tooltip("The values to be used when creating a new lobby")]
        public CreateArguments createArguments = new CreateArguments();

        [Header("Events")]
        public LobbyDataListEvent evtFound;
        public LobbyDataEvent evtEnterSuccess;
        public LobbyResponseEvent evtEnterFailure;
        public LobbyDataEvent evtCreated;
        public EResultEvent evtCreateFailed;
        public UnityEvent evtQuickMatchFailed;
        public LobbyDataUpdateEvent evtDataUpdated;
        public UnityEvent evtLeave;
        public UnityEvent evtAskedToLeave;
        public GameServerSetEvent evtGameCreated;
        public UserDataEvent evtUserJoined;
        public UserLeaveEvent evtUserLeft;

        // Callback handles for Steamworks callbacks
        private Callback<LobbyDataUpdate_t> m_LobbyDataUpdate;
        private Callback<LobbyChatUpdate_t> m_LobbyChatUpdate;
        private Callback<LobbyGameCreated_t> m_LobbyGameCreated;

        public LobbyData Lobby { get; set; }
        public bool HasLobby => Lobby != CSteamID.Nil.m_SteamID && SteamMatchmaking.GetNumLobbyMembers(Lobby) > 0;
        public bool IsPlayerOwner => HasLobby && Lobby.IsOwner;
        public bool AllPlayersReady => HasLobby && Lobby.AllPlayersReady;

        public bool IsPlayerReady
        {
            get => HasLobby && Heathen.SteamworksIntegration.API.Matchmaking.Client.GetLobbyMemberData(Lobby, Heathen.SteamworksIntegration.API.User.Client.Id, LobbyData.DataReady) == "true";
            set => Heathen.SteamworksIntegration.API.Matchmaking.Client.SetLobbyMemberData(Lobby, LobbyData.DataReady, value.ToString().ToLower());
        }

        public bool Full => HasLobby && Lobby.Full;
        public int Slots => HasLobby ? SteamMatchmaking.GetLobbyMemberLimit(Lobby) : 0;
        public int MemberCount => HasLobby ? SteamMatchmaking.GetNumLobbyMembers(Lobby) : 0;
        public bool IsTypeSet => HasLobby && Lobby.IsTypeSet;

        public ELobbyType Type
        {
            get => Lobby.Type;
            set { var l = Lobby; l.Type = value; }
        }

        public int MaxMembers
        {
            get => HasLobby ? Heathen.SteamworksIntegration.API.Matchmaking.Client.GetLobbyMemberLimit(new CSteamID(Lobby)) : 0;
            set => Heathen.SteamworksIntegration.API.Matchmaking.Client.SetLobbyMemberLimit(new CSteamID(Lobby), value);
        }

        public bool HasServer => SteamMatchmaking.GetLobbyGameServer(Lobby, out _, out _, out _);
        public LobbyGameServer GameServer => Heathen.SteamworksIntegration.API.Matchmaking.Client.GetLobbyGameServer(Lobby);

        public string this[string key]
        {
            get => Lobby[key];
            set { var lobby = Lobby; lobby[key] = value; }
        }

        public LobbyMemberData this[UserData user] => Lobby[user];

        private void OnEnable()
        {
            // Register Steamworks callbacks
            m_LobbyDataUpdate = Callback<LobbyDataUpdate_t>.Create(HandleLobbyDataUpdate);
            m_LobbyChatUpdate = Callback<LobbyChatUpdate_t>.Create(HandleChatUpdate);
            m_LobbyGameCreated = Callback<LobbyGameCreated_t>.Create(HandleGameServerSet);
        }

        private void OnDisable()
        {
            m_LobbyDataUpdate?.Dispose();
            m_LobbyChatUpdate?.Dispose();
            m_LobbyGameCreated?.Dispose();
        }
        private void Start()
        {
            Debug.Log("=== STEAM DIAGNOSTIC ===");
            Debug.Log($"Steam Running: {SteamAPI.IsSteamRunning()}");

            try
            {
                CSteamID myId = SteamUser.GetSteamID();
                Debug.Log($"My Steam ID: {myId.m_SteamID}");
                Debug.Log($"Steam Name: {SteamFriends.GetPersonaName()}");
                Debug.Log($"Is Valid Steam ID: {myId.IsValid()}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Steam API Error: {ex.Message}");
            }
            Debug.Log("======================");
        }

        private void Update()
        {
            // CRITICAL: Process Steam callbacks every frame
            SteamAPI.RunCallbacks();
        }
        private void HandleChatUpdate(LobbyChatUpdate_t arg0)
        {
            if (arg0.m_ulSteamIDLobby == Lobby)
            {
                var state = (EChatMemberStateChange)arg0.m_rgfChatMemberStateChange;
                if (state == EChatMemberStateChange.k_EChatMemberStateChangeEntered)
                    evtUserJoined?.Invoke(arg0.m_ulSteamIDUserChanged);
                else if (state == EChatMemberStateChange.k_EChatMemberStateChangeLeft ||
                         state == EChatMemberStateChange.k_EChatMemberStateChangeDisconnected ||
                         state == EChatMemberStateChange.k_EChatMemberStateChangeKicked ||
                         state == EChatMemberStateChange.k_EChatMemberStateChangeBanned)
                    evtUserLeft?.Invoke(new UserLobbyLeaveData { user = arg0.m_ulSteamIDUserChanged, state = state });
            }
        }

        private void HandleGameServerSet(LobbyGameCreated_t arg0)
        {
            if (arg0.m_ulSteamIDLobby == Lobby)
                evtGameCreated.Invoke(GameServer);
        }

        private void HandleLobbyDataUpdate(LobbyDataUpdate_t arg0)
        {
            if (arg0.m_ulSteamIDLobby == Lobby)
            {
                var eventData = new LobbyDataUpdateEventData
                {
                    lobby = arg0.m_ulSteamIDLobby,
                    member = arg0.m_ulSteamIDMember != arg0.m_ulSteamIDLobby ? new LobbyMemberData { lobby = arg0.m_ulSteamIDLobby, user = arg0.m_ulSteamIDMember } : (LobbyMemberData?)null
                };

                evtDataUpdated?.Invoke(eventData);

                if (arg0.m_ulSteamIDMember == Heathen.SteamworksIntegration.API.User.Client.Id)
                {
                    var kickedData = Lobby["kicked"];
                    if (kickedData == "true")
                    {
                        evtAskedToLeave?.Invoke();
                    }
                }
            }
        }

        public bool SetType(ELobbyType type)
        {
            createArguments.type = type;
            return Heathen.SteamworksIntegration.API.Matchmaking.Client.SetLobbyType(Lobby, type);
        }

        public bool SetJoinable(bool makeJoinable) => Heathen.SteamworksIntegration.API.Matchmaking.Client.SetLobbyJoinable(Lobby, makeJoinable);

        public void QuickMatch(bool createOnFail = true)
        {
            if (HasLobby)
            {
                Leave();
            }

            Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListDistanceFilter(searchArguments.distance);
            if (searchArguments.slots > 0)
                Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListFilterSlotsAvailable(searchArguments.slots);

            foreach (var near in searchArguments.nearValues)
                Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListNearValueFilter(near.key, near.value);

            foreach (var numeric in searchArguments.numericFilters)
                Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListNumericalFilter(numeric.key, numeric.value, numeric.comparison);

            foreach (var text in searchArguments.stringFilters)
                Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListStringFilter(text.key, text.value, text.comparison);

            Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListResultCountFilter(1);

            Heathen.SteamworksIntegration.API.Matchmaking.Client.RequestLobbyList((r, e) =>
            {
                if (!e && r.Length >= 1)
                {
                    Heathen.SteamworksIntegration.API.Matchmaking.Client.JoinLobby(r[0], (r2, e2) =>
                    {
                        var responce = r2.Response;
                        if (!e2 && responce == EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
                        {
                            if (Heathen.SteamworksIntegration.API.App.isDebugging)
                                Debug.Log("Quick match found, joined lobby: " + r2.Lobby.ToString());

                            Lobby = r2.Lobby;
                            evtFound?.Invoke(r);
                            evtEnterSuccess.Invoke(r[0]);
                        }
                        else
                        {
                            if (responce == EChatRoomEnterResponse.k_EChatRoomEnterResponseLimited)
                            {
                                Debug.LogError("This user is limited and cannot create or join lobbies or chats.");
                                evtEnterFailure.Invoke(responce);
                            }
                            else
                            {
                                if (createOnFail)
                                {
                                    if (Heathen.SteamworksIntegration.API.App.isDebugging)
                                        Debug.LogError("Quick match failed, lobbies found but failed to join ... creating lobby.");
                                    Create();
                                }
                                else
                                    evtQuickMatchFailed.Invoke();
                            }
                        }
                    });
                }
                else
                {
                    if (createOnFail)
                    {
                        if (Heathen.SteamworksIntegration.API.App.isDebugging)
                            Debug.Log("Quick match failed, no lobbies found ... creating lobby.");
                        Create();
                    }
                    else
                        evtQuickMatchFailed.Invoke();
                }
            });
        }

        public void Create() => Create(null);

        public void Create(string name, ELobbyType type, int slots, params MetadataTemplate[] metadata)
        {
            createArguments.name = name;
            createArguments.type = type;
            createArguments.slots = slots;
            createArguments.metadata.Clear();
            createArguments.metadata.AddRange(metadata);
            Create(null);
        }

        public void Create(ELobbyType type, int slots, params MetadataTemplate[] metadata)
        {
            createArguments.name = string.Empty;
            createArguments.type = type;
            createArguments.slots = slots;
            createArguments.metadata.Clear();
            createArguments.metadata.AddRange(metadata);
            Create(null);
        }

        public void Create(Action<EResult, LobbyData, bool> callback)
        {
            if (HasLobby)
            {
                Leave();
            }

            // FIXED: Added SteamLobbyModeType.Session back - your Heathen version requires 4 parameters
            Heathen.SteamworksIntegration.API.Matchmaking.Client.CreateLobby(
                createArguments.type,            // Parameter 1: ELobbyType
                SteamLobbyModeType.Session,     // Parameter 2: SteamLobbyModeType (REQUIRED)
                createArguments.slots,           // Parameter 3: int (max players)
                (result, lobby, ioError) =>      // Parameter 4: Callback (REQUIRED)
                {
                    if (!ioError)
                    {
                        if (result == EResult.k_EResultOK)
                        {
                            if (Heathen.SteamworksIntegration.API.App.isDebugging)
                                Debug.Log("New lobby created.");

                            Lobby = lobby;

                            // Set lobby metadata
                            lobby[LobbyData.DataName] = createArguments.name;

                            foreach (var data in createArguments.metadata)
                                lobby[data.key] = data.value;

                            evtCreated?.Invoke(lobby);
                        }
                        else
                        {
                            Debug.Log($"No lobby created Steam API responce code: {result}");
                            evtCreateFailed?.Invoke(result);
                        }
                    }
                    else
                    {
                        Debug.LogError("Lobby creation failed with message: IOFailure\nSteam API responded with a general IO Failure.");
                        evtCreateFailed?.Invoke(EResult.k_EResultIOFailure);
                    }

                    callback?.Invoke(result, lobby, ioError);
                });
        }

        public void Search(int maxResults)
        {
            if (maxResults <= 0)
                return;

            Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListDistanceFilter(searchArguments.distance);
            if (searchArguments.slots > 0)
                Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListFilterSlotsAvailable(searchArguments.slots);

            foreach (var near in searchArguments.nearValues)
                Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListNearValueFilter(near.key, near.value);

            foreach (var numeric in searchArguments.numericFilters)
                Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListNumericalFilter(numeric.key, numeric.value, numeric.comparison);

            foreach (var text in searchArguments.stringFilters)
                Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListStringFilter(text.key, text.value, text.comparison);

            Heathen.SteamworksIntegration.API.Matchmaking.Client.AddRequestLobbyListResultCountFilter(maxResults);

            Heathen.SteamworksIntegration.API.Matchmaking.Client.RequestLobbyList((r, e) =>
            {
                if (!e)
                {
                    evtFound?.Invoke(r);
                }
                else
                {
                    evtFound?.Invoke(new LobbyData[0]);
                }
            });
        }

        public void Join(LobbyData lobby)
        {
            if (HasLobby)
            {
                Leave();
            }

            Heathen.SteamworksIntegration.API.Matchmaking.Client.JoinLobby(lobby, (r, e) =>
            {
                if (!e)
                {
                    if (r.Response == EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
                    {
                        if (Heathen.SteamworksIntegration.API.App.isDebugging)
                            Debug.Log("Joined lobby: " + lobby.ToString());

                        Lobby = r.Lobby;
                        evtEnterSuccess.Invoke(lobby);
                    }
                    else
                        evtEnterFailure.Invoke(r.Response);
                }
                else
                    evtEnterFailure.Invoke(EChatRoomEnterResponse.k_EChatRoomEnterResponseError);
            });
        }

        public void Join(ulong lobby)
        {
            if (HasLobby)
            {
                Leave();
            }

            Heathen.SteamworksIntegration.API.Matchmaking.Client.JoinLobby(lobby, (r, e) =>
            {
                if (!e)
                {
                    if (r.Response == EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
                    {
                        if (Heathen.SteamworksIntegration.API.App.isDebugging)
                            Debug.Log("Joined lobby: " + lobby.ToString());

                        Lobby = r.Lobby;
                        evtEnterSuccess.Invoke(lobby);
                    }
                    else
                        evtEnterFailure.Invoke(r.Response);
                }
                else
                    evtEnterFailure.Invoke(EChatRoomEnterResponse.k_EChatRoomEnterResponseError);
            });
        }

        public void Join(string lobbyIdAsString)
        {
            if (HasLobby)
            {
                Leave();
            }

            if (ulong.TryParse(lobbyIdAsString, out ulong result))
                Join(result);
        }

        public void Leave()
        {
            if (HasLobby)
            {
                Lobby.Leave();
                Lobby = CSteamID.Nil.m_SteamID;
                evtLeave.Invoke();
            }
        }

        public bool SetLobbyData(string key, string value) => Heathen.SteamworksIntegration.API.Matchmaking.Client.SetLobbyData(Lobby, key, value);
        public void SetMemberData(string key, string value) => Heathen.SteamworksIntegration.API.Matchmaking.Client.SetLobbyMemberData(Lobby, key, value);
        public LobbyMemberData GetLobbyMember(UserData member) => new LobbyMemberData { lobby = Lobby, user = member };
        public string GetLobbyData(string key) => Heathen.SteamworksIntegration.API.Matchmaking.Client.GetLobbyData(Lobby, key);
        public string GetMemberData(UserData member, string key) => Heathen.SteamworksIntegration.API.Matchmaking.Client.GetLobbyMemberData(Lobby, member, key);
        public bool IsMemberReady(UserData member) => Heathen.SteamworksIntegration.API.Matchmaking.Client.GetLobbyMemberData(Lobby, member, LobbyData.DataReady) == "true";
        public void KickMember(UserData member) => Lobby.KickMember(member);
        public void Invite(UserData user) => Heathen.SteamworksIntegration.API.Matchmaking.Client.InviteUserToLobby(Lobby, user);
        public void Invite(uint FriendId) => Heathen.SteamworksIntegration.API.Matchmaking.Client.InviteUserToLobby(Lobby, UserData.Get(FriendId));
        public LobbyMemberData[] Members => Heathen.SteamworksIntegration.API.Matchmaking.Client.GetLobbyMembers(Lobby);
    }
}