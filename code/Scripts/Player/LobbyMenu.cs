using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Network;
using HotelDeNuit.Voice;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Le lobby (salle d'attente, dans le camion de déménagement) : trois colonnes.
    ///  - PARTIE : créer / rejoindre, code à donner aux amis, visibilité, joueurs max, étage de départ, dégâts entre joueurs.
    ///  - Les 4 sièges du camion : silhouette dans la couleur du joueur, pseudo, « Hôte », micro qui s'allume, PRÊT / EN ATTENTE.
    ///    Dessous : PRÊT (ou LANCER pour l'hôte quand tout le monde est prêt) et Quitter.
    ///  - PERSONNALISATION : couleur de la combinaison (une couleur prise est grisée), et l'audio (voir DrawAudio).
    /// Dessiné sur un écran virtuel de 1920 × 1080, centré.
    /// </summary>
    public static class LobbyMenu
    {
        /// <summary>Menu masqué : le joueur regarde autour de lui dans le camion (Tab).</summary>
        public static bool Hidden;

        static int _tab;           // 0 : Créer, 1 : Rejoindre
        static string _code = "";
        static float _copiedAt = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Hidden = false;
            _tab = 0;
            _code = "";
        }

        static readonly string[] Floors =
        {
            "Level 1 · Le hall et les chambres",
            "Level 2 · Les cuisines",
            "Level 3 · L'étage hanté",
            "Level 4 · L'étage des résidents",
            "Level 5 · Le jardin d'hiver",
            "Level 6 · Le parking souterrain",
            "Level 7 · La Direction",
            "Level 8 · Les Ateliers",
            "Level 9 · Le Balcon",
            "Level 10 · Le Théâtre",
        };

        public static void Draw(PlayerNetwork me, ProximityVoice voice)
        {
            var gm = GameManager.Instance;
            if (gm == null || me == null) return;

            float s = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f);
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920f * s) / 2f, (Screen.height - 1080f * s) / 2f, 0f), Quaternion.identity, new Vector3(s, s, 1f));

            if (me.InDuel.Value && gm.DuelPhase.Value == GameManager.DuelOver)
            {
                DuelScreen.Draw(me, gm);
                GUI.matrix = matrix;
                return;
            }

            if (Hidden)
            {
                GUI.Label(new Rect(0f, me.InDuel.Value ? 900f : 1010f, 1920f, 40f), me.InDuel.Value
                        ? "[Tab] Menu (quitter le duel)  ·  Clic gauche : frapper  ·  1 2 3 4 : changer d'arme"
                        : "[Tab] Afficher le menu  ·  Tu es assis dans le camion : regarde autour de toi, parle aux autres.",
                    UiKit.Label(19, UiKit.Text, TextAnchor.MiddleCenter));
                GUI.matrix = matrix;
                return;
            }

            // Fond : voile sombre (le camion reste visible derrière), halo chaud en haut.
            UiKit.Fill(new Rect(-2000f, -2000f, 6000f, 6000f), new Color(0.03f, 0.02f, 0.015f, 0.72f));

            GUI.Label(new Rect(0f, 38f, 1920f, 100f), UiKit.Spaced("Hôtel de Nuit"), UiKit.Label(76, UiKit.Red, TextAnchor.MiddleCenter, true, true));
            GUI.Label(new Rect(0f, 120f, 1920f, 36f), UiKit.Spaced("Salle d'attente · le camion de déménagement"), UiKit.Label(21, new Color(0.8f, 0.75f, 0.67f), TextAnchor.MiddleCenter));

            bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
            DrawParty(new Rect(60f, 190f, 440f, 760f), gm, isHost);
            DrawSeats(new Rect(530f, 190f, 740f, 620f), gm, me);
            DrawButtons(gm, me, isHost);
            DrawCustomization(new Rect(1300f, 190f, 560f, 760f), me, voice);

            GUI.Label(new Rect(1500f, 1040f, 400f, 30f), "[Tab] Regarder autour de toi", UiKit.Label(15, UiKit.Muted, TextAnchor.MiddleRight));
            UiKit.DrawDeferred();
            GUI.matrix = matrix;
        }

        // ------------------------------------------------------------------
        // Colonne de gauche : la partie
        // ------------------------------------------------------------------

        static void DrawParty(Rect box, GameManager gm, bool isHost)
        {
            UiKit.Panel(box, new Color(0.11f, 0.083f, 0.063f, 0.96f), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.35f), 12, 1);
            float x = box.x + 29f, w = box.width - 58f, y = box.y + 22f;
            UiKit.Section(new Rect(x, y, w, 40f), "Partie");
            y += 72f;

            // Onglets.
            float tw = (w - 10f) / 2f;
            var create = new Rect(x, y, tw, 66f);
            var join = new Rect(x + tw + 10f, y, tw, 66f);
            if (_tab == 0) UiKit.Panel(create, new Color32(0x8e, 0x1c, 0x19, 255), new Color(1f, 0.45f, 0.4f, 0.6f), 8, 1);
            else if (UiKit.Button(create, "")) _tab = 0;
            if (_tab == 1) UiKit.Panel(join, new Color32(0x8e, 0x1c, 0x19, 255), new Color(1f, 0.45f, 0.4f, 0.6f), 8, 1);
            else if (UiKit.Button(join, "")) _tab = 1;
            GUI.Label(create, isHost ? "Créer une\npartie" : "Créer ma\npartie", UiKit.Label(19, _tab == 0 ? Color.white : UiKit.Text, TextAnchor.MiddleCenter, true));
            GUI.Label(join, "Rejoindre", UiKit.Label(19, _tab == 1 ? Color.white : UiKit.Text, TextAnchor.MiddleCenter, true));
            y += 92f;

            if (_tab == 1)
            {
                DrawJoin(x, y, w, isHost);
                return;
            }
            if (!isHost)
            {
                // Un client : il voit les réglages de l'hôte, et peut quitter pour créer sa propre partie.
                GUI.Label(new Rect(x, y, w, 50f), "Tu es dans la partie d'un ami. Les réglages ci-dessous sont choisis par l'hôte.", UiKit.Label(16, UiKit.Muted));
                y += 60f;
            }
            else if (NetworkBootstrap.Instance != null && NetworkBootstrap.Instance.SteamSession)
            {
                // Partie Steam : pas de code, on invite par l'overlay Steam (ou les amis rejoignent depuis leur liste).
                UiKit.Caption(new Rect(x, y, w, 24f), "Partie Steam");
                y += 26f;
                if (UiKit.Button(new Rect(x, y, w, 56f), "Inviter des amis (Steam)", true, 20, SteamPlatform.InLobby))
                    SteamPlatform.InviteFriends();
                y += 66f;
                GUI.Label(new Rect(x, y, w, 40f), SteamPlatform.InLobby ? "Tes amis peuvent aussi faire « Rejoindre la partie » depuis leur liste d'amis." : "Création du lobby Steam...", UiKit.Label(14, UiKit.Muted));
                y += 44f;
            }
            else
            {
                UiKit.Caption(new Rect(x, y, w, 24f), "Code à donner à tes amis");
                y += 26f;
                var codeBox = new Rect(x, y, w - 102f, 70f);
                UiKit.Panel(codeBox, new Color32(0x0e, 0x0a, 0x07, 255), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.55f), 6, 1, true);
                string code = NetworkBootstrap.Instance != null ? NetworkBootstrap.Instance.HostCode : "?";
                GUI.Label(codeBox, UiKit.Spaced(code), UiKit.Label(code.Length > 7 ? 28 : 40, new Color32(0xf3, 0xe4, 0xc4, 255), TextAnchor.MiddleCenter, false, true));
                bool copied = Time.unscaledTime - _copiedAt < 1.5f;
                if (UiKit.Button(new Rect(codeBox.xMax + 10f, y + 12f, 92f, 46f), copied ? "Copié !" : "Copier", false, 18))
                {
                    GUIUtility.systemCopyBuffer = code;
                    _copiedAt = Time.unscaledTime;
                }
                y += 88f;
            }

            // Réglages : l'hôte les change, les autres les voient.
            bool ff = gm.FriendlyFire.Value;
            int max = gm.MaxPlayers.Value;
            int start = gm.StartLevel.Value;
            var vis = gm.LobbyVisibility.Value;
            bool steamGame = NetworkBootstrap.Instance != null && NetworkBootstrap.Instance.SteamSession;

            UiKit.Caption(new Rect(x, y, w, 24f), "Visibilité");
            y += 26f;
            var newVis = (GameManager.Visibility)UiKit.Segments(new Rect(x, y, 306f, 38f), steamGame ? new[] { "Amis seulement", "Invitation", "Publique" } : new[] { "Amis seulement", "Code", "Publique" }, (int)vis, isHost && steamGame, 16);
            y += 52f;

            UiKit.Caption(new Rect(x, y, w, 24f), "Joueurs");
            y += 26f;
            int newMax = UiKit.Segments(new Rect(x, y, 150f, 38f), new[] { "1", "2", "3", "4" }, max - 1, isHost) + 1;
            y += 52f;

            UiKit.Caption(new Rect(x, y, w, 24f), "Partie à lancer");
            y += 26f;
            // D'abord les parties sauvegardées sur l'ordinateur de l'hôte, puis une nouvelle partie.
            // Choix de l'étage seulement pendant le développement (voir GameManager.LevelChoice) ;
            // dans la version Steam, la partie commence toujours au Level 1.
            var floors = GameManager.LevelChoice ? Floors : new[] { "Nouvelle partie" };
            int newStart = start;
            if (isHost)
            {
                var saves = SaveGame.Recent;
                var options = new List<string>(saves.Count + floors.Length);
                int picked = -1;
                for (int i = 0; i < saves.Count; i++)
                {
                    options.Add(saves[i].Label);
                    if (saves[i].id == gm.ResumeId) picked = i;
                }
                options.AddRange(floors);
                if (picked < 0) picked = saves.Count + Mathf.Clamp(start - 1, 0, floors.Length - 1);
                int choice = UiKit.Dropdown(new Rect(x, y, w, 50f), options.ToArray(), picked, "", options.Count > 1);
                if (choice != picked)
                {
                    gm.SelectSave(choice < saves.Count ? saves[choice] : null);
                    newStart = choice < saves.Count ? gm.StartLevel.Value : choice - saves.Count + 1;
                }
            }
            else
            {
                string resumed = gm.ResumeLabel.Value.ToString();
                UiKit.Dropdown(new Rect(x, y, w, 50f), new[] { resumed.Length > 0 ? resumed : floors[Mathf.Clamp(start - 1, 0, floors.Length - 1)] }, 0, "", false);
            }
            y += 66f;

            UiKit.Caption(new Rect(x, y, w, 24f), "Dégâts entre joueurs");
            y += 26f;
            bool newFf = UiKit.Segments(new Rect(x, y, 150f, 38f), new[] { "Oui", "Non" }, ff ? 0 : 1, isHost) == 0;
            y += 52f;

            if (isHost && (newVis != vis || newMax != max || newStart != start || newFf != ff))
                gm.SetSessionRpc(newFf, (byte)newMax, (byte)newStart, newVis);

            if (!steamGame && isHost)
                GUI.Label(new Rect(x, y, w, 44f), "Partie en réseau local : tout le monde rejoint avec le code. Pour les invitations d'amis, lance Steam : la pastille en bas du menu principal passe au vert « Steam connecté ».", UiKit.Label(14, UiKit.Muted));
            else if (!isHost && UiKit.Button(new Rect(x, y, w, 46f), "Quitter et créer ma partie", false, 17))
                NetworkBootstrap.Instance?.HostNewSession();
        }

        static void DrawJoin(float x, float y, float w, bool isHost)
        {
            UiKit.Caption(new Rect(x, y, w, 24f), "Rejoindre avec un code");
            y += 28f;
            var field = new Rect(x, y, w - 130f, 56f);
            UiKit.Panel(field, new Color32(0x0e, 0x0a, 0x07, 255), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.45f), 6, 1);
            var style = new GUIStyle(UiKit.Label(30, new Color32(0xf3, 0xe4, 0xc4, 255), TextAnchor.MiddleCenter, false, true)) { wordWrap = false };
            style.normal.background = null;
            GUI.SetNextControlName("lobby_code");
            _code = GUI.TextField(field, _code, 21, style).ToUpperInvariant();
            if (string.IsNullOrEmpty(_code) && GUI.GetNameOfFocusedControl() != "lobby_code")
                GUI.Label(field, "_ _ _ _ _ _ _", UiKit.Label(24, UiKit.Muted, TextAnchor.MiddleCenter));
            if (UiKit.Button(new Rect(field.xMax + 10f, y + 4f, 120f, 48f), "Rejoindre", false, 18, _code.Trim().Length > 0))
                NetworkBootstrap.Instance?.JoinWithCode(_code);
            y += 70f;
            GUI.Label(new Rect(x, y, w, 80f),
                (isHost ? "Tu quitteras ta partie actuelle (tes amis seront déconnectés). " : "Tu quitteras la partie actuelle. ") +
                "Le code a 7 caractères ; une adresse IP marche aussi.", UiKit.Label(15, UiKit.Muted));
            y += 90f;
            GUI.Label(new Rect(x, y, w, 110f),
                "Le code marche en réseau local, ou par Internet avec un VPN de jeu (Radmin VPN, ZeroTier...). " +
                "Sur Steam : accepte l'invitation de ton ami, ou « Rejoindre la partie » dans ta liste d'amis.", UiKit.Label(15, UiKit.Muted));
            var status = NetworkBootstrap.Instance != null ? NetworkBootstrap.Instance.Status : "";
            if (!string.IsNullOrEmpty(status)) GUI.Label(new Rect(x, y + 120f, w, 60f), status, UiKit.Label(16, new Color(1f, 0.6f, 0.5f)));
        }

        // ------------------------------------------------------------------
        // Colonne du milieu : les 4 sièges du camion
        // ------------------------------------------------------------------

        static void DrawSeats(Rect box, GameManager gm, PlayerNetwork me)
        {
            UiKit.Panel(box, new Color(0.11f, 0.083f, 0.063f, 0.96f), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.35f), 12, 1);
            int max = gm.MaxPlayers.Value;
            var bySeat = new PlayerNetwork[NetworkBootstrap.MaxPlayers];
            foreach (var p in PlayerNetwork.All.Values)
                if (p.IsSpawned && p.Seat.Value < bySeat.Length && bySeat[p.Seat.Value] == null) bySeat[p.Seat.Value] = p;

            const float cardW = 162f, gap = 15.5f;
            for (int i = 0; i < bySeat.Length; i++)
            {
                var card = new Rect(box.x + 23f + i * (cardW + gap), box.y + 23f, cardW, box.height - 46f);
                var p = bySeat[i];
                if (p == null)
                {
                    UiKit.Panel(card, new Color(0.07f, 0.055f, 0.045f, 0.9f), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.18f), 10, 1, true);
                    bool closed = i >= max;
                    GUI.Label(new Rect(card.x, card.y + 230f, card.width, 30f), closed ? "Siège fermé" : "Siège libre", UiKit.Label(19, UiKit.Muted, TextAnchor.MiddleCenter));
                    GUI.Label(new Rect(card.x + 10f, card.y + 262f, card.width - 20f, 50f), closed ? $"Partie à {max} joueur{(max > 1 ? "s" : "")}" : "En attente d'un joueur...",
                        UiKit.Label(14, UiKit.Muted * 0.85f, TextAnchor.UpperCenter));
                    continue;
                }

                bool isMe = p == me;
                UiKit.Panel(card, new Color(0.09f, 0.07f, 0.055f, 1f), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, isMe ? 0.6f : 0.25f), 10, 1);
                // Moitié basse plus sombre (le « sol » du siège).
                UiKit.Panel(new Rect(card.x + 1f, card.y + 310f, card.width - 2f, card.height - 311f), new Color(0.13f, 0.12f, 0.12f, 1f), new Color(0, 0, 0, 0), 9, 0);
                UiKit.Fill(new Rect(card.x + 1f, card.y + 310f, card.width - 2f, 2f), new Color(0.3f, 0.28f, 0.27f));

                // Badges : hôte, micro.
                if (p.OwnerClientId == NetworkManager.ServerClientId)
                {
                    var badge = new Rect(card.x + 12f, card.y + 12f, 46f, 26f);
                    UiKit.Panel(badge, new Color32(0x3a, 0x2c, 0x18, 255), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.5f), 12, 1);
                    GUI.Label(badge, "Hôte", UiKit.Label(13, UiKit.Gold, TextAnchor.MiddleCenter));
                }
                bool talking = IsTalking(p, me);
                var mic = talking ? new Rect(card.xMax - 76f, card.y + 12f, 64f, 26f) : new Rect(card.xMax - 38f, card.y + 12f, 26f, 26f);
                UiKit.Panel(mic, talking ? new Color32(0x1f, 0x4a, 0x26, 255) : new Color32(0x1a, 0x22, 0x1a, 255),
                    talking ? new Color(0.4f, 0.9f, 0.5f, 0.8f) : new Color(0.3f, 0.45f, 0.3f, 0.5f), 12, 1);
                GUI.Label(mic, talking ? "● parle" : "●", UiKit.Label(12, talking ? new Color(0.6f, 1f, 0.65f) : new Color(0.3f, 0.45f, 0.3f), TextAnchor.MiddleCenter));

                // La silhouette, dans la couleur du joueur.
                UiKit.Mover(new Rect(card.x + 21f, card.y + 58f, 120f, 230f), p.PlayerColor);

                GUI.Label(new Rect(card.x + 6f, card.y + 470f, card.width - 12f, 34f), p.DisplayName + (isMe ? "" : ""), UiKit.Label(20, UiKit.Text, TextAnchor.MiddleCenter, true));
                if (isMe) GUI.Label(new Rect(card.x, card.y + 444f, card.width, 24f), "toi", UiKit.Label(13, UiKit.Muted, TextAnchor.MiddleCenter));
                bool ready = p.Ready.Value;
                var pill = new Rect(card.center.x - 52f, card.y + 510f, 104f, 28f);
                UiKit.Panel(pill, ready ? new Color32(0x16, 0x3a, 0x1d, 255) : new Color32(0x3a, 0x2c, 0x14, 255),
                    ready ? new Color(0.35f, 0.8f, 0.45f, 0.6f) : new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.55f), 14, 1);
                GUI.Label(pill, ready ? "PRÊT" : "EN ATTENTE", UiKit.Label(13, ready ? new Color(0.55f, 0.95f, 0.6f) : UiKit.Gold, TextAnchor.MiddleCenter, true));
            }
        }

        static bool IsTalking(PlayerNetwork p, PlayerNetwork me)
        {
            if (p == me)
            {
                var voice = p.GetComponent<ProximityVoice>();
                return voice != null && voice.IsTransmitting;
            }
            var playback = p.GetComponent<VoicePlayback>();
            return playback != null && playback.IsSpeaking;
        }

        static void DrawButtons(GameManager gm, PlayerNetwork me, bool isHost)
        {
            bool allReady = GameManager.AllReady;
            int count = PlayerNetwork.All.Count;
            var main = new Rect(530f, 830f, 465f, 88f);
            string label = isHost && allReady ? "LANCER" : me.Ready.Value ? "PAS PRÊT" : "PRÊT";
            if (UiKit.Button(main, UiKit.Spaced(label), true, 36))
            {
                if (isHost && allReady)
                {
                    if (GameManager.LevelChoice && gm.StartLevel.Value == GameManager.GardenLevel && !LevelLayout.Exists(GameManager.GardenLevel)) NetworkBootstrap.LaunchFloor5(); // ancienne version : scène à part
                    else gm.RequestStartGameRpc();
                }
                else me.Ready.Value = !me.Ready.Value;
            }
            if (UiKit.Button(new Rect(1011f, 830f, 259f, 88f), "Quitter", false, 24))
            {
                UiKit.CloseDropdowns();
                NetworkBootstrap.Instance?.Leave();
            }

            // Duel dans la Rotonde, le temps que les amis arrivent (armes prêtées, personne ne meurt).
            bool inDuel = me.InDuel.Value;
            int duellists = PlayerNetwork.All.Values.Count(p => p.IsSpawned && p.InDuel.Value);
            string duelLabel = inDuel ? $"Remonter dans le camion"
                : duellists > 0 ? $"Rejoindre le duel à la Rotonde ({duellists} dans l'arène)"
                : "Duel à la Rotonde : épée, bâton et pied de biche prêtés";
            if (UiKit.Button(new Rect(530f, 930f, 740f, 52f), duelLabel, false, 19, !GameManager.Instance.TruckLeaving))
            {
                me.DuelRpc(!inDuel);
                if (!inDuel) Hidden = true; // on descend : le menu se range
            }

            string hint = allReady
                ? (isHost ? "Tout le monde est prêt : lance la partie, le camion arrive devant l'hôtel." : "Tout le monde est prêt : l'hôte va lancer la partie.")
                : count > 1 ? $"Quand les {count} joueurs sont prêts, l'hôte démarre : le camion arrive devant l'hôtel."
                : "Appuie sur PRÊT pour lancer la partie.";
            // Sous le bouton du duel (avant, les deux textes se superposaient).
            GUI.Label(new Rect(530f, 988f, 740f, 34f), hint, UiKit.Label(18, new Color(0.78f, 0.73f, 0.65f), TextAnchor.MiddleCenter));
        }

        // ------------------------------------------------------------------
        // Colonne de droite : personnalisation et audio
        // ------------------------------------------------------------------

        static void DrawCustomization(Rect box, PlayerNetwork me, ProximityVoice voice)
        {
            UiKit.Panel(box, new Color(0.11f, 0.083f, 0.063f, 0.96f), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.35f), 12, 1);
            float x = box.x + 29f, w = box.width - 58f, y = box.y + 22f;
            UiKit.Section(new Rect(x, y, w, 40f), "Personnalisation");
            y += 50f;
            UiKit.Caption(new Rect(x, y, w, 24f), "Couleur de ta combinaison de déménageur");
            y += 26f;

            const float sw = 88f, sh = 100f;
            float step = (w - sw) / (PlayerNetwork.SuitColors.Length - 1);
            for (int i = 0; i < PlayerNetwork.SuitColors.Length; i++)
            {
                var cell = new Rect(x + i * step, y, sw, sh);
                var owner = PlayerNetwork.ColorOwner(i);
                bool mine = owner == me, taken = owner != null && !mine;
                UiKit.Panel(cell, mine ? new Color32(0x2a, 0x1f, 0x15, 255) : new Color32(0x17, 0x11, 0x0c, 255),
                    mine ? UiKit.Gold : new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, taken ? 0.12f : 0.3f), 8, mine ? 2 : 1);
                var color = PlayerNetwork.SuitColors[i];
                var old = GUI.color;
                GUI.color = taken ? Color.Lerp(color, new Color(0.1f, 0.1f, 0.1f), 0.6f) : color;
                GUI.DrawTexture(new Rect(cell.center.x - 24f, cell.y + 12f, 48f, 48f), UiKit.Circle);
                GUI.color = old;
                if (taken)
                {
                    string initials = owner.DisplayName.Length <= 4 ? owner.DisplayName : owner.DisplayName.Substring(0, 3);
                    GUI.Label(new Rect(cell.x, cell.y + 12f, cell.width, 48f), initials, UiKit.Label(13, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter, true));
                }
                GUI.Label(new Rect(cell.x, cell.y + 66f, cell.width, 26f), PlayerNetwork.SuitColorNames[i],
                    UiKit.Label(14, taken ? UiKit.Muted * 0.7f : UiKit.Text, TextAnchor.MiddleCenter));
                if (!taken && !mine && UiKit.Hover(cell) && GUI.Button(cell, GUIContent.none, GUIStyle.none)) me.RequestColorRpc((byte)i);
            }
            y += sh + 30f;

            UiKit.Section(new Rect(x, y, w, 40f), "Audio");
            y += 52f;
            DrawAudio(new Rect(x, y, w, box.yMax - y - 20f), voice);
        }

        static string[] _micNames = new string[0];
        static AudioClip _testClip;
        static float _testPlaying = -10f;

        /// <summary>
        /// Réglages audio (lobby et menu Pause) : micro et vu-mètre, mode de voix, sensibilité, sortie casque + test,
        /// volume des voix, volume du jeu. Tout est enregistré (PlayerPrefs).
        /// </summary>
        public static void DrawAudio(Rect area, ProximityVoice voice)
        {
            float x = area.x, w = area.width, y = area.y;
            bool changed = false;

            UiKit.Caption(new Rect(x, y, w, 22f), "Entrée · microphone");
            y += 25f;
            var devices = Microphone.devices;
            if (_micNames.Length != devices.Length + 1)
            {
                _micNames = new string[devices.Length + 1];
                _micNames[0] = "Micro par défaut";
            }
            for (int i = 0; i < devices.Length; i++) _micNames[i + 1] = devices[i];
            int current = string.IsNullOrEmpty(AudioPrefs.MicDevice) ? 0 : System.Array.IndexOf(devices, AudioPrefs.MicDevice) + 1;
            if (devices.Length == 0) _micNames = new[] { "Aucun micro détecté" };
            int pick = UiKit.Dropdown(new Rect(x, y, w, 50f), _micNames, Mathf.Max(0, current), "", devices.Length > 0);
            if (devices.Length > 0 && pick != current)
            {
                AudioPrefs.MicDevice = pick == 0 ? "" : devices[pick - 1];
                changed = true;
            }
            y += 62f;

            // Vu-mètre : niveau du micro en direct (vert → rouge), trait blanc = seuil de détection.
            var meter = new Rect(x, y, w - 60f, 10f);
            UiKit.Panel(meter, new Color32(0x2a, 0x22, 0x1a, 255), new Color(0, 0, 0, 0), 5, 0);
            float level = voice != null ? Mathf.Clamp01(voice.Level / 0.12f) : 0f;
            for (int i = 0; i < 40; i++)
            {
                float t = i / 40f;
                if (t >= level) break;
                UiKit.Fill(new Rect(meter.x + meter.width * t, meter.y + 1f, meter.width / 40f - 1f, meter.height - 2f),
                    t < 0.55f ? new Color(0.3f, 0.72f, 0.35f) : t < 0.8f ? new Color(0.9f, 0.72f, 0.25f) : new Color(0.9f, 0.3f, 0.2f));
            }
            float threshold = Mathf.Clamp01(AudioPrefs.VoiceThreshold / 0.12f);
            UiKit.Fill(new Rect(meter.x + meter.width * threshold - 1f, meter.y - 4f, 2f, meter.height + 8f), Color.white);
            bool talking = voice != null && voice.IsTransmitting;
            GUI.Label(new Rect(meter.xMax + 8f, y - 8f, 60f, 26f), talking ? "parle" : "niveau", UiKit.Label(14, talking ? new Color(0.55f, 0.95f, 0.6f) : UiKit.Muted));
            y += 24f;

            int mode = UiKit.Segments(new Rect(x, y, Mathf.Min(w, 362f), 38f), new[] { "Détection de voix", "Appuyer pour parler [" + KeyBindings.KeyName(GameAction.Parler) + "]" }, AudioPrefs.PushToTalk ? 1 : 0, true, 16);
            if ((mode == 1) != AudioPrefs.PushToTalk) { AudioPrefs.PushToTalk = mode == 1; changed = true; }
            y += 52f;

            UiKit.Caption(new Rect(x, y, w, 22f), AudioPrefs.PushToTalk ? "Sensibilité du micro (inutile en « appuyer pour parler »)" : "Sensibilité du micro");
            y += 22f;
            float sensitivity = Mathf.InverseLerp(0.06f, 0.002f, AudioPrefs.VoiceThreshold);
            float newSensitivity = UiKit.Slider(new Rect(x, y, w, 26f), sensitivity, 0f, 1f);
            if (!Mathf.Approximately(newSensitivity, sensitivity)) { AudioPrefs.VoiceThreshold = Mathf.Lerp(0.06f, 0.002f, newSensitivity); changed = true; }
            y += 36f;

            UiKit.Caption(new Rect(x, y, w, 22f), "Sortie · casque");
            y += 25f;
            var outBox = new Rect(x, y, w - 120f, 50f);
            UiKit.Panel(outBox, new Color32(0x0e, 0x0a, 0x07, 255), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.35f), 6, 1);
            GUI.Label(new Rect(outBox.x + 14f, outBox.y, outBox.width - 14f, outBox.height), "Sortie par défaut de Windows", UiKit.Label(17, UiKit.Text, TextAnchor.MiddleLeft));
            bool testing = Time.unscaledTime - _testPlaying < 1.2f;
            if (UiKit.Button(new Rect(x + w - 108f, y + 2f, 108f, 46f), testing ? "..." : "► Tester", false, 18)) PlayTest();
            y += 54f;
            GUI.Label(new Rect(x, y, w, 36f), "Le son sort sur le casque choisi dans Windows (Paramètres > Son).", UiKit.Label(13, UiKit.Muted * 0.9f));
            y += 34f;

            UiKit.Caption(new Rect(x, y, w, 22f), "Volume des voix");
            y += 22f;
            float voices = UiKit.Slider(new Rect(x, y, w, 26f), AudioPrefs.VoiceVolume, 0f, 2f);
            if (!Mathf.Approximately(voices, AudioPrefs.VoiceVolume)) { AudioPrefs.VoiceVolume = voices; changed = true; }
            y += 34f;

            UiKit.Caption(new Rect(x, y, w, 22f), "Volume du jeu");
            y += 22f;
            float game = UiKit.Slider(new Rect(x, y, w, 26f), AudioPrefs.MasterVolume, 0f, 1f);
            if (!Mathf.Approximately(game, AudioPrefs.MasterVolume)) { AudioPrefs.MasterVolume = game; changed = true; }

            if (changed)
            {
                AudioPrefs.Apply();
                _saveAt = Time.unscaledTime + 0.5f;
            }
            // Enregistré un instant après le dernier changement (pas à chaque image d'un glissement de curseur).
            if (_saveAt > 0f && Time.unscaledTime > _saveAt)
            {
                _saveAt = -1f;
                AudioPrefs.Save();
            }
        }

        static float _saveAt = -1f;

        /// <summary>Petit carillon doux (deux notes) pour tester le casque.</summary>
        static void PlayTest()
        {
            _testPlaying = Time.unscaledTime;
            if (_testClip == null)
            {
                const int rate = 44100;
                var data = new float[(int)(rate * 0.9f)];
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)rate;
                    float a = Mathf.Sin(2f * Mathf.PI * 660f * t) * Mathf.Exp(-t * 6f);
                    float b = t > 0.22f ? Mathf.Sin(2f * Mathf.PI * 880f * (t - 0.22f)) * Mathf.Exp(-(t - 0.22f) * 5f) : 0f;
                    data[i] = (a + b) * 0.35f * Mathf.Clamp01(t * 200f);
                }
                _testClip = AudioClip.Create("Test du casque", data.Length, 1, rate, false);
                _testClip.SetData(data, 0);
            }
            var go = new GameObject("Test du casque");
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.clip = _testClip;
            source.Play();
            Object.Destroy(go, 1.2f);
        }
    }
}


namespace HotelDeNuit.Player
{
    /// <summary>
    /// Petite boîte à outils pour les menus OnGUI « bois sombre et liserés dorés » (lobby, paramètres) :
    /// panneaux arrondis, boutons, onglets, listes déroulantes, curseurs, textures dessinées par le code.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Wood = new Color32(0x1c, 0x15, 0x10, 255);
        public static readonly Color WoodLight = new Color32(0x2a, 0x20, 0x18, 255);
        public static readonly Color Gold = new Color32(0xd9, 0xb6, 0x6a, 255);
        public static readonly Color Red = new Color32(0xc9, 0x30, 0x2c, 255);
        public static readonly Color DarkRed = new Color32(0x7a, 0x16, 0x14, 255);
        public static readonly Color Text = new Color32(0xec, 0xe2, 0xcf, 255);
        public static readonly Color Muted = new Color32(0xa8, 0x9b, 0x86, 255);
        public static readonly Color Green = new Color32(0x3f, 0xa3, 0x4d, 255);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _openDropdown = 0;
            _deferred = null;
        }

        // ------------------------------------------------------------------
        // Textures et styles
        // ------------------------------------------------------------------

        static readonly Dictionary<string, Texture2D> Textures = new();
        static readonly Dictionary<string, GUIStyle> Styles = new();
        static Font _serif;

        /// <summary>Police à empattements pour les titres (Book Antiqua, Georgia...).</summary>
        public static Font Serif
        {
            get
            {
                if (_serif == null) _serif = Font.CreateDynamicFontFromOSFont(new[] { "Book Antiqua", "Georgia", "Constantia", "Times New Roman" }, 32);
                return _serif;
            }
        }

        /// <summary>Rectangle arrondi (rempli + bordure), découpé en 9 pour s'étirer à n'importe quelle taille.</summary>
        public static Texture2D RoundTexture(int radius, Color fill, Color border, int borderWidth, bool dashed = false)
        {
            string key = $"r{radius}{fill}{border}{borderWidth}{dashed}";
            if (Textures.TryGetValue(key, out var cached) && cached != null) return cached;
            int size = radius * 2 + 4;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distance au bord du rectangle arrondi.
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = radius - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)); // > 0 à l'intérieur
                float inside = Mathf.Clamp01(d + 0.5f);
                bool dash = !dashed || ((x + y) / 4) % 2 == 0;
                float edge = borderWidth > 0 && dash ? Mathf.Clamp01(borderWidth - d + 0.5f) : 0f;
                var c = Color.Lerp(fill, border, edge);
                c.a *= inside;
                px[y * size + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            Textures[key] = tex;
            return tex;
        }

        public static GUIStyle Box(int radius, Color fill, Color border, int borderWidth = 1, bool dashed = false)
        {
            string key = $"b{radius}{fill}{border}{borderWidth}{dashed}";
            if (Styles.TryGetValue(key, out var style) && style.normal.background != null) return style;
            int slice = radius + 2;
            style = new GUIStyle { border = new RectOffset(slice, slice, slice, slice) };
            style.normal.background = RoundTexture(radius, fill, border, borderWidth, dashed);
            Styles[key] = style;
            return style;
        }

        public static void Panel(Rect r, Color fill, Color border, int radius = 10, int borderWidth = 1, bool dashed = false)
        {
            if (Event.current.type == EventType.Repaint) Box(radius, fill, border, borderWidth, dashed).Draw(r, false, false, false, false);
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static GUIStyle Label(int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool serif = false)
        {
            string key = $"l{size}{color}{anchor}{bold}{serif}";
            if (Styles.TryGetValue(key, out var style)) return style;
            style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = true, richText = true };
            if (serif) style.font = Serif;
            style.normal.textColor = color;
            Styles[key] = style;
            return style;
        }

        /// <summary>Texte en capitales espacées (« S A L L E »), comme sur la maquette.</summary>
        public static string Spaced(string text)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in text.ToUpperInvariant())
            {
                if (sb.Length > 0) sb.Append(c == ' ' ? "  " : " ");
                if (c != ' ') sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Petit titre de champ (« VISIBILITÉ »).</summary>
        public static void Caption(Rect r, string text) => GUI.Label(r, text.ToUpperInvariant(), Label(15, Muted));

        /// <summary>Titre de section doré à empattements, avec un trait jusqu'au bord.</summary>
        public static void Section(Rect r, string text)
        {
            var style = Label(28, Gold, TextAnchor.MiddleLeft, true, true);
            string spaced = Spaced(text);
            GUI.Label(r, spaced, style);
            float width = style.CalcSize(new GUIContent(spaced)).x;
            Fill(new Rect(r.x + width + 14f, r.center.y, Mathf.Max(0f, r.width - width - 14f), 1f), new Color(Gold.r, Gold.g, Gold.b, 0.4f));
        }

        // ------------------------------------------------------------------
        // Contrôles
        // ------------------------------------------------------------------

        public static bool Hover(Rect r) => r.Contains(Event.current.mousePosition) && _openDropdown == 0;

        /// <summary>Bouton : « primary » = rouge plein, sinon bois avec liseré.</summary>
        public static bool Button(Rect r, string text, bool primary = false, int fontSize = 20, bool enabled = true)
        {
            bool hover = enabled && Hover(r);
            if (primary)
            {
                Panel(r, hover ? new Color32(0xa8, 0x22, 0x1f, 255) : new Color32(0x8e, 0x1c, 0x19, 255), new Color(1f, 0.45f, 0.4f, 0.6f), 8, 1);
                if (enabled) Panel(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(0, 0, 0, 0), new Color(Red.r, Red.g, Red.b, hover ? 0.5f : 0.25f), 11, 2);
            }
            else Panel(r, hover ? WoodLight : new Color32(0x24, 0x1b, 0x14, 255), new Color(Gold.r, Gold.g, Gold.b, hover ? 0.6f : 0.28f), 8, 1);
            var color = enabled ? (primary ? Color.white : Text) : Muted * 0.8f;
            GUI.Label(r, text, Label(fontSize, color, TextAnchor.MiddleCenter, true, primary && fontSize > 30));
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none) && _openDropdown == 0;
        }

        /// <summary>Choix parmi plusieurs (onglets collés). Retourne l'index choisi.</summary>
        public static int Segments(Rect r, string[] options, int selected, bool enabled = true, int fontSize = 17)
        {
            Panel(r, new Color32(0x17, 0x11, 0x0c, 255), new Color(Gold.r, Gold.g, Gold.b, 0.25f), 6, 1);
            float x = r.x;
            var widths = new float[options.Length];
            float total = 0f;
            var measure = Label(fontSize, Text, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < options.Length; i++) { widths[i] = measure.CalcSize(new GUIContent(options[i])).x + 28f; total += widths[i]; }
            for (int i = 0; i < options.Length; i++)
            {
                float w = widths[i] * r.width / total;
                var cell = new Rect(x + 2f, r.y + 2f, w - 4f, r.height - 4f);
                bool active = i == selected;
                if (active) Panel(cell, new Color32(0x4a, 0x38, 0x22, 255), new Color(Gold.r, Gold.g, Gold.b, 0.5f), 5, 1);
                else if (enabled && Hover(cell)) Panel(cell, new Color32(0x26, 0x1d, 0x15, 255), new Color(0, 0, 0, 0), 5, 0);
                var color = active ? new Color32(0xf3, 0xd9, 0x9a, 255) : (Color32)(enabled ? Text : Muted * 0.8f);
                GUI.Label(cell, options[i], Label(fontSize, color, TextAnchor.MiddleCenter, active));
                if (enabled && GUI.Button(cell, GUIContent.none, GUIStyle.none) && _openDropdown == 0) selected = i;
                x += w;
            }
            return selected;
        }

        /// <summary>Curseur doré (piste fine, partie remplie, poignée ronde).</summary>
        public static float Slider(Rect r, float value, float min, float max)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            var e = Event.current;
            var track = new Rect(r.x, r.center.y - 2f, r.width, 4f);
            float t = Mathf.InverseLerp(min, max, value);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (r.Contains(e.mousePosition) && _openDropdown == 0) { GUIUtility.hotControl = id; t = Mathf.InverseLerp(track.x, track.xMax, e.mousePosition.x); GUI.changed = true; e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id) { t = Mathf.InverseLerp(track.x, track.xMax, e.mousePosition.x); GUI.changed = true; e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); }
                    break;
                case EventType.Repaint:
                    Panel(track, new Color32(0x3a, 0x2e, 0x22, 255), new Color(0, 0, 0, 0), 2, 0);
                    Panel(new Rect(track.x, track.y, track.width * t, track.height), Gold * 0.85f, new Color(0, 0, 0, 0), 2, 0);
                    float kx = track.x + track.width * t;
                    Panel(new Rect(kx - 10f, r.center.y - 10f, 20f, 20f), new Color32(0xf1, 0xe6, 0xcc, 255), new Color32(0x9a, 0x7a, 0x3c, 255), 10, 2);
                    break;
            }
            return Mathf.Lerp(min, max, t);
        }

        static int _openDropdown;
        static System.Action _deferred;

        /// <summary>
        /// Liste déroulante. La liste ouverte est dessinée à la fin (DrawDeferred), par-dessus le reste.
        /// </summary>
        public static int Dropdown(Rect r, string[] options, int selected, string icon = "", bool enabled = true)
        {
            int id = (int)(r.x * 7919f + r.y * 104729f) | 1;
            bool open = _openDropdown == id;
            bool hover = enabled && (open || Hover(r));
            Panel(r, hover ? new Color32(0x24, 0x1b, 0x14, 255) : new Color32(0x1a, 0x13, 0x0e, 255), new Color(Gold.r, Gold.g, Gold.b, open ? 0.7f : 0.3f), 7, 1);
            string current = selected >= 0 && selected < options.Length ? options[selected] : "";
            GUI.Label(new Rect(r.x + 16f, r.y, r.width - 50f, r.height), icon + current, Label(19, enabled ? Text : Muted, TextAnchor.MiddleLeft));
            if (enabled) GUI.Label(new Rect(r.xMax - 40f, r.y, 30f, r.height), "▼", Label(13, Gold, TextAnchor.MiddleCenter));
            if (enabled && GUI.Button(r, GUIContent.none, GUIStyle.none) && (_openDropdown == 0 || open))
            {
                _openDropdown = open ? 0 : id;
                Event.current.Use();
            }
            if (!open) return selected;

            int result = selected;
            if (_pick.id == id) { result = _pick.index; _pick = default; _openDropdown = 0; }
            int captured = selected;
            _deferred += () =>
            {
                float rowH = 40f;
                float listH = rowH * options.Length + 8f;
                // Pas la place en dessous (les 10 étages) : la liste s'ouvre vers le haut, sinon ses dernières lignes sortent de l'écran.
                bool up = r.yMax + 4f + listH > 1060f && r.y - 4f - listH > 0f;
                var list = new Rect(r.x, up ? r.y - 4f - listH : r.yMax + 4f, r.width, listH);
                Panel(list, new Color32(0x16, 0x10, 0x0b, 252), new Color(Gold.r, Gold.g, Gold.b, 0.6f), 7, 1);
                for (int i = 0; i < options.Length; i++)
                {
                    var row = new Rect(list.x + 4f, list.y + 4f + i * rowH, list.width - 8f, rowH);
                    bool over = row.Contains(Event.current.mousePosition);
                    if (over || i == captured) Panel(row, over ? new Color32(0x4a, 0x38, 0x22, 255) : new Color32(0x2a, 0x20, 0x17, 255), new Color(0, 0, 0, 0), 5, 0);
                    GUI.Label(new Rect(row.x + 12f, row.y, row.width - 20f, row.height), options[i], Label(18, Text));
                    if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { _pick = (id, i); Event.current.Use(); }
                }
                // Clic ailleurs : on ferme.
                if (Event.current.type == EventType.MouseDown && !list.Contains(Event.current.mousePosition) && !r.Contains(Event.current.mousePosition))
                    _openDropdown = 0;
            };
            return result;
        }

        static (int id, int index) _pick;

        /// <summary>À appeler à la fin de chaque OnGUI qui utilise des listes déroulantes.</summary>
        public static void DrawDeferred()
        {
            var action = _deferred;
            _deferred = null;
            action?.Invoke();
        }

        public static void CloseDropdowns() => _openDropdown = 0;

        // ------------------------------------------------------------------
        // Images dessinées par le code
        // ------------------------------------------------------------------

        /// <summary>Disque blanc lissé (pastilles de couleur, poignées).</summary>
        public static Texture2D Circle => RoundTexture(32, Color.white, Color.white, 0);

        static Texture2D _suit, _skin;

        /// <summary>
        /// Silhouette d'un déménageur de face, en deux calques à teinter : la combinaison (et la casquette) et la peau.
        /// </summary>
        public static void Mover(Rect r, Color suit, float alpha = 1f)
        {
            if (_suit == null) BuildMover();
            var old = GUI.color;
            GUI.color = new Color(suit.r, suit.g, suit.b, alpha);
            GUI.DrawTexture(r, _suit, ScaleMode.ScaleToFit);
            GUI.color = new Color(0.87f, 0.74f, 0.62f, alpha);
            GUI.DrawTexture(r, _skin, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        static void BuildMover()
        {
            const int W = 120, H = 220;
            _suit = new Texture2D(W, H, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            _skin = new Texture2D(W, H, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var suit = new Color[W * H];
            var skin = new Color[W * H];
            // y = 0 en bas de l'image.
            float Ellipse(float x, float y, float cx, float cy, float rx, float ry) => 1f - Mathf.Sqrt((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry));
            float Rect01(float x, float y, float x0, float y0, float x1, float y1) => Mathf.Min(Mathf.Min(x - x0, x1 - x), Mathf.Min(y - y0, y1 - y));
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float shade = 1f;
                // Tête et mains (peau).
                float head = Ellipse(px, py, 60f, 178f, 19f, 21f) * 20f;
                float hands = Mathf.Max(Ellipse(px, py, 20f, 92f, 8f, 8f), Ellipse(px, py, 100f, 92f, 8f, 8f)) * 8f;
                float neck = Rect01(px, py, 53f, 150f, 67f, 162f);
                float sk = Mathf.Clamp01(Mathf.Max(head, Mathf.Max(hands, neck)) + 0.5f);
                // Casquette, buste, bras, jambes (combinaison).
                float cap = Mathf.Max(Rect01(px, py, 40f, 186f, 80f, 202f) * (py > 186f ? 1f : 0f), Rect01(px, py, 56f, 184f, 92f, 191f));
                float capDome = Ellipse(px, py, 60f, 192f, 21f, 12f) * 12f * (py > 186f ? 1f : -1f);
                // Buste en trapèze : plus large aux épaules.
                float half = Mathf.Lerp(26f, 38f, Mathf.InverseLerp(100f, 148f, py));
                float torso = Mathf.Min(Mathf.Min(px - (60f - half), (60f + half) - px), Mathf.Min(py - 96f, 152f - py));
                float shoulders = Ellipse(px, py, 60f, 146f, 40f, 10f) * 10f;
                float armL = Rect01(px, py, 12f, 100f, 28f, 148f);
                float armR = Rect01(px, py, 92f, 100f, 108f, 148f);
                float legs = Mathf.Max(Rect01(px, py, 34f, 8f, 58f, 98f), Rect01(px, py, 62f, 8f, 86f, 98f));
                float boots = Mathf.Max(Rect01(px, py, 30f, 0f, 58f, 12f), Rect01(px, py, 62f, 0f, 90f, 12f));
                float body = Mathf.Max(Mathf.Max(torso, shoulders), Mathf.Max(Mathf.Max(armL, armR), Mathf.Max(legs, Mathf.Max(cap, capDome))));
                float su = Mathf.Clamp01(body + 0.5f);
                if (legs > 0f && py < 98f) shade = 0.72f;             // pantalon un peu plus sombre
                if (boots > -0.5f) { su = Mathf.Max(su, Mathf.Clamp01(boots + 0.5f)); shade = 0.25f; }
                if (Mathf.Abs(px - 60f) < 4f && py > 100f && py < 150f) shade = 0.8f; // fermeture éclair
                if (cap > -0.5f && py > 186f) shade = 0.9f;
                su *= 1f - sk;
                suit[y * W + x] = new Color(Mathf.Min(1f, shade), Mathf.Min(1f, shade), Mathf.Min(1f, shade), su);
                skin[y * W + x] = new Color(1f, 1f, 1f, sk);
            }
            _suit.SetPixels(suit);
            _suit.Apply();
            _skin.SetPixels(skin);
            _skin.Apply();
        }
    }
}


