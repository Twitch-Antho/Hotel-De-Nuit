using System.Net;
using System.Net.Sockets;
using HotelDeNuit.Game;
using HotelDeNuit.Voice;
using Unity.Netcode;
using Netcode.Transports;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace HotelDeNuit.Network
{
    /// <summary>
    /// Menu de connexion : héberger une partie ou rejoindre un ami (adresse IP),
    /// 4 joueurs maximum. Plus tard : lobbies Steam à la place de l'adresse IP.
    /// </summary>
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public partial class NetworkBootstrap : MonoBehaviour
    {
        public const int MaxPlayers = 4;

        [Header("Prefabs réseau (remplis par le builder)")]
        public GameObject playerPrefab;
        public NetworkObject gameManagerPrefab;
        public GameObject[] networkPrefabs;

        [Header("Connexion")]
        public string address = "127.0.0.1";
        public ushort port = 7777;

        public static string LocalPlayerName = "Joueur";

        NetworkManager _nm;
        UnityTransport _transport;
        SteamNetworkingSocketsTransport _steamTransport;
        bool _steamSession;

        /// <summary>Mode réseau préféré : true = Local / LAN même si Steam tourne (tests à plusieurs sur le même PC).</summary>
        public static bool PreferLocal
        {
            get => PlayerPrefs.GetInt("hdn_reseau_local", 0) == 1;
            set => PlayerPrefs.SetInt("hdn_reseau_local", value ? 1 : 0);
        }

        /// <summary>La partie en cours passe par Steam (lobby + invitations), sinon par le réseau local.</summary>
        public bool SteamSession => _steamSession;

        /// <summary>Steam est disponible et choisi pour créer une partie.</summary>
        public static bool UseSteam => SteamPlatform.Ready && !PreferLocal;
        bool _prefabsRegistered;
        string _portText;
        string _status = "";

        void Awake()
        {
            Instance = this;
            _nm = GetComponent<NetworkManager>();
            _transport = GetComponent<UnityTransport>();
            _nm.NetworkConfig.NetworkTransport = _transport;
            _portText = port.ToString();
            SteamPlatform.Ensure();
            SteamPlatform.JoinHostRequested += JoinSteamHost;
            LocalPlayerName = PlayerPrefs.GetString("hdn_pseudo", SteamPlatform.PersonaName ?? "Joueur " + Random.Range(100, 1000));

            _nm.OnClientDisconnectCallback += OnClientDisconnect;
            _nm.OnClientStopped += _ => { VoiceRelay.Unregister(); SteamPlatform.LeaveLobby(); _steamSession = false; };
            _nm.OnServerStopped += _ => VoiceRelay.Unregister();
        }

        // ------------------------------------------------------------------
        // Tests à plusieurs (ligne de commande d'un build de développement) :
        //   -hdn-join 127.0.0.1   rejoint la partie automatiquement
        //   -hdn-name Bob         pseudo
        //   -hdn-ready            appuie sur PRÊT une fois assis
        //   -hdn-shots dossier    photos d'écran régulières (lobby, partie)
        // ------------------------------------------------------------------

        void Start()
        {
            if (_shopArrival != null)
            {
                var message = _shopArrival;
                _shopArrival = null;
                StartCoroutine(HostAtShop(message));
                return;
            }
            if (!Debug.isDebugBuild && !Application.isEditor) return;
            var args = System.Environment.GetCommandLineArgs();
            string Arg(string name)
            {
                int i = System.Array.IndexOf(args, name);
                return i < 0 ? null : i + 1 < args.Length ? args[i + 1] : "";
            }
            if (Arg("-hdn-name") is { Length: > 0 } name) LocalPlayerName = name;
            if (Arg("-hdn-join") is { Length: > 0 } join) StartCoroutine(DevJoin(join, Arg("-hdn-ready") != null, Arg("-hdn-shots")));
        }

        System.Collections.IEnumerator DevJoin(string address, bool ready, string shots)
        {
            yield return new WaitForSeconds(1f);
            JoinWithCode(address);
            float start = Time.realtimeSinceStartup;
            int shot = 0, hurtShots = 0;
            float lastHurt = -10f, hurtShotAt = -1f;
            float[] times = { 6f, 9f, 13f, 20f, 26f, 34f, 40f, 44f, 48f, 52f, 56f, 60f, 66f };
            while (Time.realtimeSinceStartup - start < 90f)
            {
                var me = Player.PlayerNetwork.Local;
                // Photo juste après avoir été frappé (vignette rouge).
                if (!string.IsNullOrEmpty(shots) && me != null && me.LastHurtTime > lastHurt + 0.01f) { lastHurt = me.LastHurtTime; hurtShotAt = Time.realtimeSinceStartup + 0.08f; }
                if (hurtShotAt > 0f && Time.realtimeSinceStartup > hurtShotAt)
                {
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shots, "client_touche_" + hurtShots++ + ".png"));
                    hurtShotAt = -1f;
                }
                if (ready && me != null && me.IsSpawned && !me.Ready.Value && Time.realtimeSinceStartup - start > 10f)
                    me.Ready.Value = true;
                if (!string.IsNullOrEmpty(shots) && shot < times.Length && Time.realtimeSinceStartup - start > times[shot])
                {
                    System.IO.Directory.CreateDirectory(shots);
                    if (shot == 2) Player.LobbyMenu.Hidden = true;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shots, "client_" + shot + ".png"));
                    shot++;
                }
                yield return null;
            }
        }

        void RegisterPrefabs()
        {
            if (_prefabsRegistered) return;
            _prefabsRegistered = true;
            _nm.NetworkConfig.PlayerPrefab = playerPrefab;
            // Netcode a peut-être déjà ces prefabs (liste DefaultNetworkPrefabs) : on évite les doublons.
            var prefabs = _nm.NetworkConfig.Prefabs;
            if (!prefabs.Contains(playerPrefab)) _nm.AddNetworkPrefab(playerPrefab);
            foreach (var prefab in networkPrefabs)
                if (prefab != null && !prefabs.Contains(prefab)) _nm.AddNetworkPrefab(prefab);
            _nm.NetworkConfig.ConnectionApproval = true;
            _nm.ConnectionApprovalCallback = ApproveConnection;
        }

        void Host()
        {
            try
            {
                RegisterPrefabs();
                bool steam = UseSteam;
                UseTransport(steam);
                if (!steam) _transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
                bool started = _nm.StartHost();
                Debug.Log($"[Hotel de Nuit] StartHost = {started} (IsServer={_nm.IsServer}, IsClient={_nm.IsClient}, IsHost={_nm.IsHost})");
                if (!started)
                {
                    _status = "Impossible d'héberger (port " + port + " déjà utilisé ?)";
                    return;
                }
                VoiceRelay.Register(_nm);
                var gm = Instantiate(gameManagerPrefab);
                gm.Spawn();
                if (steam)
                {
                    // Partie Steam : « Amis seulement » par défaut, puis le lobby Steam (invitations, liste d'amis).
                    var session = gm.GetComponent<GameManager>();
                    session.LobbyVisibility.Value = GameManager.Visibility.Amis;
                    SteamPlatform.CreateLobby(session.LobbyVisibility.Value, session.MaxPlayers.Value);
                }
                _status = "";
            }
            catch (System.Exception e)
            {
                _status = "Erreur : " + e.Message;
                Debug.LogException(e);
            }
        }

        void Join()
        {
            try
            {
                RegisterPrefabs();
                UseTransport(false);
                _transport.SetConnectionData(address.Trim(), port);
                bool started = _nm.StartClient();
                Debug.Log($"[Hotel de Nuit] StartClient vers {address}:{port} = {started}");
                if (!started)
                {
                    _status = "Impossible de se connecter.";
                    return;
                }
                VoiceRelay.Register(_nm);
                _status = "Connexion à " + address + "...";
            }
            catch (System.Exception e)
            {
                _status = "Erreur : " + e.Message;
                Debug.LogException(e);
            }
        }

        /// <summary>Choisit le transport : Steam (SteamNetworkingSockets, P2P via les relais Steam) ou UnityTransport (LAN).</summary>
        void UseTransport(bool steam)
        {
            if (steam && _steamTransport == null) _steamTransport = gameObject.AddComponent<SteamNetworkingSocketsTransport>();
            _nm.NetworkConfig.NetworkTransport = steam ? _steamTransport : _transport;
            _steamSession = steam;
        }

        /// <summary>On est entré dans le lobby Steam d'un ami : connexion à son SteamID (quitte la partie en cours).</summary>
        void JoinSteamHost(ulong hostSteamId)
        {
            if (_nm.IsClient || _nm.IsServer) StartCoroutine(RestartAsSteamClient(hostSteamId));
            else StartSteamClient(hostSteamId);
        }

        System.Collections.IEnumerator RestartAsSteamClient(ulong hostSteamId)
        {
            _nm.Shutdown();
            for (int i = 0; i < 240 && _nm.ShutdownInProgress; i++) yield return null;
            yield return null;
            StartSteamClient(hostSteamId);
        }

        void StartSteamClient(ulong hostSteamId)
        {
            try
            {
                RegisterPrefabs();
                UseTransport(true);
                _steamTransport.ConnectToSteamID = hostSteamId;
                bool started = _nm.StartClient();
                Debug.Log($"[Hotel de Nuit] StartClient Steam vers {hostSteamId} = {started}");
                if (!started) { _status = "Impossible de rejoindre la partie Steam."; return; }
                VoiceRelay.Register(_nm);
                _status = "Connexion à la partie de ton ami (Steam)...";
            }
            catch (System.Exception e)
            {
                _status = "Erreur : " + e.Message;
                Debug.LogException(e);
            }
        }

        void OnDestroy() => SteamPlatform.JoinHostRequested -= JoinSteamHost;

        public static NetworkBootstrap Instance { get; private set; }

        /// <summary>Code à donner aux amis (adresse de cet hôte).</summary>
        public string HostCode => JoinCode.Encode(LocalIp(), port);

        /// <summary>Texte d'état (connexion, erreur...) affiché par les menus.</summary>
        public string Status => _status;

        /// <summary>Rejoindre une partie avec un code (ou une adresse IP). Quitte d'abord la partie en cours.</summary>
        public void JoinWithCode(string code)
        {
            if (!JoinCode.TryDecode(code, out var ip, out var p))
            {
                _status = "Code invalide : vérifie les 7 caractères.";
                return;
            }
            address = ip;
            port = p;
            _portText = port.ToString();
            if (_nm.IsClient || _nm.IsServer) StartCoroutine(RestartAs(false));
            else Join();
        }

        /// <summary>Quitte la partie en cours et en crée une nouvelle (onglet « Créer » d'un client).</summary>
        public void HostNewSession()
        {
            if (_nm.IsClient || _nm.IsServer) StartCoroutine(RestartAs(true));
            else Host();
        }

        public void Leave()
        {
            HotelDeNuit.Player.SettingsPanel.IsOpen = false;
            _nm.Shutdown();
            _status = "";
        }

        System.Collections.IEnumerator RestartAs(bool host)
        {
            _nm.Shutdown();
            for (int i = 0; i < 240 && _nm.ShutdownInProgress; i++) yield return null;
            yield return null;
            if (host) Host();
            else Join();
        }

        void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            int count = _nm.ConnectedClientsIds.Count;
            var session = GameManager.Instance;
            int max = session != null ? Mathf.Clamp(session.MaxPlayers.Value, 1, MaxPlayers) : MaxPlayers;
            response.Approved = count < max;
            Debug.Log($"[Hotel de Nuit] Demande de connexion du client {request.ClientNetworkId} : {(response.Approved ? "acceptée" : "refusée (plein)")}");
            response.Reason = $"La partie est pleine ({max} joueur{(max > 1 ? "s" : "")} maximum).";
            response.CreatePlayerObject = true;

            var layout = LevelLayout.Instance;
            if (layout == null) return;
            var gm = GameManager.Instance;
            var points = gm != null && gm.Phase.Value == GamePhase.Boutique ? layout.shopSpawnPoints : layout.playerSpawnPoints;
            if (points == null || points.Length == 0) return;
            var point = points[count % points.Length];
            response.Position = point.position;
            response.Rotation = point.rotation;
        }

        void OnClientDisconnect(ulong clientId)
        {
            if (_nm.IsServer || clientId != _nm.LocalClientId) return;
            _status = string.IsNullOrEmpty(_nm.DisconnectReason) ? "Déconnecté de la partie." : _nm.DisconnectReason;
        }

        public static string LocalIp()
        {
            try
            {
                foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                    if (ip.AddressFamily == AddressFamily.InterNetwork) return ip.ToString();
            }
            catch (SocketException) { }
            return "?";
        }

        void OnGUI()
        {
            GUI.depth = -50; // au-dessus du HUD (fondu de la transition vers le lobby)
            DrawGui();
            float fs = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(fs, fs, 1f));
            DrawTransitionFade(Screen.width / fs, 1080f);
        }

        void DrawGui()
        {
            // Dessiné sur 1080 px virtuels, comme le HUD : tout suit la taille de la fenêtre (même petite), rien ne déborde.
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;
            EnsureStyles();

            if (!_nm.IsClient && !_nm.IsServer)
            {
                // Menu principal : il suit la taille de la fenêtre (même petite), dessiné sur 1080 px virtuels.
                s = Screen.height / 1080f;
                GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
                w = Screen.width / s;
                if (_showHelp) DrawHelp(w, Screen.height / s);
                else if (_showCredits) DrawCredits(w, Screen.height / s);
                else if (_trStart < 0f || HotelDeNuit.World.MenuCamera.Active) DrawMainMenu(w, Screen.height / s);
                return;
            }

            // En jeu, seulement quand la souris est libre (Échap) : infos de connexion, Quitter, Paramètres, Comment jouer.
            if (_showHelp)
            {
                DrawHelp(w, Screen.height / s);
                return;
            }
            if (Cursor.lockState == CursorLockMode.Locked) return;
            // Lobby (salle d'attente) : il a son propre écran, avec Quitter.
            if (GameManager.Instance != null && GameManager.Instance.Phase.Value == GamePhase.Attente) return;
            // Boutique ou lecture ouverte : on ne dessine rien par-dessus.
            var me = HotelDeNuit.Player.PlayerNetwork.Local;
            if ((me != null && me.hud != null && me.hud.ShopOpen) || HotelDeNuit.Player.ReadingPanel.IsOpen) return;
            float y = 240f;
            string role = _nm.IsHost ? "Hôte · IP locale " + LocalIp() + ":" + port
                : _nm.IsConnectedClient ? "Client connecté" : "Connexion en cours...";
            GUI.Label(new Rect(w - 520f, y, 510f, 30f), role + " · " + PlayerNetworkCount() + "/" + MaxPlayers + " joueurs", _rightStyle);
            if (!string.IsNullOrEmpty(_status)) GUI.Label(new Rect(w - 720f, y + 30f, 710f, 60f), _status, _rightStyle);
            if (GUI.Button(new Rect(w - 230f, y + 90f, 220f, 44f), "Quitter la partie", _buttonStyle))
            {
                HotelDeNuit.Player.SettingsPanel.IsOpen = false;
                _nm.Shutdown();
                _status = "";
            }
            if (!HotelDeNuit.Player.SettingsPanel.IsOpen && GUI.Button(new Rect(w - 230f, y + 144f, 220f, 44f), "Paramètres", _buttonStyle))
                HotelDeNuit.Player.SettingsPanel.IsOpen = true;
            if (GUI.Button(new Rect(w - 230f, y + 198f, 220f, 44f), "Comment jouer", _buttonStyle))
                OpenHelp();
        }

        bool _showHelp, _showCredits;
        int _helpTab; // 0 : tutoriel en images, 1 : tout le détail (l'ancienne page « But du jeu »)
        bool _guideLocked;

        void OpenHelp()
        {
            Tutorial.Open();
            _helpTab = 0;
            _showHelp = true;
        }

        const float HelpHeader = 64f;

        /// <summary>
        /// « Comment jouer » : le tutoriel en images et la page « But du jeu » réunis, avec deux onglets en haut.
        /// Chaque page garde son bouton Retour (en haut à droite), qui ferme le tout.
        /// </summary>
        void DrawHelp(float w, float h)
        {
            // La page est décalée sous les onglets par la matrice (pas par un GUI.BeginGroup : les flèches du tutoriel,
            // tracées en tournant la matrice, se retrouvaient décalées dans un groupe).
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.Translate(new Vector3(0f, HelpHeader, 0f));
            bool close = _helpTab == 0 ? Tutorial.Draw(w, h - HelpHeader) : GameGuide.Draw(w, h - HelpHeader);
            GUI.matrix = matrix;
            if (close) _showHelp = false;

            EnsureMenuStyles();
            MenuFill(new Rect(0f, 0f, w, HelpHeader), new Color(0.02f, 0.015f, 0.015f, 1f));
            MenuFill(new Rect(0f, HelpHeader - 2f, w, 2f), new Color(MenuGold.r, MenuGold.g, MenuGold.b, 0.6f));
            var title = new GUIStyle(_menuItem) { fontSize = 26 };
            title.normal.textColor = MenuGold;
            GUI.Label(new Rect(40f, 0f, 300f, HelpHeader), "COMMENT JOUER", title);
            string[] tabs = { "Tutoriel en images", "Tout le détail" };
            for (int i = 0; i < tabs.Length; i++)
            {
                var r = new Rect(330f + i * 290f, 10f, 270f, HelpHeader - 20f);
                bool active = _helpTab == i, over = r.Contains(Event.current.mousePosition);
                MenuFill(r, active ? MenuGold : over ? new Color(0.35f, 0.08f, 0.09f) : new Color(0.15f, 0.06f, 0.06f));
                var label = new GUIStyle(_menuItem) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
                label.normal.textColor = active ? new Color(0.12f, 0.05f, 0.03f) : MenuText;
                GUI.Label(r, tabs[i], label);
                if (GUI.Button(r, GUIContent.none, _plain) && _helpTab != i)
                {
                    _helpTab = i;
                    if (i == 0) Tutorial.Open();
                }
            }
        }

        void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            UpdateTransition();
            if (!_nm.IsClient && !_nm.IsServer) UpdateMainMenuInput();
            if (_showHelp && escape) _showHelp = false;
            if (_showCredits && escape) _showCredits = false;

            // En jeu, la page « Comment jouer » bloque le personnage et libère la souris.
            bool page = _showHelp;
            var local = HotelDeNuit.Player.PlayerNetwork.Local;
            if (local == null || _guideLocked == page) return;
            _guideLocked = page;
            local.Controller.inputLocked = page;
            Cursor.lockState = page ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = page;
        }

        static int PlayerNetworkCount() => HotelDeNuit.Player.PlayerNetwork.All.Count;

        /// <summary>Scène du Level 5 (le Jardin d'hiver), à part du reste du jeu.</summary>
        public const string Floor5Scene = "Etage5_JardinDHiver";

        /// <summary>
        /// Bouton de test de la salle d'attente : quitte la partie en cours et ouvre le Level 5, qui lance tout seul
        /// une partie en solo (son propre mode test). Les autres joueurs connectés sont déconnectés.
        /// </summary>
        /// <summary>Scène principale du jeu (Levels 1 à 4, boutique).</summary>
        public const string MainScene = "Hotel_Level1";

        /// <summary>Message à afficher en arrivant à la boutique au retour du Level 5 (null : démarrage normal).</summary>
        static string _shopArrival;

        /// <summary>
        /// Fin du Level 5 (fuite réussie, jardin perdu ou équipe morte) : on quitte la scène du jardin,
        /// on recharge le jeu principal et on recrée une partie directement à la boutique.
        /// </summary>
        public static void ReturnToShop(string message)
        {
            if (_shopArrival != null) return; // déjà en route
            _shopArrival = message ?? "";
            var go = new GameObject("Retour à la boutique");
            DontDestroyOnLoad(go);
            go.AddComponent<SceneSwitcher>().scene = MainScene;
        }

        /// <summary>Après le retour du Level 5 : héberge une partie et place tout le monde à la boutique.</summary>
        System.Collections.IEnumerator HostAtShop(string message)
        {
            yield return null;
            Host();
            Game.GameManager gm = null;
            for (int i = 0; i < 240 && (gm = Game.GameManager.Instance) == null; i++) yield return null;
            if (gm == null) yield break;
            gm.Phase.Value = Game.GamePhase.Boutique; // tout de suite : personne ne s'assoit dans le camion
            for (int i = 0; i < 240 && HotelDeNuit.Player.PlayerNetwork.Local == null; i++) yield return null;
            yield return null;
            gm.ArriveAtShop(message);
        }

        public static void LaunchFloor5()
        {
            Game.GameManager.EndingReachedThisRun = false; // nouvelle tentative du Level 5
            var go = new GameObject("Passage au Level 5");
            DontDestroyOnLoad(go);
            go.AddComponent<SceneSwitcher>().scene = Floor5Scene;
        }

        /// <summary>Quitte la partie en cours (le NetworkManager de chaque scène est différent) et charge une autre scène.</summary>
        sealed class SceneSwitcher : MonoBehaviour
        {
            public string scene;

            System.Collections.IEnumerator Start()
            {
                var nm = NetworkManager.Singleton;
                if (nm != null)
                {
                    nm.Shutdown();
                    for (int i = 0; i < 120 && nm.ShutdownInProgress; i++) yield return null;
                    // Le NetworkManager du jeu survit aux changements de scène : on l'enlève, le Level 5 a le sien.
                    Destroy(nm.gameObject);
                    yield return null;
                }
                UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
                Destroy(gameObject);
            }
        }

        GUIStyle _labelStyle, _rightStyle, _buttonStyle, _fieldStyle, _titleStyle;

        void EnsureStyles()
        {
            if (_labelStyle != null) return;
            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            _rightStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperRight };
            _titleStyle = new GUIStyle(_labelStyle) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            _fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 20 };
        }

        // ------------------------------------------------------------------
        // Menu principal : titre à gauche, l'hôtel de nuit en fond (caméra du menu)
        // ------------------------------------------------------------------

        static readonly Color MenuGold = new(0.93f, 0.76f, 0.38f), MenuText = new(0.95f, 0.91f, 0.84f);
        GUIStyle _menuTitle, _menuSub, _menuItem, _menuSmall, _menuField, _plain;
        Texture2D _menuShade, _fieldBack;
        bool _joinOpen;
        string _codeText = "";

        void EnsureMenuStyles()
        {
            if (_menuTitle != null) return;
            _menuTitle = new GUIStyle(_labelStyle) { fontSize = 104, fontStyle = FontStyle.Bold, wordWrap = false };
            _menuTitle.normal.textColor = MenuGold;
            _menuSub = new GUIStyle(_labelStyle) { fontSize = 22, fontStyle = FontStyle.Italic };
            _menuSub.normal.textColor = new Color(0.85f, 0.75f, 0.6f);
            _menuItem = new GUIStyle(_labelStyle) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            _menuSmall = new GUIStyle(_labelStyle) { fontSize = 18 };
            _menuSmall.normal.textColor = new Color(0.8f, 0.74f, 0.64f);
            _plain = new GUIStyle();

            _fieldBack = new Texture2D(1, 1);
            _fieldBack.SetPixel(0, 0, new Color(0.05f, 0.02f, 0.02f, 0.85f));
            _fieldBack.Apply();
            _menuField = new GUIStyle(GUI.skin.textField) { fontSize = 24, padding = new RectOffset(12, 12, 8, 8) };
            foreach (var state in new[] { _menuField.normal, _menuField.hover, _menuField.focused, _menuField.active })
            {
                state.background = _fieldBack;
                state.textColor = MenuText;
            }

            // Voile sombre à gauche (lisibilité du menu), qui s'efface vers la droite pour laisser voir l'hôtel.
            _menuShade = new Texture2D(256, 1) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++)
            {
                float a = Mathf.Clamp01(1f - x / 255f);
                _menuShade.SetPixel(x, 0, new Color(0.02f, 0.01f, 0.02f, 0.92f * a * a * (3f - 2f * a)));
            }
            _menuShade.Apply();
        }

        static void MenuFill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        /// <summary>Page des crédits (menu principal).</summary>
        void DrawCredits(float w, float h)
        {
            var gold = new Color(0.93f, 0.76f, 0.38f);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            var box = new Rect(w / 2f - 330f, h / 2f - 300f, 660f, 600f);
            GUI.color = new Color(0.16f, 0.04f, 0.05f, 0.97f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = gold;
            foreach (var r in new[] { new Rect(box.x, box.y, box.width, 3f), new Rect(box.x, box.yMax - 3f, box.width, 3f),
                         new Rect(box.x, box.y, 3f, box.height), new Rect(box.xMax - 3f, box.y, 3f, box.height) })
                GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;

            var title = new GUIStyle(_titleStyle) { fontSize = 44 };
            title.normal.textColor = gold;
            var section = new GUIStyle(_titleStyle) { fontSize = 18 };
            section.normal.textColor = new Color(0.8f, 0.65f, 0.4f);
            var names = new GUIStyle(_titleStyle) { fontSize = 28, fontStyle = FontStyle.Normal };
            names.normal.textColor = new Color(0.95f, 0.91f, 0.84f);

            GUI.Label(new Rect(box.x, box.y + 30f, box.width, 56f), "CRÉDITS", title);
            GUI.Label(new Rect(box.x, box.y + 84f, box.width, 30f), "Hôtel de Nuit", section);
            float y = box.y + 140f;
            foreach (var (role, people) in new[] { ("DÉVELOPPEURS", "Antho · Maxime · Jean"), ("DESIGNERS", "Valentin · Zoé"), ("ENTREPRISE", "Team Royale") })
            {
                GUI.Label(new Rect(box.x, y, box.width, 26f), role, section);
                GUI.Label(new Rect(box.x, y + 28f, box.width, 40f), people, names);
                y += 100f;
            }
            if (GUI.Button(new Rect(box.center.x - 110f, box.yMax - 80f, 220f, 48f), "Retour", _buttonStyle)) _showCredits = false;
        }
    }
}
