using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Voice;
using HotelDeNuit.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Interface provisoire du joueur local (OnGUI) : vie, inventaire, chariot, carte,
    /// indicateur de bruit, messages, et menu de la boutique.
    /// Le vrai design viendra plus tard : tout passe par les mêmes données.
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        public bool ShopOpen { get; private set; }

        static readonly List<(string text, float time)> Messages = new();
        static readonly List<(string item, string who, int before, int loss, float time)> Losses = new();

        /// <summary>Un objet fragile s'abîme : bandeau « Vase (Paul) : 120 $ → 105 $  -15 $ » en haut de l'écran.</summary>
        public static void ShowValueLoss(string item, string who, int before, int loss)
        {
            Losses.Add((item, who, before, loss, Time.time));
            if (Losses.Count > 3) Losses.RemoveAt(0);
        }
        const float MessageDuration = 6f;

        PlayerNetwork _player;
        PlayerInteractor _interactor;
        ProximityVoice _voice;
        bool _showHelp = true;
        bool _menuLocked;
        float _departureTime = -100f;

        string _transitionTitle = "", _transitionSubtitle = "";
        AudioSource _uiAudio;

        /// <summary>Départ, ascenseur... : fondu au noir avec un titre (et le son de l'ascenseur).</summary>
        void OnTransition(string title, string subtitle, bool elevator)
        {
            _departureTime = Time.time;
            _transitionTitle = title;
            _transitionSubtitle = subtitle;
            if (!elevator) return;
            if (_uiAudio == null)
            {
                _uiAudio = gameObject.AddComponent<AudioSource>();
                _uiAudio.spatialBlend = 0f;
                _uiAudio.playOnAwake = false;
            }
            _uiAudio.PlayOneShot(ProceduralAudio.Elevator(), 0.9f);
        }
        GUIStyle _label, _center, _big, _small, _button, _startButton;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Messages.Clear();
            Losses.Clear();
            Discovered.Clear();
        }

        void Awake()
        {
            _player = GetComponent<PlayerNetwork>();
            _interactor = GetComponent<PlayerInteractor>();
            _voice = GetComponent<ProximityVoice>();
        }

        void OnEnable()
        {
            GameManager.MessageReceived += AddMessage;
            GameManager.TransitionStarted += OnTransition;
            PlayerNetwork.Notified += AddMessage;
        }

        void OnDisable()
        {
            GameManager.MessageReceived -= AddMessage;
            GameManager.TransitionStarted -= OnTransition;
            PlayerNetwork.Notified -= AddMessage;
        }

        static void AddMessage(string text)
        {
            Messages.Add((text, Time.time));
            if (Messages.Count > 14) Messages.RemoveAt(0);
        }

        /// <summary>Vrai : la fenêtre ouverte est celle du comptoir des améliorations (sinon celle des objets).</summary>
        bool _upgradesWindow;

        /// <summary>Tab maintenu : le panneau des détails (étage, caisse, missions, annonces complètes).</summary>
        bool _details;
        /// <summary>Pour les captures automatiques : affiche le panneau des détails sans la touche.</summary>
        public static bool ForceDetails;

        public void OpenShop()
        {
            ShopOpen = true;
            _upgradesWindow = false;
        }

        public void OpenUpgrades()
        {
            ShopOpen = true;
            _upgradesWindow = true;
        }

        public void CloseShop() => ShopOpen = false;

        bool DuelEnded => _player.InDuel.Value && GameManager.Instance != null && GameManager.Instance.DuelPhase.Value == GameManager.DuelOver;

        static bool InWaitingRoom => GameManager.Instance != null && GameManager.Instance.Phase.Value == GamePhase.Attente;

        void Update()
        {
            UpdateDiscovery();
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.hKey.wasPressedThisFrame && !SettingsPanel.IsOpen && !InWaitingRoom) _showHelp = !_showHelp;
            if (InWaitingRoom && keyboard.tabKey.wasPressedThisFrame) { LobbyMenu.Hidden = !LobbyMenu.Hidden; UiKit.CloseDropdowns(); }
            _details = ForceDetails || !InWaitingRoom && keyboard.tabKey.isPressed && !SettingsPanel.IsOpen && !ReadingPanel.IsOpen && !ShopOpen;

            var gm = GameManager.Instance;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (SettingsPanel.IsOpen) { if (!SettingsPanel.WaitingForKey) SettingsPanel.Close(); }
                else if (ReadingPanel.IsOpen) ReadingPanel.Close();
                else if (ShopOpen) CloseShop();
                else if (InWaitingRoom && DuelEnded) { _player.DuelRpc(false); LobbyMenu.Hidden = false; }
            }
            if (ShopOpen && (gm == null || gm.Phase.Value != GamePhase.Boutique)) CloseShop();

            // Un menu ouvert (salle d'attente, paramètres, boutique) : souris libre et personnage immobile.
            bool menuOpen = ShopOpen || SettingsPanel.IsOpen || ReadingPanel.IsOpen || (InWaitingRoom && (!LobbyMenu.Hidden || DuelEnded));
            if (menuOpen == _menuLocked) return;
            _menuLocked = menuOpen;
            _player.Controller.inputLocked = menuOpen;
            Cursor.lockState = menuOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = menuOpen;
        }

        void EnsureStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 22, richText = true };
            _label.normal.textColor = new Color(0.92f, 0.88f, 0.8f);
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _big = new GUIStyle(_center) { fontSize = 40, fontStyle = FontStyle.Bold };
            _small = new GUIStyle(_label) { fontSize = 17 };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            _startButton = new GUIStyle(GUI.skin.button) { fontSize = 30, fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            if (_player == null || !_player.IsSpawned) return;
            if (World.BasementCinematic.IsPlaying || World.TruckCinematic.IsPlaying || World.PoliceEnding.IsPlaying || World.TheatreVisuals.ShotPlaying) return;
            EnsureStyles();

            // Tout est dessiné sur un écran virtuel de 1080 px de haut.
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;
            const float h = 1080f;

            if (InWaitingRoom)
            {
                if (_player.InDuel.Value && LobbyMenu.Hidden && !DuelEnded)
                {
                    // Duel dans la Rotonde : viseur, santé, armes, annonces des K.O. et tableau des scores.
                    DrawHurtFlash(w, h);
                    GUI.Label(new Rect(w / 2f - 10f, h / 2f - 16f, 20f, 30f), "·", _center);
                    DrawHealth(h);
                    DrawInventory(w, h);
                    DrawMessages(w);
                    DrawDuelScores(w);
                    DuelScreen.DrawGoal(_player, w);
                }
                GUI.matrix = Matrix4x4.identity;
                LobbyMenu.Draw(_player, _voice);
                return;
            }

            if (_player.IsHidden && !_player.IsDead) DrawHidingSlats(w, h);
            DrawHurtFlash(w, h);
            DrawFlash(w, h);
            DrawAlarmAndKnockOut(w, h);
            if (_player.IsDead) DrawDead(w, h);
            else
            {
                if (!_player.IsHidden) GUI.Label(new Rect(w / 2f - 10f, h / 2f - 16f, 20f, 30f), "·", _center);
                if (!string.IsNullOrEmpty(_interactor.CurrentPrompt))
                    GUI.Label(new Rect(w / 2f - 450f, h / 2f + 40f, 900f, 60f), "<b>[E]</b> " + _interactor.CurrentPrompt, _center);
                DrawHealth(h);
                DrawInventory(w, h);
                DrawNoise(w, h);
            }

            bool showMap = DrawMap();
            DrawStatus(showMap ? MapPanel.yMax + 10f : 15f);
            DrawObjectives(w);
            if (_details) DrawDetails(w, h);
            else DrawMessages(w);
            DrawValueLosses(w);
            if (ShopOpen) { if (_upgradesWindow) DrawUpgradeWindow(w, h); else DrawShop(w, h); }
            ReadingPanel.Draw(w, h);
            if (SettingsPanel.IsOpen) SettingsPanel.Draw(w, h, _voice, _label, _small, _big);
            DrawDeparture(w, h);
        }

        /// <summary>Tableau des duellistes (en haut à droite) : nom, K.O. infligés, santé.</summary>
        void DrawDuelScores(float w)
        {
            var duellists = PlayerNetwork.All.Values.Where(p => p.IsSpawned && p.InDuel.Value).OrderByDescending(p => p.DuelWins.Value).ToList();
            var box = new Rect(w - 330f, 20f, 310f, 44f + duellists.Count * 30f);
            UiKit.Panel(box, new Color(0.06f, 0.04f, 0.03f, 0.85f), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.4f), 8, 1);
            GUI.Label(new Rect(box.x + 14f, box.y + 8f, box.width - 28f, 28f), UiKit.Spaced("Duel"), UiKit.Label(18, UiKit.Gold, TextAnchor.MiddleLeft, true));
            for (int i = 0; i < duellists.Count; i++)
            {
                var p = duellists[i];
                var row = new Rect(box.x + 14f, box.y + 40f + i * 30f, box.width - 28f, 28f);
                var color = p == _player ? new Color(1f, 0.92f, 0.7f) : UiKit.Text;
                UiKit.Fill(new Rect(row.x, row.y + 8f, 5f, 14f), PlayerNetwork.SuitColors[Mathf.Clamp(p.ColorIndex.Value, 0, 4)]);
                GUI.Label(new Rect(row.x + 13f, row.y, row.width - 130f, row.height), p.DisplayName, UiKit.Label(17, color, TextAnchor.MiddleLeft));
                GUI.Label(row, $"{p.DuelWins.Value}/{GameManager.DuelGoal} K.O.   ·   {p.Health.Value} PV", UiKit.Label(16, color, TextAnchor.MiddleRight));
            }
        }

        /// <summary>Clés et fusibles en poche.</summary>
        string ExtrasText(GameManager gm)
        {
            var inv = _player.Inventory;
            string text = "";
            if (inv.Keys.Value > 0) text += $"\nClés : <b>{inv.Keys.Value}</b>";
            if (inv.Fuses.Value > 0) text += $"\nFusibles : <b>{inv.Fuses.Value}</b>";
            if (inv.LaundryKeys.Value > 0) text += "\n<color=#FF7A5A>Clé de la lingerie</color>";
            // Pas d'indice sur les coupures ni sur les monstres : le joueur doit se débrouiller.
            return text;
        }
        /// <summary>Séquence de départ : fondu au noir, titre, puis l'image revient à la boutique.</summary>
        void DrawDeparture(float w, float h)
        {
            float t = Time.time - _departureTime;
            float hold = GameManager.DepartureDuration;
            if (t < 0f || t > hold + 1.4f) return;
            float alpha = t < hold ? Mathf.Clamp01((t - 0.6f) / (hold - 0.9f)) : 1f - (t - hold) / 1.4f;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.82f, 0.4f, alpha);
            GUI.Label(new Rect(0f, h / 2f - 60f, w, 60f), _transitionTitle, _big);
            GUI.color = new Color(0.92f, 0.88f, 0.8f, alpha);
            GUI.Label(new Rect(0f, h / 2f, w, 40f), _transitionSubtitle, _center);
            GUI.color = Color.white;
        }

        // ------------------------------------------------------------------
        // Carte : noire au départ, les pièces apparaissent quand un joueur y entre.
        // ------------------------------------------------------------------

        static readonly HashSet<int> Discovered = new();
        static readonly Rect MapPanel = new(15f, 15f, MiniMap.Size, MiniMap.Size);
        GUIStyle _objectiveTitle, _objectiveSmall, _objectiveLeft;
        GUIStyle _hint;
        int _missionSig;
        float _missionShownAt = -100f;

        void UpdateDiscovery()
        {
            var layout = LevelLayout.Instance;
            if (layout == null || layout.rooms == null) return;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead) continue;
                int room = layout.RoomAt(p.transform.position);
                if (room >= 0) Discovered.Add(layout.levelNumber * 1000 + room);
            }
        }

        bool DrawMap()
        {
            var gm = GameManager.Instance;
            var layout = LevelLayout.Instance;
            if (gm == null || layout == null || layout.rooms == null || gm.Phase.Value == GamePhase.Boutique) return false;

            MiniMap.Draw(MapPanel, _player, layout, Discovered);
            return true;
        }

        void DrawHidingSlats(float w, float h)
        {
            // On regarde dehors entre les lattes de l'armoire.
            GUI.color = Color.black;
            for (float y = 0f; y < h; y += 70f)
                GUI.DrawTexture(new Rect(0f, y, w, 52f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static Texture2D _vignette, _band;

        static float _flashAt = -10f, _flashDuration = 0.5f;
        static Color _flashColor = Color.white;

        /// <summary>Flash plein écran pour le joueur local (le Maître de Cérémonie qui le touche : blanc, 0,5 s).</summary>
        public static void Flash(Color color, float duration)
        {
            _flashColor = color;
            _flashDuration = Mathf.Max(0.05f, duration);
            _flashAt = Time.time;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetFlash() => _flashAt = -10f;

        void DrawFlash(float w, float h)
        {
            float t = Time.time - _flashAt;
            if (t < 0f || t > _flashDuration) return;
            var c = _flashColor;
            c.a = 1f - Mathf.Pow(t / _flashDuration, 2f);
            GUI.color = c;
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        /// <summary>
        /// Touché : vignette rouge sur les bords (0,6 → 0 en 0,5 s) et bande rouge plus forte
        /// du côté d'où vient le coup.
        /// </summary>
        void DrawHurtFlash(float w, float h)
        {
            float t = Time.time - _player.LastHurtTime;
            if (t > 0.5f || t < 0f) return;
            float k = 1f - t / 0.5f;
            if (_vignette == null) _vignette = MakeVignette();
            if (_band == null) _band = MakeBand();
            GUI.color = new Color(0.75f, 0.02f, 0.02f, 0.6f * k);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _vignette);

            // Côté du coup, vu depuis la caméra : gauche, droite, devant (haut) ou derrière (bas).
            var cam = _player.cameraRoot;
            var to = _player.LastHurtFrom - cam.position;
            float side = Vector3.Dot(to, cam.right), front = Vector3.Dot(to, Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized);
            GUI.color = new Color(0.85f, 0.02f, 0.02f, 0.85f * k);
            float band = w * 0.16f;
            var m = GUI.matrix;
            if (Mathf.Abs(side) >= Mathf.Abs(front))
            {
                if (side < 0f) GUI.DrawTexture(new Rect(0f, 0f, band, h), _band);
                else GUIUtility.RotateAroundPivot(180f, new Vector2(w / 2f, h / 2f));
                if (side >= 0f) GUI.DrawTexture(new Rect(0f, 0f, band, h), _band);
            }
            else
            {
                GUIUtility.RotateAroundPivot(front > 0f ? 90f : -90f, new Vector2(w / 2f, h / 2f));
                GUI.DrawTexture(new Rect(w / 2f - h / 2f, h / 2f - w / 2f, band * 0.8f, w), _band);
            }
            GUI.matrix = m;
            GUI.color = Color.white;
        }

        static Texture2D MakeVignette()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, d))));
            }
            tex.Apply();
            return tex;
        }

        static Texture2D MakeBand()
        {
            const int s = 64;
            var tex = new Texture2D(s, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < s; x++) tex.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Pow(1f - x / (s - 1f), 1.6f)));
            tex.Apply();
            return tex;
        }

        void DrawDead(float w, float h)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.35f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, h / 2f - 120f, w, 60f), "TU ES MORT", _big);
            var target = _player.SpectateTarget;
            string text = target != null
                ? $"Tu regardes {target.DisplayName} (clic pour changer). Seuls les morts t'entendent."
                : "Plus personne en vie...";
            GUI.Label(new Rect(0f, h / 2f - 60f, w, 40f), text, _center);
            GUI.Label(new Rect(0f, h / 2f - 25f, w, 40f), "Tu reviendras à la vie à la boutique.", _center);
        }

        void DrawStatus(float top)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            string phase = gm.Phase.Value switch
            {
                GamePhase.Attente => "Salle d'attente",
                GamePhase.Lobby => "Au spawn",
                GamePhase.Exploration => "Fouille en cours",
                _ => "Boutique",
            };
            var cart = Cart.Instance;
            string cartText = cart != null ? $"{cart.TotalValue} $ · {cart.TotalWeight:0}/{cart.maxWeight:0} kg" : "-";
            // Le détail (étage, caisse, chariot) est dans le panneau Tab ; ici, seulement ce qu'on a en poche.
            string text = ExtrasText(gm).TrimStart('\n').Replace("\n", "   ");
            if (text.Length > 0) GUI.Label(new Rect(20f, top, 600f, 30f), text, _small);
        }

        /// <summary>En haut à droite : le carré jaune des bouts de carte (ramenés au spawn) et les missions.</summary>
        GUIStyle _nextStep;

        void DrawObjectives(float w)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            // Level 5 : pas de bouts de carte ni de missions habituelles (son propre objectif : les Graines de Lune).
            if (Etage5.Etage5Game.Instance != null) return;
            _objectiveTitle ??= new GUIStyle(_center) { fontSize = 34, fontStyle = FontStyle.Bold };
            _objectiveTitle.normal.textColor = new Color(0.12f, 0.08f, 0.02f);
            _objectiveSmall ??= new GUIStyle(_center) { fontSize = 15 };
            _objectiveSmall.normal.textColor = new Color(0.12f, 0.08f, 0.02f);
            if (gm.TheatreActive)
            {
                // Level 10 : pas de bouts de carte, le carré suit le piège à fantôme.
                var trap = new Rect(w - 300f, 15f, 280f, 196f);
                GUI.color = new Color(1f, 0.82f, 0.15f, 0.95f);
                GUI.DrawTexture(trap, Texture2D.whiteTexture);
                GUI.color = Color.white;
                _objectiveLeft ??= new GUIStyle(_objectiveSmall) { alignment = TextAnchor.MiddleLeft, fontSize = 17, richText = true, wordWrap = false };
                _objectiveLeft.normal.textColor = _objectiveSmall.normal.textColor;
                GUI.Label(new Rect(trap.x, trap.y + 6f, trap.width, 24f), "<b>LE PIÈGE</b>", _objectiveSmall);
                string Line(bool done, string text) => (done ? "<b>✓</b>  " : "•  ") + (done ? "<color=#6b5000>" + text + "</color>" : text);
                var lines = new[]
                {
                    Line(gm.RopeTied, "Ficelle tendue"),
                    Line(gm.BananasPlaced.Value, "Peaux de banane"),
                    Line(gm.CageUp.Value || gm.GhostCaptured.Value, "Cage hissée (treuil)"),
                    Line(gm.GhostCaptured.Value, "Fantôme en cage (levier)"),
                    Line(gm.PoliceCalled.Value, "Police appelée (téléphone)"),
                };
                for (int i = 0; i < lines.Length; i++)
                    GUI.Label(new Rect(trap.x + 16f, trap.y + 34f + i * 31f, trap.width - 20f, 30f), lines[i], _objectiveLeft);
                var next = gm.TheatreNextStep(_player.OwnerClientId);
                if (next.HasValue)
                {
                    _nextStep ??= new GUIStyle(_small) { fontSize = 16, alignment = TextAnchor.UpperRight, wordWrap = true, richText = true };
                    GUI.Label(new Rect(trap.x - 120f, trap.yMax + 6f, trap.width + 120f, 44f), "<b>Prochaine étape :</b> " + next.Value.text, _nextStep);
                }
                return;
            }

            var square = new Rect(w - 190f, 15f, 170f, 110f);
            GUI.color = new Color(1f, 0.82f, 0.15f, 0.95f);
            GUI.DrawTexture(square, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(square.x, square.y + 6f, square.width, 24f), "CARTE", _objectiveSmall);
            GUI.Label(new Rect(square.x, square.y + 28f, square.width, 50f), $"{gm.MapPieces.Value}/{gm.MapPiecesRequired}", _objectiveTitle);
            int onMe = _player.Inventory.MapPieces.Value;
            GUI.Label(new Rect(square.x, square.y + 78f, square.width, 26f),
                onMe > 0 ? $"+{onMe} sur toi : va au spawn !" : "ramenés au spawn", _objectiveSmall);

            GUI.color = new Color(1f, 1f, 1f, 0.45f);
            GUI.Label(new Rect(square.x - 60f, square.yMax + 2f, square.width + 60f, 22f), "Tab : détails", _hint ??= new GUIStyle(_small) { fontSize = 14, alignment = TextAnchor.UpperRight });
            GUI.color = Color.white;
            // Les missions ne s'affichent que quelques secondes quand elles changent (sinon : Tab).
            int sig = 0;
            foreach (var mi in gm.Missions) sig = sig * 31 + (int)mi.status + 7;
            if (sig != _missionSig) { _missionSig = sig; _missionShownAt = Time.time; }
            if (gm.Missions.Count == 0 || _details || Time.time - _missionShownAt > 7f) return;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((7f - (Time.time - _missionShownAt)) / 1f));
            float y = square.yMax + 26f;
            var panel = new Rect(w - 470f, y, 450f, 36f + gm.Missions.Count * 30f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 12f, y + 4f, panel.width, 28f), "<b>MISSIONS</b>", _small);
            for (int i = 0; i < gm.Missions.Count; i++)
                GUI.Label(new Rect(panel.x + 12f, y + 32f + i * 30f, panel.width - 20f, 30f), MissionLine(gm.Missions[i]), _small);
            GUI.color = Color.white;
        }

        GUIStyle _lossItem, _lossValue, _lossMinus;

        void DrawValueLosses(float w)
        {
            const float duration = 3.2f;
            _lossItem ??= new GUIStyle(_center) { fontSize = 22, alignment = TextAnchor.MiddleLeft };
            _lossValue ??= new GUIStyle(_center) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            _lossMinus ??= new GUIStyle(_center) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            int visible = 0;
            foreach (var m in Messages) if (Time.time - m.time < MessageDuration) visible++;
            float y = 30f + Mathf.Min(visible, MaxOnScreen) * 46f;
            for (int i = Losses.Count - 1; i >= 0; i--)
            {
                var l = Losses[i];
                float age = Time.time - l.time;
                if (age > duration) continue;
                float alpha = Mathf.Clamp01((duration - age) / 0.6f);
                // Petite secousse au moment de la chute, puis la valeur descend en 0,8 s.
                float shake = age < 0.35f ? Mathf.Sin(age * 90f) * (0.35f - age) * 18f : 0f;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - 0.15f) / 0.8f));
                int shown = Mathf.RoundToInt(Mathf.Lerp(l.before, l.before - l.loss, k));
                var box = new Rect(w / 2f - 260f + shake, y, 520f, 74f);
                GUI.color = new Color(0f, 0f, 0f, 0.72f * alpha);
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = new Color(0.85f, 0.15f, 0.12f, alpha);
                GUI.DrawTexture(new Rect(box.x, box.y, 5f, box.height), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, 0.9f * alpha);
                GUI.Label(new Rect(box.x + 20f, box.y + 4f, 300f, 30f), $"{l.item} est tombé", _lossItem);
                GUI.color = new Color(1f, 1f, 1f, 0.55f * alpha);
                GUI.Label(new Rect(box.x + 20f, box.y + 36f, 300f, 30f), l.who, _lossItem);
                GUI.color = new Color(1f, 0.92f, 0.8f, alpha);
                GUI.Label(new Rect(box.x + 250f, box.y + 6f, 120f, 62f), shown + " $", _lossValue);
                float pop = 1f + Mathf.Max(0f, 0.4f - age) * 1.2f;
                var minus = new Rect(box.x + 385f, box.y + 6f, 130f, 62f);
                var saved = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), minus.center);
                GUI.color = new Color(1f, 0.22f, 0.18f, alpha);
                GUI.Label(minus, "-" + l.loss + " $", _lossMinus);
                GUI.matrix = saved;
                y += 82f;
            }
            GUI.color = Color.white;
        }

        /// <summary>
        /// Annonces : au plus deux à l'écran, réduites à leur première phrase, dans une bande sombre discrète.
        /// Le texte complet reste lisible dans le panneau des détails (Tab maintenu).
        /// </summary>
        void DrawMessages(float w)
        {
            _message ??= new GUIStyle(_center) { fontSize = 20, wordWrap = false, clipping = TextClipping.Clip };
            float y = 22f;
            int shown = 0;
            for (int i = Messages.Count - 1; i >= 0 && shown < MaxOnScreen; i--)
            {
                float age = Time.time - Messages[i].time;
                if (age > MessageDuration) continue;
                string text = Short(Messages[i].text);
                float alpha = Mathf.Clamp01((MessageDuration - age) / 1.2f) * Mathf.Clamp01(age / 0.15f);
                float width = Mathf.Min(1100f, _message.CalcSize(new GUIContent(text)).x + 48f);
                var pill = new Rect(w / 2f - width / 2f, y, width, 40f);
                GUI.color = new Color(0f, 0f, 0f, 0.55f * alpha);
                GUI.DrawTexture(pill, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, alpha * (shown == 0 ? 1f : 0.7f));
                GUI.Label(pill, text, _message);
                y += 46f;
                shown++;
            }
            GUI.color = Color.white;
        }

        const int MaxOnScreen = 2;
        GUIStyle _message;

        /// <summary>La première phrase d'une annonce (le reste est dans les détails, touche Tab).</summary>
        static string Short(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= 70) return text;
            for (int i = 25; i < text.Length - 1; i++)
            {
                char c = text[i];
                if ((c == '.' || c == '!' || c == '?') && text[i + 1] == ' ')
                {
                    // Ne pas couper sur des points de suspension au milieu (« ... ») : on prend la fin du groupe.
                    int end = i;
                    while (end + 1 < text.Length && text[end + 1] == '.') end++;
                    return text.Substring(0, end + 1);
                }
            }
            return text.Length > 110 ? text.Substring(0, 105).TrimEnd() + "…" : text;
        }

        /// <summary>Tab maintenu : l'étage, la caisse, le chariot, les missions et les dernières annonces en entier.</summary>
        void DrawDetails(float w, float h)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var panel = new Rect(w / 2f - 430f, 150f, 860f, 640f);
            GUI.color = new Color(0.04f, 0.03f, 0.03f, 0.88f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = new Color(0.93f, 0.76f, 0.38f, 0.9f);
            GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 3f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float x = panel.x + 30f, y = panel.y + 20f;
            string phase = gm.Phase.Value switch
            {
                GamePhase.Lobby => "Au spawn",
                GamePhase.Exploration => "Fouille en cours",
                _ => "Boutique",
            };
            var cart = Cart.Instance;
            string cartText = cart != null ? $"{cart.TotalValue} $ · {cart.TotalWeight:0}/{cart.maxWeight:0} kg" : "-";
            GUI.Label(new Rect(x, y, panel.width - 60f, 34f), $"<b>Étage {gm.Level.Value}</b> · {phase}", _label);
            y += 36f;
            GUI.Label(new Rect(x, y, panel.width - 60f, 30f), $"Caisse commune : <b>{gm.Money.Value} $</b>      Chariot : {cartText}", _small);
            y += 40f;
            if (gm.Missions.Count > 0 && Etage5.Etage5Game.Instance == null)
            {
                GUI.Label(new Rect(x, y, 400f, 28f), "<b>MISSIONS</b>", _small);
                y += 30f;
                for (int i = 0; i < gm.Missions.Count; i++)
                {
                    GUI.Label(new Rect(x, y, panel.width - 60f, 28f), MissionLine(gm.Missions[i]), _small);
                    y += 28f;
                }
                y += 14f;
            }
            GUI.Label(new Rect(x, y, 400f, 28f), "<b>DERNIÈRES ANNONCES</b>", _small);
            y += 30f;
            _logStyle ??= new GUIStyle(_small) { wordWrap = true };
            for (int i = Messages.Count - 1; i >= 0 && y < panel.yMax - 40f; i--)
            {
                var content = new GUIContent(Messages[i].text);
                float lh = _logStyle.CalcHeight(content, panel.width - 60f);
                GUI.color = new Color(1f, 1f, 1f, i == Messages.Count - 1 ? 1f : 0.7f);
                GUI.Label(new Rect(x, y, panel.width - 60f, lh), content, _logStyle);
                y += lh + 6f;
            }
            GUI.color = Color.white;
        }

        GUIStyle _logStyle;

        static string MissionLine(Mission m)
        {
            string mark = m.status switch
            {
                MissionStatus.Reussie => "<color=#7CFC7C>[OK]</color>",
                MissionStatus.Ratee => "<color=#FF6B5B>[RATÉ]</color>",
                _ => "<color=#FFD24A>[...]</color>",
            };
            return $"{mark} {MissionText.Describe(m)} <color=#FFD24A>+{m.reward} $</color>";
        }

        float _ghostHealth = 1f, _ghostHold;

        void DrawHealth(float h)
        {
            const float width = 260f;
            float pct = _player.Health.Value / (float)_player.MaxHealth;
            // La part perdue reste affichée en clair un instant, puis se vide.
            if (pct >= _ghostHealth) { _ghostHealth = pct; _ghostHold = 0f; }
            else if (Time.time - _player.LastHurtTime < 0.5f) _ghostHold = Time.time;
            else if (Time.time - _ghostHold > 0.5f) _ghostHealth = Mathf.MoveTowards(_ghostHealth, pct, Time.deltaTime * 0.6f);
            var back = new Rect(20f, h - 120f, width, 18f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(back, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.78f, 0.72f);
            GUI.DrawTexture(new Rect(back.x + 2f, back.y + 2f, (width - 4f) * _ghostHealth, 14f), Texture2D.whiteTexture);
            GUI.color = new Color(0.75f, 0.15f, 0.15f);
            GUI.DrawTexture(new Rect(back.x + 2f, back.y + 2f, (width - 4f) * pct, 14f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // Endurance : se vide en courant, remonte au repos.
            var c = _player.Controller;
            var staminaBack = new Rect(20f, h - 96f, width, 12f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(staminaBack, Texture2D.whiteTexture);
            GUI.color = c.Exhausted ? new Color(0.8f, 0.35f, 0.2f) : new Color(0.55f, 0.8f, 0.35f);
            GUI.DrawTexture(new Rect(staminaBack.x + 2f, staminaBack.y + 2f, (width - 4f) * c.Stamina, 8f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawInventory(float w, float h)
        {
            var inv = _player.Inventory;
            const float slot = 130f, gap = 10f;
            float x0 = w / 2f - (PlayerInventory.SlotCount * slot + (PlayerInventory.SlotCount - 1) * gap) / 2f;
            for (int i = 0; i < PlayerInventory.SlotCount; i++)
            {
                var r = new Rect(x0 + i * (slot + gap), h - 110f, slot, 70f);
                bool selected = inv.Selected.Value == i;
                GUI.color = selected ? new Color(0.9f, 0.75f, 0.4f, 0.8f) : new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                var item = inv.GetSlot(i);
                var icon = ShopIcons.For(item);
                if (icon != null) GUI.DrawTexture(new Rect(r.x + 6f, r.y + 5f, 60f, 60f), icon);
                string name = item == ItemType.Aucun ? "-" : ItemCatalog.Name(item);
                if (item == ItemType.Baton) name += $" ({inv.BatHitsLeft.Value})";
                // Le nom seulement pour la case tenue en main ; les autres : l'icône et le numéro.
                string label = selected || icon == null ? $"<size=15>{i + 1}</size>\n<size=17>{name}</size>" : $"<size=15>{i + 1}</size>";
                GUI.Label(icon != null ? new Rect(r.x + 60f, r.y, r.width - 62f, r.height) : r, label, _center);
            }

            if (inv.IsCarrying)
            {
                var def = LootCatalog.Get(inv.CarriedLoot.Value);
                GUI.Label(new Rect(w / 2f - 400f, h - 160f, 800f, 40f),
                    $"Dans les mains : <b>{def.name}</b> ({inv.CarriedValue.Value} $)", _center);
            }
        }

        float _noiseShown;

        void DrawNoise(float w, float h)
        {
            // Indicateur discret : le joueur voit quand il fait du bruit (c'est plus juste).
            float age = Time.time - _player.LastNoiseTime;
            float level = age < 0.6f ? _player.LastNoiseLoudness * (1f - age / 0.6f) : 0f;
            // Monte tout de suite, redescend en douceur (les barres ne clignotent pas à chaque pas).
            if (Event.current.type == EventType.Repaint)
                _noiseShown = Mathf.Max(level, _noiseShown - Time.deltaTime * 1.2f);
            NoiseMeter.Draw(new Rect(w - 250f, h - 150f, NoiseMeter.Width, NoiseMeter.Height), _noiseShown);

            if (_voice == null) return;
            string voice;
            if (!_voice.MicAvailable) voice = "Pas de micro";
            else if (_voice.IsTalkie) voice = "<color=#7fd0ff>TALKIE</color>";
            else if (_voice.IsTransmitting) voice = "<color=#ffd27f>Tu parles</color>";
            else return; // rien à signaler : pas de texte permanent
            GUI.Label(new Rect(w - 260f, h - 85f, 240f, 40f), voice, _small);
        }

        void DrawHelp(float w, float h)
        {
            GUI.Label(new Rect(20f, h - 200f, w - 40f, 30f),
                "ZQSD bouger · Maj courir · C accroupi (silencieux) · E utiliser · G lâcher · 1-4 équipement · Clic attaquer · " +
                KeyBindings.KeyName(GameAction.Lampe) + " lampe · V parler · P mode micro · T talkie · H cacher l'aide", _small);
        }

        // ------------------------------------------------------------------
        // Boutique : grand comptoir d'hôtel, une carte par objet
        // ------------------------------------------------------------------

        static readonly Color ShopGold = new(0.93f, 0.76f, 0.38f), ShopGoldDark = new(0.55f, 0.42f, 0.18f),
            ShopRed = new(0.32f, 0.05f, 0.07f), ShopCard = new(0.09f, 0.06f, 0.06f), ShopText = new(0.94f, 0.9f, 0.82f);
        GUIStyle _shopTitle, _shopSub, _cardName, _cardTag, _cardDesc, _cardPrice, _shopButton, _plain;
        Texture2D _shopGradient;
        float _boughtTime = -10f;
        ShopOffer _boughtOffer;

        void EnsureShopStyles()
        {
            if (_shopTitle != null) return;
            _shopTitle = new GUIStyle(_center) { fontSize = 46, fontStyle = FontStyle.Bold };
            _shopTitle.normal.textColor = ShopGold;
            _shopSub = new GUIStyle(_center) { fontSize = 18, fontStyle = FontStyle.Italic };
            _shopSub.normal.textColor = new Color(0.8f, 0.7f, 0.55f);
            _cardName = new GUIStyle(_center) { fontSize = 23, fontStyle = FontStyle.Bold };
            _cardName.normal.textColor = ShopText;
            _cardTag = new GUIStyle(_center) { fontSize = 13, fontStyle = FontStyle.Bold };
            _cardTag.normal.textColor = ShopGold;
            _cardDesc = new GUIStyle(_center) { fontSize = 16, alignment = TextAnchor.UpperCenter };
            _cardDesc.normal.textColor = new Color(0.78f, 0.74f, 0.68f);
            _cardPrice = new GUIStyle(_center) { fontSize = 30, fontStyle = FontStyle.Bold };
            _cardPrice.normal.textColor = ShopGold;
            _shopButton = new GUIStyle(_center) { fontSize = 19, fontStyle = FontStyle.Bold };
            _plain = new GUIStyle(); // zone cliquable invisible

            // Fond du comptoir : bordeaux profond, plus clair en haut.
            _shopGradient = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                _shopGradient.SetPixel(0, y, Color.Lerp(new Color(0.07f, 0.02f, 0.03f, 0.97f), new Color(0.22f, 0.05f, 0.06f, 0.97f), y / 63f));
            _shopGradient.Apply();
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Frame(Rect r, Color c, float t)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c);
            Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Fill(new Rect(r.x, r.y, t, r.height), c);
            Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        static string OfferTag(ShopOffer offer) => offer switch
        {
            ShopOffer.LampeTorche => "ÉCLAIRAGE",
            ShopOffer.Piles => "CONSOMMABLE",
            ShopOffer.TalkieWalkie => "RADIO",
            ShopOffer.PiedDeBiche => "OUTIL",
            _ => "ARME",
        };

        /// <summary>Pourquoi on ne peut pas acheter (null = on peut).</summary>
        string BlockReason(GameManager gm, ShopOffer offer)
        {
            var inv = _player.Inventory;
            if (offer == ShopOffer.Piles && !inv.Has(ItemType.LampeTorche)) return "Sans lampe";
            if (ItemCatalog.OnePerPlayer(ItemCatalog.OfferItem(offer)) && inv.Has(ItemCatalog.OfferItem(offer))) return "Déjà le tien";
            if (offer != ShopOffer.Piles)
            {
                bool free = false;
                for (int i = 0; i < PlayerInventory.SlotCount; i++) free |= inv.GetSlot(i) == ItemType.Aucun;
                if (!free) return "Inventaire plein";
            }
            if (gm.Money.Value < ItemCatalog.Price(offer)) return "Trop cher";
            return null;
        }

        /// <summary>
        /// Rangée « AMÉLIORATIONS » : visible dès le Level 1, mais sous cadenas tant que l'étage 3 n'est pas réussi.
        /// Endurance (3 niveaux), boisson de vie (+25, 4 fois), plan agrandi (2 chambres en plus).
        /// </summary>
        void DrawUpgrades(GameManager gm, Rect box, float top, Vector2 mouse)
        {
            bool unlocked = gm.UpgradesUnlocked;
            GUI.Label(new Rect(box.x + 40f, top, 400f, 26f), "AMÉLIORATIONS DE L'ÉQUIPE", _cardTag);
            Fill(new Rect(box.x + 40f, top + 26f, box.width - 80f, 1f), ShopGoldDark);
            const float cardW = 386f, cardH = 170f, gap = 21f;
            float x0 = box.x + 40f, y = top + 38f;
            var upgrades = Upgrades.All;
            for (int i = 0; i < upgrades.Length; i++)
            {
                var u = upgrades[i];
                var card = new Rect(x0 + i * (cardW + gap), y, cardW, cardH);
                int level = gm.UpgradeLevel(u), max = Upgrades.MaxLevel(u);
                bool maxed = level >= max;
                int price = Upgrades.Price(u, level);
                bool hover = unlocked && card.Contains(mouse);
                Fill(card, ShopCard);
                Fill(new Rect(card.x, card.y, 5f, card.height), hover ? ShopGold : ShopGoldDark);
                Frame(card, hover ? ShopGold : new Color(0.35f, 0.26f, 0.12f), hover ? 2f : 1f);

                // Icône, nom, description, niveaux.
                var icon = new Rect(card.x + 16f, card.y + 20f, 96f, 96f);
                GUI.color = new Color(ShopGold.r, ShopGold.g, ShopGold.b, 0.25f);
                GUI.DrawTexture(new Rect(icon.x - 20f, icon.y - 20f, 136f, 136f), ShopIcons.Radial());
                GUI.color = Color.white;
                GUI.DrawTexture(icon, ShopIcons.For(u));
                var nameStyle = new GUIStyle(_cardName) { alignment = TextAnchor.UpperLeft };
                GUI.Label(new Rect(card.x + 124f, card.y + 14f, cardW - 134f, 30f), Upgrades.Name(u), nameStyle);
                var descStyle = new GUIStyle(_cardDesc) { alignment = TextAnchor.UpperLeft, fontSize = 15 };
                GUI.Label(new Rect(card.x + 124f, card.y + 46f, cardW - 136f, 66f), Upgrades.Description(u), descStyle);
                for (int k = 0; k < max; k++)
                {
                    var pip = new Rect(card.x + 124f + k * 22f, card.y + 116f, 16f, 8f);
                    Fill(pip, k < level ? ShopGold : new Color(0.3f, 0.22f, 0.15f));
                }

                // Bouton : prix ou « Acheté ».
                var button = new Rect(card.x + 16f, card.yMax - 44f, 96f, 32f);
                bool affordable = gm.Money.Value >= price;
                bool canBuy = unlocked && !maxed && affordable;
                bool over = canBuy && button.Contains(mouse);
                Fill(button, canBuy ? (over ? ShopGold : ShopRed) : new Color(0.18f, 0.12f, 0.12f));
                _shopButton.normal.textColor = over ? new Color(0.12f, 0.05f, 0.03f) : canBuy ? ShopText : new Color(0.85f, 0.45f, 0.38f);
                var small = new GUIStyle(_shopButton) { fontSize = 15 };
                GUI.Label(button, maxed ? "ACHETÉ" : $"{price} $", small);
                if (canBuy && GUI.Button(button, GUIContent.none, _plain)) gm.BuyUpgradeRpc(u);

                // Cadenas tant que l'étage 3 n'est pas réussi.
                if (!unlocked)
                {
                    Fill(card, new Color(0.03f, 0.01f, 0.01f, 0.78f));
                    GUI.DrawTexture(new Rect(card.center.x - 34f, card.y + 22f, 68f, 68f), ShopIcons.Padlock());
                    var lockStyle = new GUIStyle(_cardDesc) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
                    lockStyle.normal.textColor = ShopGold;
                    GUI.Label(new Rect(card.x, card.y + 98f, cardW, 50f), $"Réussis l'étage {Upgrades.UnlockFloor} pour débloquer", lockStyle);
                }
            }
        }
        /// <summary>Fenêtre du comptoir des améliorations (même style que la boutique).</summary>
        void DrawUpgradeWindow(float w, float h)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            EnsureShopStyles();
            var mouse = Event.current.mousePosition;
            Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.55f));
            var box = new Rect(w / 2f - 640f, h / 2f - 250f, 1280f, 500f);
            GUI.DrawTexture(box, _shopGradient);
            Frame(box, ShopGold, 3f);
            Frame(new Rect(box.x + 9f, box.y + 9f, box.width - 18f, box.height - 18f), ShopGoldDark, 1f);
            GUI.Label(new Rect(box.x, box.y + 22f, box.width, 56f), "COMPTOIR DES AMÉLIORATIONS", _shopTitle);
            GUI.Label(new Rect(box.x, box.y + 76f, box.width, 26f), "Pour toute l'équipe · payées avec la caisse commune", _shopSub);
            var purse = new Rect(box.xMax - 290f, box.y + 30f, 250f, 52f);
            Fill(purse, new Color(0f, 0f, 0f, 0.45f));
            Frame(purse, ShopGold, 2f);
            GUI.Label(purse, $"<size=14>CAISSE</size>  <b><size=28>{gm.Money.Value} $</size></b>", _cardTag);

            DrawUpgrades(gm, box, box.y + 130f, mouse);

            var close = new Rect(box.center.x - 105f, box.yMax - 70f, 210f, 48f);
            bool overClose = close.Contains(mouse);
            Fill(close, overClose ? new Color(0.35f, 0.08f, 0.09f) : new Color(0f, 0f, 0f, 0.4f));
            Frame(close, ShopGold, 1.5f);
            _shopButton.normal.textColor = ShopText;
            GUI.Label(close, "FERMER  <size=14>(Échap)</size>", _shopButton);
            if (GUI.Button(close, GUIContent.none, _plain)) CloseShop();
        }
        /// <summary>
        /// Level 4 : bords rouges qui pulsent pendant l'alarme générale ; écran noir « assommé » après un garde
        /// (on rouvre les yeux au spawn).
        /// </summary>
        void DrawAlarmAndKnockOut(float w, float h)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Alarm.Value && !_player.IsDead)
            {
                float pulse = 0.25f + 0.25f * Mathf.Sin(Time.time * 7f);
                var red = new Color(0.9f, 0.05f, 0.03f, pulse);
                Fill(new Rect(0f, 0f, w, 18f), red);
                Fill(new Rect(0f, h - 18f, w, 18f), red);
                Fill(new Rect(0f, 0f, 18f, h), red);
                Fill(new Rect(w - 18f, 0f, 18f, h), red);
            }
            float left = _player.KnockedOutUntil - Time.time;
            if (left <= 0f) return;
            // Noir complet, puis les yeux se rouvrent pendant la dernière seconde.
            float alpha = Mathf.Clamp01(left / 1f);
            Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, alpha));
            if (left > 1f)
            {
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left - 1f));
                GUI.Label(new Rect(0f, h / 2f - 40f, w, 80f), "<size=44><b>ASSOMMÉ</b></size>\n<size=20>Tu te réveilles près de l'ascenseur, les mains vides...</size>", _center);
                GUI.color = old;
            }
        }

        void DrawShop(float w, float h)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            EnsureShopStyles();
            var mouse = Event.current.mousePosition;

            // Fond assombri + panneau.
            Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.55f));
            var box = new Rect(w / 2f - 640f, h / 2f - 430f, 1280f, 860f);
            GUI.DrawTexture(box, _shopGradient);
            Frame(box, ShopGold, 3f);
            Frame(new Rect(box.x + 9f, box.y + 9f, box.width - 18f, box.height - 18f), ShopGoldDark, 1f);
            foreach (var corner in new[] { new Vector2(box.x + 4f, box.y + 4f), new Vector2(box.xMax - 18f, box.y + 4f), new Vector2(box.x + 4f, box.yMax - 18f), new Vector2(box.xMax - 18f, box.yMax - 18f) })
                Fill(new Rect(corner.x, corner.y, 14f, 14f), ShopGold);

            // En-tête : titre, sous-titre, caisse commune.
            GUI.Label(new Rect(box.x, box.y + 22f, box.width, 56f), "BOUTIQUE DE L'HÔTEL", _shopTitle);
            GUI.Label(new Rect(box.x, box.y + 76f, box.width, 26f), "Fournitures pour le personnel de nuit · payées avec la caisse commune", _shopSub);
            Fill(new Rect(box.x + box.width / 2f - 260f, box.y + 112f, 520f, 1f), ShopGoldDark);
            var purse = new Rect(box.xMax - 290f, box.y + 30f, 250f, 52f);
            Fill(purse, new Color(0f, 0f, 0f, 0.45f));
            Frame(purse, ShopGold, 2f);
            GUI.Label(purse, $"<size=14>CAISSE</size>  <b><size=28>{gm.Money.Value} $</size></b>", _cardTag);

            // Cartes des objets.
            var offers = System.Array.FindAll(ItemCatalog.Offers, o => ItemCatalog.IsAvailable(o, gm));
            const float cardH = 410f, gap = 18f;
            float cardW = Mathf.Min(222f, (box.width - 80f - (offers.Length - 1) * gap) / offers.Length); // 6 cartes avec le pied de biche
            float x0 = box.x + (box.width - (offers.Length * cardW + (offers.Length - 1) * gap)) / 2f;
            float cy = box.y + 140f;
            for (int i = 0; i < offers.Length; i++)
            {
                var offer = offers[i];
                var card = new Rect(x0 + i * (cardW + gap), cy, cardW, cardH);
                bool hover = card.Contains(mouse);
                string blocked = BlockReason(gm, offer);
                float flash = offer == _boughtOffer ? Mathf.Clamp01(1f - (Time.unscaledTime - _boughtTime) / 0.7f) : 0f;

                if (hover) card.y -= 6f; // la carte se soulève sous la souris
                Fill(card, ShopCard);
                Fill(new Rect(card.x, card.y, card.width, 5f), hover ? ShopGold : ShopGoldDark);
                Frame(card, Color.Lerp(hover ? ShopGold : new Color(0.35f, 0.26f, 0.12f), Color.white, flash), hover ? 2f : 1f);

                // Icône sur un halo doré.
                var iconArea = new Rect(card.x + 16f, card.y + 20f, card.width - 32f, 140f);
                Fill(iconArea, new Color(0.15f, 0.04f, 0.05f, 0.9f));
                var halo = ShopIcons.Radial();
                GUI.color = new Color(ShopGold.r, ShopGold.g, ShopGold.b, hover ? 0.45f : 0.25f);
                GUI.DrawTexture(new Rect(iconArea.center.x - 85f, iconArea.center.y - 85f, 170f, 170f), halo);
                GUI.color = blocked != null && blocked != "Trop cher" ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
                float iconSize = hover ? 130f : 120f;
                GUI.DrawTexture(new Rect(iconArea.center.x - iconSize / 2f, iconArea.center.y - iconSize / 2f, iconSize, iconSize), ShopIcons.For(offer));
                GUI.color = Color.white;

                GUI.Label(new Rect(card.x, card.y + 166f, card.width, 22f), OfferTag(offer), _cardTag);
                string name = offer == ShopOffer.Piles ? "Piles" : ItemCatalog.Name(ItemCatalog.OfferItem(offer));
                GUI.Label(new Rect(card.x + 8f, card.y + 186f, card.width - 16f, 34f), name, _cardName);
                Fill(new Rect(card.x + 50f, card.y + 222f, card.width - 100f, 1f), ShopGoldDark);
                GUI.Label(new Rect(card.x + 14f, card.y + 230f, card.width - 28f, 80f), ItemCatalog.OfferDescription(offer), _cardDesc);
                GUI.Label(new Rect(card.x, card.y + 308f, card.width, 40f), $"{ItemCatalog.Price(offer)} $", _cardPrice);

                // Bouton d'achat.
                var button = new Rect(card.x + 18f, card.yMax - 54f, card.width - 36f, 40f);
                bool overButton = button.Contains(mouse) && blocked == null;
                Fill(button, blocked != null ? new Color(0.18f, 0.12f, 0.12f) : overButton ? ShopGold : ShopRed);
                Frame(button, blocked != null ? new Color(0.3f, 0.22f, 0.2f) : ShopGold, 1.5f);
                _shopButton.normal.textColor = blocked != null ? new Color(0.85f, 0.4f, 0.35f) : overButton ? new Color(0.12f, 0.05f, 0.03f) : ShopText;
                GUI.Label(button, blocked ?? "ACHETER", _shopButton);
                if (blocked == null && GUI.Button(button, GUIContent.none, _plain))
                {
                    gm.BuyRpc(offer);
                    _boughtOffer = offer;
                    _boughtTime = Time.unscaledTime;
                }
            }

            // Pied : équipement du joueur et fermeture.
            float fy = box.yMax - 112f;
            GUI.Label(new Rect(box.x + 40f, fy - 28f, 300f, 24f), "TON ÉQUIPEMENT", _cardTag);
            var inv = _player.Inventory;
            for (int i = 0; i < PlayerInventory.SlotCount; i++)
            {
                var slot = new Rect(box.x + 40f + i * 92f, fy, 80f, 80f);
                Fill(slot, new Color(0f, 0f, 0f, 0.45f));
                Frame(slot, ShopGoldDark, 1f);
                var icon = ShopIcons.For(inv.GetSlot(i));
                if (icon != null) GUI.DrawTexture(new Rect(slot.x + 6f, slot.y + 6f, 68f, 68f), icon);
                GUI.Label(new Rect(slot.x + 4f, slot.y + 2f, 20f, 20f), $"<size=13>{i + 1}</size>", _small);
            }
            if (_player.flashlight != null && inv.Has(ItemType.LampeTorche))
            {
                var bar = new Rect(box.x + 420f, fy + 50f, 200f, 12f);
                GUI.Label(new Rect(bar.x, fy + 18f, 300f, 24f), "<size=14>Batterie de la lampe</size>", _small);
                Fill(bar, new Color(0f, 0f, 0f, 0.6f));
                Fill(new Rect(bar.x + 2f, bar.y + 2f, (bar.width - 4f) * _player.flashlight.BatteryPercent, bar.height - 4f), ShopGold);
            }

            var close = new Rect(box.xMax - 250f, fy + 18f, 210f, 48f);
            bool overClose = close.Contains(mouse);
            Fill(close, overClose ? new Color(0.35f, 0.08f, 0.09f) : new Color(0f, 0f, 0f, 0.4f));
            Frame(close, ShopGold, 1.5f);
            _shopButton.normal.textColor = ShopText;
            GUI.Label(close, "FERMER  <size=14>(Échap)</size>", _shopButton);
            if (GUI.Button(close, GUIContent.none, _plain)) CloseShop();
        }
    }
}
