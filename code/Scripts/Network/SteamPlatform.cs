using System;
using HotelDeNuit.Game;
using Steamworks;
using UnityEngine;

namespace HotelDeNuit.Network
{
    /// <summary>
    /// Steam (Steamworks.NET) : démarrage de l'API, lobby (Amis seulement / Sur invitation / Publique), invitations
    /// par l'overlay, rejoindre depuis une invitation ou depuis la liste d'amis (« Rejoindre la partie »).
    /// Le jeu passe par Steam seulement si Steam tourne : sinon tout reste en Local / LAN (UnityTransport).
    /// En test, l'AppID est 480 (Spacewar) dans steam_appid.txt (dossier du projet, et à côté de l'exe).
    /// </summary>
    public class SteamPlatform : MonoBehaviour
    {
        public static SteamPlatform Instance { get; private set; }
        /// <summary>Steam a démarré (client Steam ouvert, DLL présente).</summary>
        public static bool Ready { get; private set; }
        /// <summary>Lobby Steam actuel (invalide si aucun).</summary>
        public static CSteamID Lobby { get; private set; } = CSteamID.Nil;
        public static bool InLobby => Ready && Lobby.IsValid();

        /// <summary>On est entré dans le lobby d'un ami : il faut se connecter à son SteamID (l'hôte).</summary>
        public static event Action<ulong> JoinHostRequested;

        Callback<GameLobbyJoinRequested_t> _joinRequested;
        Callback<GameRichPresenceJoinRequested_t> _richJoin;
        Callback<LobbyEnter_t> _lobbyEnter;
        CallResult<LobbyCreated_t> _created;
        ulong _pendingLobby;
        GameManager.Visibility _wantedVisibility = GameManager.Visibility.Amis;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Ready = false;
            Lobby = CSteamID.Nil;
            JoinHostRequested = null;
            _friendsAt = -100f;
        }

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("Steam");
            DontDestroyOnLoad(go);
            go.AddComponent<SteamPlatform>();
        }

        void Awake()
        {
            Instance = this;
            try
            {
                if (!Packsize.Test()) { Debug.LogWarning("[Steam] Mauvaise version de Steamworks.NET pour cette plateforme."); return; }
                if (!DllCheck.Test()) { Debug.LogWarning("[Steam] steam_api64.dll introuvable ou trop ancienne."); return; }
                Ready = SteamAPI.Init();
            }
            catch (DllNotFoundException e)
            {
                Debug.LogWarning("[Steam] DLL Steam absente : mode Local seulement. " + e.Message);
                Ready = false;
            }
            if (!Ready)
            {
                Debug.Log("[Steam] Steam n'est pas lancé (ou steam_appid.txt manque) : mode Local / LAN.");
                return;
            }
            Debug.Log("[Steam] Connecté en tant que " + SteamFriends.GetPersonaName() + ".");

            _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(r => SteamMatchmaking.JoinLobby(r.m_steamIDLobby));
            _richJoin = Callback<GameRichPresenceJoinRequested_t>.Create(r => TryJoinFromConnect(r.m_rgchConnect));
            _lobbyEnter = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
            _created = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);

            // Jeu lancé depuis une invitation Steam : « +connect_lobby <id> » sur la ligne de commande.
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "+connect_lobby" && ulong.TryParse(args[i + 1], out var id)) _pendingLobby = id;
        }

        void Start()
        {
            if (Ready && _pendingLobby != 0) SteamMatchmaking.JoinLobby(new CSteamID(_pendingLobby));
        }

        void Update()
        {
            if (Ready) SteamAPI.RunCallbacks();
        }

        void OnApplicationQuit()
        {
            if (!Ready) return;
            LeaveLobby();
            SteamAPI.Shutdown();
            Ready = false;
        }

        // ------------------------------------------------------------------
        // Infos joueur
        // ------------------------------------------------------------------

        public static string PersonaName => Ready ? SteamFriends.GetPersonaName() : null;

        static float _friendsAt = -100f;
        static int _friendsOnline;

        /// <summary>Nombre d'amis Steam connectés (recompté toutes les 10 s, pour le menu principal).</summary>
        public static int FriendsOnline
        {
            get
            {
                if (!Ready) return 0;
                if (Time.unscaledTime - _friendsAt < 10f) return _friendsOnline;
                _friendsAt = Time.unscaledTime;
                int count = 0, n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
                for (int i = 0; i < n; i++)
                    if (SteamFriends.GetFriendPersonaState(SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate)) != EPersonaState.k_EPersonaStateOffline) count++;
                return _friendsOnline = count;
            }
        }

        // ------------------------------------------------------------------
        // Lobby
        // ------------------------------------------------------------------

        static ELobbyType ToType(GameManager.Visibility v) => v switch
        {
            GameManager.Visibility.Publique => ELobbyType.k_ELobbyTypePublic,
            GameManager.Visibility.Code => ELobbyType.k_ELobbyTypePrivate, // « Sur invitation »
            _ => ELobbyType.k_ELobbyTypeFriendsOnly,
        };

        /// <summary>L'hôte crée le lobby Steam (après avoir démarré la partie avec le transport Steam).</summary>
        public static void CreateLobby(GameManager.Visibility visibility, int maxPlayers)
        {
            if (!Ready || Instance == null) return;
            LeaveLobby();
            Instance._wantedVisibility = visibility;
            Instance._created.Set(SteamMatchmaking.CreateLobby(ToType(visibility), Mathf.Clamp(maxPlayers, 1, NetworkBootstrap.MaxPlayers)));
        }

        void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK)
            {
                Debug.LogWarning("[Steam] Lobby non créé : " + (ioFailure ? "erreur réseau" : result.m_eResult.ToString()));
                return;
            }
            Lobby = new CSteamID(result.m_ulSteamIDLobby);
            SteamMatchmaking.SetLobbyData(Lobby, "hdn", "1");
            SteamMatchmaking.SetLobbyData(Lobby, "name", "Hôtel de Nuit · " + SteamFriends.GetPersonaName());
            SetPresence();
            Debug.Log("[Steam] Lobby créé : " + Lobby.m_SteamID + " (" + _wantedVisibility + ")");
        }

        void OnLobbyEnter(LobbyEnter_t entered)
        {
            var lobby = new CSteamID(entered.m_ulSteamIDLobby);
            if (entered.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                Debug.LogWarning("[Steam] Impossible d'entrer dans le lobby (" + entered.m_EChatRoomEnterResponse + ").");
                return;
            }
            Lobby = lobby;
            var owner = SteamMatchmaking.GetLobbyOwner(lobby);
            if (owner == SteamUser.GetSteamID()) return; // c'est notre propre lobby (l'hôte)
            SetPresence();
            Debug.Log("[Steam] Entré dans le lobby de " + SteamFriends.GetFriendPersonaName(owner) + " : connexion...");
            JoinHostRequested?.Invoke(owner.m_SteamID);
        }

        void TryJoinFromConnect(string connect)
        {
            if (string.IsNullOrEmpty(connect)) return;
            var parts = connect.Split(' ');
            for (int i = 0; i < parts.Length - 1; i++)
                if (parts[i] == "+connect_lobby" && ulong.TryParse(parts[i + 1], out var id))
                    SteamMatchmaking.JoinLobby(new CSteamID(id));
        }

        static void SetPresence()
        {
            if (!InLobby) return;
            SteamFriends.SetRichPresence("connect", "+connect_lobby " + Lobby.m_SteamID);
            SteamFriends.SetRichPresence("status", "Dans le camion de déménagement");
        }

        /// <summary>Visibilité choisie dans le lobby (hôte) : Amis seulement / Sur invitation / Publique.</summary>
        public static void SetVisibility(GameManager.Visibility visibility)
        {
            if (Instance != null) Instance._wantedVisibility = visibility;
            if (InLobby) SteamMatchmaking.SetLobbyType(Lobby, ToType(visibility));
        }

        public static void SetMaxPlayers(int maxPlayers)
        {
            if (InLobby) SteamMatchmaking.SetLobbyMemberLimit(Lobby, Mathf.Clamp(maxPlayers, 1, NetworkBootstrap.MaxPlayers));
        }

        /// <summary>Ouvre l'overlay Steam pour inviter des amis dans le lobby.</summary>
        public static void InviteFriends()
        {
            if (InLobby) SteamFriends.ActivateGameOverlayInviteDialog(Lobby);
        }

        public static void LeaveLobby()
        {
            if (Ready && Lobby.IsValid()) SteamMatchmaking.LeaveLobby(Lobby);
            Lobby = CSteamID.Nil;
            if (Ready) SteamFriends.ClearRichPresence();
        }
    }
}
