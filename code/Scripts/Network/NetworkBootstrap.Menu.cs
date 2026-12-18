using System.Collections.Generic;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HotelDeNuit.Network
{
    /// <summary>
    /// Menu principal (même identité que le site : Cinzel rouge et or, Inter pour les textes) :
    /// logo à gauche sur un dégradé noir, badge d'employé, boutons avec état sélectionné (souris, clavier ou manette),
    /// actus en haut à droite, statut réseau en bas à gauche, aide des touches en bas, liens en bas à droite.
    /// Créer / Rejoindre : le menu s'efface, la caméra entre dans le camion, et on arrive dans le lobby.
    /// </summary>
    public partial class NetworkBootstrap
    {
        // Couleurs de l'identité (site, logo).
        static readonly Color CBack = Hex(0x0B0706), CText = Hex(0xE9E0D2), CMuted = Hex(0xA8998A), CGold = Hex(0xD9B26A),
            CRed = Hex(0xB02A22), CLine = Hex(0x4A3A28), CItem = Hex(0xCFC4B2), CGreen = Hex(0x5CC46A), COrange = Hex(0xE39A3B);

        static Color Hex(int rgb, float a = 1f) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        enum MenuItemId { Create, Join, Help, Bestiary, Options, Credits, Quit }

        static readonly (MenuItemId id, string label, bool small)[] Items =
        {
            (MenuItemId.Create, "CRÉER UNE PARTIE", false),
            (MenuItemId.Join, "REJOINDRE UNE PARTIE", false),
            (MenuItemId.Help, "COMMENT JOUER", false),
            (MenuItemId.Bestiary, "BESTIAIRE", false),
            (MenuItemId.Options, "OPTIONS", false),
            (MenuItemId.Credits, "CRÉDITS", true),
            (MenuItemId.Quit, "QUITTER", true),
        };

        /// <summary>Photos d'écran : force l'état réseau affiché (-1 : réel, 0 : mode local, 1 : Steam avec 3 amis).</summary>
        public static int PreviewNetwork = -1;
        /// <summary>Photos d'écran : force le bouton sélectionné (-1 : normal).</summary>
        public static int PreviewSelected = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetMenuStatics()
        {
            PreviewNetwork = PreviewSelected = -1;
            _cinzelBold = _cinzelBlack = _inter = _interItalic = _interSemi = null;
        }

        int _selected;
        bool _clearFocus, _focusCode, _codeFocused;
        Vector2 _lastMouse;
        bool _editingName;
        string _nameDraft = "";
        float _newsStart;
        int _newsIndex;
        AudioSource _uiAudio;
        float _stickRepeat;
        bool _usingPad;

        // Transition vers le camion.
        float _trStart = -1f, _trActedAt = -1f, _trArrivedAt = -1f;
        System.Action _trAction;

        static Font _cinzelBold, _cinzelBlack, _inter, _interItalic, _interSemi;
        readonly Dictionary<string, GUIStyle> _styles = new();
        Texture2D _shadeLeft, _shadeBottom, _vignette, _sweep, _triangle, _diamond, _portraitMask;

        // ------------------------------------------------------------------
        // Polices et styles
        // ------------------------------------------------------------------

        static Font LoadFont(ref Font cache, string name)
        {
            if (cache == null) cache = Resources.Load<Font>("Polices/" + name);
            return cache != null ? cache : UiKit.Serif;
        }

        static Font CinzelBold => LoadFont(ref _cinzelBold, "Cinzel-Bold");
        static Font CinzelBlack => LoadFont(ref _cinzelBlack, "Cinzel-Black");
        static Font Inter => LoadFont(ref _inter, "Inter-Regular");
        static Font InterItalic => LoadFont(ref _interItalic, "Inter-Italic");
        static Font InterSemi => LoadFont(ref _interSemi, "Inter-SemiBold");

        GUIStyle St(Font font, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
        {
            string key = font.name + size + anchor + wrap;
            if (!_styles.TryGetValue(key, out var style))
            {
                style = new GUIStyle { font = font, fontSize = size, alignment = anchor, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow };
                _styles[key] = style;
            }
            style.normal.textColor = color;
            return style;
        }

        /// <summary>Texte avec un espacement entre les lettres (IMGUI n'en a pas) : lettre par lettre. Renvoie la largeur.</summary>
        static float Spaced(float x, float y, float h, string text, GUIStyle style, float spacing, bool draw = true)
        {
            float cx = x;
            var content = new GUIContent();
            foreach (char c in text)
            {
                content.text = c.ToString();
                float cw = c == ' ' ? style.fontSize * 0.3f : style.CalcSize(content).x;
                if (draw && c != ' ') GUI.Label(new Rect(cx, y, cw + 4f, h), content, style);
                cx += cw + spacing;
            }
            return cx - x - spacing;
        }

        /// <summary>Lueur douce : le texte redessiné autour de lui-même, très transparent.</summary>
        static void SpacedGlow(float x, float y, float h, string text, GUIStyle style, float spacing, Color glow, float radius)
        {
            var old = style.normal.textColor;
            style.normal.textColor = glow;
            for (int ring = 1; ring <= 3; ring++)
            {
                float r = radius * ring / 3f;
                for (int k = 0; k < 10; k++)
                {
                    float a = k * Mathf.PI * 2f / 10f + ring;
                    Spaced(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, h, text, style, spacing);
                }
            }
            style.normal.textColor = old;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Tex(Rect r, Texture t, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.DrawTexture(r, t);
            GUI.color = old;
        }

        /// <summary>Rectangle arrondi (fond et bordure fine) dessiné par Unity, sans texture.</summary>
        static void Rounded(Rect r, Color fill, Color border, float radius, float borderWidth = 1f)
        {
            float a = GUI.color.a;
            if (fill.a > 0f) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(fill.r, fill.g, fill.b, fill.a * a), 0f, radius);
            if (border.a > 0f && borderWidth > 0f) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(border.r, border.g, border.b, border.a * a), borderWidth, radius);
        }

        void EnsureMenuTextures()
        {
            if (_shadeLeft != null) return;
            // Dégradé noir à gauche : opaque à 97 % jusqu'à ~28 % de la largeur, transparent à ~58 %.
            _shadeLeft = new Texture2D(512, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int x = 0; x < 512; x++)
            {
                float u = x / 511f, k = Mathf.InverseLerp(0.28f / 0.58f, 1f, u);
                _shadeLeft.SetPixel(x, 0, new Color(CBack.r, CBack.g, CBack.b, 0.97f * (1f - k * k * (3f - 2f * k))));
            }
            _shadeLeft.Apply();
            _shadeBottom = new Texture2D(1, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < 256; y++)
            {
                // y = 0 : bas de la texture (bas de l'écran) → opaque ; haut → transparent.
                _shadeBottom.SetPixel(0, y, new Color(CBack.r, CBack.g, CBack.b, 0.9f * Mathf.Pow(1f - y / 255f, 1.6f)));
            }
            _shadeBottom.Apply();
            _vignette = new Texture2D(256, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                float dx = (x - 127.5f) / 127.5f, dy = (y - 127.5f) / 127.5f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                _vignette.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1.45f, d)) * 0.6f));
            }
            _vignette.Apply();
            // Léger dégradé doré derrière le bouton sélectionné.
            _sweep = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int x = 0; x < 256; x++) _sweep.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Pow(1f - x / 255f, 1.5f)));
            _sweep.Apply();
            // Petit triangle doré (▶), lissé.
            _triangle = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float edge = Mathf.Min(px - 4f, Mathf.Min((py - 2f) - (px - 4f) * 0.5f, (30f - py) - (px - 4f) * 0.5f));
                _triangle.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edge + 0.5f)));
            }
            _triangle.Apply();
            // Losange du filet doré.
            _diamond = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                _diamond.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((15.5f - Mathf.Abs(x - 15.5f) - Mathf.Abs(y - 15.5f)) * 0.8f)));
            _diamond.Apply();
            // Masque rond du portrait : opaque autour du cercle (couleur du badge), transparent dedans.
            _portraitMask = new Texture2D(128, 128, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var badge = BadgeFill;
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float d = Mathf.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f));
                _portraitMask.SetPixel(x, y, new Color(badge.r, badge.g, badge.b, Mathf.Clamp01(d - 62.5f)));
            }
            _portraitMask.Apply();
        }

        static readonly Color BadgeFill = new(0.085f, 0.06f, 0.047f, 1f);

        // ------------------------------------------------------------------
        // Dessin
        // ------------------------------------------------------------------

        void DrawMainMenu(float w, float h)
        {
            EnsureMenuTextures();
            if (_clearFocus) { GUI.FocusControl(null); _clearFocus = false; }
            if (_focusCode && _joinOpen) { GUI.FocusControl("code"); _focusCode = false; }
            _codeFocused = _joinOpen && GUI.GetNameOfFocusedControl() == "code";
            var oldColor = GUI.color;

            // Voiles : à gauche, en bas, vignette.
            GUI.DrawTexture(new Rect(0f, 0f, w * 0.58f, h), _shadeLeft);
            GUI.DrawTexture(new Rect(0f, h - 330f, w, 330f), _shadeBottom);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _vignette);

            // Pendant la transition, tout s'efface en 0,3 s.
            float alpha = _trStart < 0f ? 1f : 1f - Mathf.Clamp01((Time.unscaledTime - _trStart) / 0.3f);
            if (alpha <= 0.001f) { GUI.color = oldColor; return; }
            GUI.color = new Color(1f, 1f, 1f, alpha);
            bool modal = SettingsPanel.IsOpen || ReadingPanel.IsOpen;
            bool interactive = _trStart < 0f && !modal;

            DrawLogo();
            DrawBadge(interactive);
            DrawItems(interactive);
            if (_joinOpen) DrawJoinPanel(interactive);
            DrawNews(w);
            DrawNetworkPill(h, interactive);
            DrawKeyHints(w, h);
            DrawSocial(w, h, interactive);

            GUI.color = oldColor;

            // Options et bestiaire : par-dessus le menu.
            if (SettingsPanel.IsOpen)
            {
                Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.55f));
                EnsureStyles();
                SettingsPanel.Draw(w, h, null, _labelStyle, _menuSmallStyle ??= new GUIStyle(_labelStyle) { fontSize = 16 }, _titleStyle);
            }
            if (ReadingPanel.IsOpen) ReadingPanel.Draw(w, h);
        }

        GUIStyle _menuSmallStyle;

        void DrawLogo()
        {
            const float x = 110f;
            var title = St(CinzelBlack, 92, CRed);
            // Lueur rouge douce, puis le texte.
            foreach (var (text, y) in new[] { ("HÔTEL", 70f), ("DE NUIT", 156f) })
            {
                SpacedGlow(x, y, 120f, text, title, 1f, new Color(CRed.r, CRed.g * 0.6f, CRed.b * 0.6f, 0.035f), 9f);
                title.normal.textColor = CRed;
                Spaced(x, y, 120f, text, title, 1f);
            }

            // Filet doré avec un losange au centre.
            const float fy = 288f;
            Fill(new Rect(x, fy - 0.5f, 125f, 1.2f), new Color(CGold.r, CGold.g, CGold.b, 0.85f));
            Fill(new Rect(x + 151f, fy - 0.5f, 124f, 1.2f), new Color(CGold.r, CGold.g, CGold.b, 0.85f));
            Tex(new Rect(x + 131.5f, fy - 6.5f, 13f, 13f), _diamond, CGold);

            Spaced(x, 303f, 30f, "JEU D'HORREUR COOPÉRATIF", St(CinzelBold, 21, CGold), 9f);
            GUI.Label(new Rect(x, 344f, 700f, 26f), "Une équipe. Une nuit. Un hôtel qui ne vous laissera pas repartir.", St(InterItalic, 17, CMuted));
        }

        void DrawBadge(bool interactive)
        {
            var card = new Rect(110f, 396f, 430f, 86f);
            Rounded(card, new Color(BadgeFill.r, BadgeFill.g, BadgeFill.b, 0.94f), CLine, 6f, 1f);

            // Portrait rond dans la couleur du joueur, bordure or.
            var color = PlayerNetwork.SuitColors[PlayerNetwork.PreferredColor];
            var circle = new Rect(card.x + 18f, card.y + 14f, 58f, 58f);
            Rounded(circle, new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 1f), Color.clear, 29f);
            GUI.BeginGroup(circle);
            UiKit.Mover(new Rect(-17f, 6f, 92f, 168f), color);
            GUI.EndGroup();
            GUI.DrawTexture(circle, _portraitMask);
            Rounded(circle, Color.clear, CGold, 29f, 2f);

            float tx = circle.xMax + 16f;
            var small = St(Inter, 11, CMuted);
            Spaced(tx, card.y + 14f, 16f, "DÉMÉNAGEMENTS NOCTURNES ·", small, 2.6f);
            Spaced(tx, card.y + 29f, 16f, "EMPLOYÉ N° " + EmployeeNumber, small, 2.6f);

            var nameRect = new Rect(tx, card.y + 46f, 250f, 30f);
            var button = new Rect(card.xMax - 92f, card.y + 29f, 72f, 28f);
            if (_editingName)
            {
                var field = new GUIStyle(St(InterSemi, 21, CText)) { padding = new RectOffset(6, 6, 2, 2) };
                field.normal.background = field.focused.background = Texture2D.whiteTexture;
                Rounded(new Rect(nameRect.x - 4f, nameRect.y, nameRect.width, nameRect.height), new Color(0f, 0f, 0f, 0.55f), CGold, 4f);
                GUI.SetNextControlName("pseudo");
                var keep = GUI.backgroundColor;
                GUI.backgroundColor = Color.clear;
                _nameDraft = GUI.TextField(new Rect(nameRect.x - 4f, nameRect.y, nameRect.width, nameRect.height), _nameDraft, 20, field);
                GUI.backgroundColor = keep;
                if (GUI.GetNameOfFocusedControl() != "pseudo") GUI.FocusControl("pseudo");
                var e = Event.current;
                bool submit = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
                if (SmallButton(button, "OK", interactive) || submit) CommitName();
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { _editingName = false; e.Use(); }
            }
            else
            {
                GUI.Label(nameRect, LocalPlayerName, St(InterSemi, 21, CText));
                if (SmallButton(button, "Modifier", interactive))
                {
                    _editingName = true;
                    _nameDraft = LocalPlayerName;
                }
            }
        }

        void CommitName()
        {
            string name = _nameDraft.Trim();
            if (name.Length > 0)
            {
                LocalPlayerName = name;
                PlayerPrefs.SetString("hdn_pseudo", name);
                PlayerPrefs.Save();
            }
            _editingName = false;
            GUI.FocusControl(null);
        }

        /// <summary>Numéro d'employé tiré une fois pour toutes sur ce PC.</summary>
        static int EmployeeNumber
        {
            get
            {
                if (!PlayerPrefs.HasKey("hdn_employe")) PlayerPrefs.SetInt("hdn_employe", Random.Range(100, 1000));
                return PlayerPrefs.GetInt("hdn_employe");
            }
        }

        bool SmallButton(Rect r, string text, bool interactive, bool enabled = true)
        {
            bool over = interactive && enabled && r.Contains(Event.current.mousePosition);
            Rounded(r, over ? new Color(CGold.r, CGold.g, CGold.b, 0.18f) : new Color(0f, 0f, 0f, 0.25f),
                new Color(CGold.r, CGold.g, CGold.b, enabled ? (over ? 0.9f : 0.55f) : 0.2f), 4f);
            GUI.Label(r, text, St(Inter, 14, enabled ? (over ? CText : CGold) : new Color(CMuted.r, CMuted.g, CMuted.b, 0.5f), TextAnchor.MiddleCenter));
            return interactive && enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        string Description(MenuItemId id) => id switch
        {
            MenuItemId.Create => SteamPlatform.Ready && !PreferLocal
                ? "Ouvre ton camion et invite jusqu'à 3 amis Steam. Seul, c'est aussi ici."
                : "Ouvre ton camion : tes amis te rejoignent avec un code. Seul, c'est aussi ici.",
            MenuItemId.Join => "Entre le code donné par ton ami, ou accepte son invitation Steam.",
            MenuItemId.Help => "Le tutoriel en images et toutes les règles du métier.",
            MenuItemId.Bestiary => "Le carnet de l'équipe de nuit : les monstres déjà rencontrés.",
            MenuItemId.Options => "Son, micro, image, luminosité et touches.",
            MenuItemId.Credits => "L'équipe qui fait vivre l'hôtel.",
            _ => "Rentrer chez soi. Pour cette nuit.",
        };

        void DrawItems(bool interactive)
        {
            if (PreviewSelected >= 0) _selected = PreviewSelected;
            const float x = 152f;
            float y = 530f; // centre de la ligne
            var mouse = Event.current.mousePosition;
            bool mouseMoved = (mouse - _lastMouse).sqrMagnitude > 0.5f;
            if (Event.current.type == EventType.Repaint) _lastMouse = mouse;

            for (int i = 0; i < Items.Length; i++)
            {
                var (id, label, small) = Items[i];
                if (small && !Items[i - 1].small)
                {
                    // Filet de séparation avant Crédits / Quitter (41 px sous le dernier grand bouton).
                    float line = y - 17f;
                    Fill(new Rect(x, line, 330f, 1f), new Color(CLine.r, CLine.g, CLine.b, 0.9f));
                    y = line + 34f;
                }
                int size = small ? 24 : 30;
                float rowH = small ? 40f : 48f;
                var row = new Rect(x - 40f, y - rowH / 2f, 520f, rowH);
                bool selected = i == _selected && (_editingName == false);

                if (interactive && mouseMoved && row.Contains(mouse) && _selected != i && !_editingName)
                {
                    _selected = i;
                    PlayUi(MenuSounds.Click(), 0.5f);
                }

                var style = St(CinzelBold, size, small ? new Color(CMuted.r, CMuted.g, CMuted.b, 0.9f) : CItem);
                float textY = y - size * 0.72f;
                if (selected)
                {
                    float tw = Spaced(x, textY, size * 1.5f, label, style, 3f, false);
                    Tex(new Rect(x - 6f, y - rowH / 2f, Mathf.Max(360f, tw + 120f), rowH), _sweep, new Color(CGold.r, CGold.g, CGold.b, 0.16f));
                    Fill(new Rect(x - 7f, y - rowH / 2f + 2f, 2.5f, rowH - 4f), CGold);
                    Tex(new Rect(x - 38f, y - 8f, 16f, 16f), _triangle, CGold);
                    SpacedGlow(x, textY, size * 1.5f, label, style, 3f, new Color(CGold.r, CGold.g, CGold.b, 0.045f), 6f);
                    style.normal.textColor = Color.white;
                }
                Spaced(x, textY, size * 1.5f, label, style, 3f);

                if (interactive && GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    _selected = i;
                    Activate(id);
                }

                if (selected)
                {
                    // Ligne de description juste en dessous.
                    var desc = St(Inter, 15, CMuted, TextAnchor.UpperLeft, true);
                    GUI.Label(new Rect(x, y + rowH / 2f + 4f, 400f, 44f), Description(id), desc);
                    y += small ? 34f : 55f;
                }
                y += small ? 51f : 58f;
            }
        }

        void DrawJoinPanel(bool interactive)
        {
            var panel = new Rect(620f, 590f, 440f, 236f);
            Rounded(panel, new Color(BadgeFill.r, BadgeFill.g, BadgeFill.b, 0.95f), new Color(CGold.r, CGold.g, CGold.b, 0.6f), 6f);
            Spaced(panel.x + 24f, panel.y + 16f, 20f, "CODE DE LA PARTIE", St(Inter, 12, CGold), 3f);
            var field = new GUIStyle(St(CinzelBold, 32, CText, TextAnchor.MiddleCenter));
            Rounded(new Rect(panel.x + 24f, panel.y + 44f, 392f, 60f), new Color(0f, 0f, 0f, 0.45f), CLine, 4f);
            GUI.SetNextControlName("code");
            _codeText = GUI.TextField(new Rect(panel.x + 24f, panel.y + 44f, 392f, 60f), _codeText, 21, field).ToUpperInvariant();
            var e = Event.current;
            bool submit = GUI.GetNameOfFocusedControl() == "code" && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            GUI.Label(new Rect(panel.x + 24f, panel.y + 112f, 392f, 50f),
                SteamPlatform.Ready ? "7 caractères ou une adresse IP. Sur Steam, accepte simplement l'invitation de ton ami."
                                    : "7 caractères, donnés par l'hôte. Une adresse IP marche aussi.",
                St(Inter, 14, CMuted, TextAnchor.UpperLeft, true));
            var connect = new Rect(panel.x + 24f, panel.y + 168f, 392f, 48f);
            bool over = interactive && connect.Contains(e.mousePosition);
            Rounded(connect, over ? CGold : new Color(CRed.r, CRed.g, CRed.b, 0.85f), Color.clear, 4f);
            var label = St(CinzelBold, 20, over ? CBack : CText);
            float lw = Spaced(0f, 0f, 0f, "SE CONNECTER", label, 3f, false);
            Spaced(connect.center.x - lw / 2f, connect.y + 9f, 30f, "SE CONNECTER", label, 3f);
            if ((interactive && GUI.Button(connect, GUIContent.none, GUIStyle.none)) || (interactive && submit))
            {
                string code = _codeText;
                if (!JoinCode.TryDecode(code, out _, out _)) { _status = "Code invalide : vérifie les 7 caractères."; return; }
                BeginTransition(() => JoinWithCode(code));
            }
        }

        void DrawNews(float w)
        {
            var news = MenuNews.Current;
            if (news.entries == null || news.entries.Length == 0) return;
            if (Time.unscaledTime - _newsStart > 8f) { _newsStart = Time.unscaledTime; _newsIndex = (_newsIndex + 1) % news.entries.Length; }
            _newsIndex %= news.entries.Length;
            var entry = news.entries[_newsIndex];

            var card = new Rect(w - 450f, 70f, 380f, 154f);
            Rounded(card, new Color(0.06f, 0.045f, 0.035f, 0.72f), new Color(CGold.r, CGold.g, CGold.b, 0.45f), 6f);
            Spaced(card.x + 21f, card.y + 22f, 16f, "DERNIÈRE MISE À JOUR", St(Inter, 11, CGold), 3.2f);
            Spaced(card.x + 21f, card.y + 46f, 28f, entry.title.ToUpperInvariant(), St(CinzelBold, 19, CText), 0.6f);
            GUI.Label(new Rect(card.x + 21f, card.y + 78f, card.width - 42f, 44f), entry.text, St(Inter, 14, CMuted, TextAnchor.UpperLeft, true));
            for (int i = 0; i < news.entries.Length; i++)
            {
                var dot = new Rect(card.x + 21f + i * 28f, card.yMax - 22f, 21f, 3f);
                Fill(dot, i == _newsIndex ? CGold : new Color(CLine.r, CLine.g, CLine.b, 1f));
                var hit = new Rect(dot.x, dot.y - 8f, dot.width, 19f);
                if (GUI.Button(hit, GUIContent.none, GUIStyle.none)) { _newsIndex = i; _newsStart = Time.unscaledTime; }
            }
        }

        void DrawNetworkPill(float h, bool interactive)
        {
            bool steam = PreviewNetwork >= 0 ? PreviewNetwork == 1 : SteamPlatform.Ready && !PreferLocal;
            int friends = PreviewNetwork == 1 ? 3 : SteamPlatform.FriendsOnline;
            string text = steam
                ? "Steam connecté · " + (friends == 0 ? "aucun ami en ligne" : friends == 1 ? "1 ami en ligne" : friends + " amis en ligne")
                : "Mode local (LAN)";
            var style = St(Inter, 14, steam ? new Color(0.78f, 0.93f, 0.78f) : new Color(1f, 0.85f, 0.65f));
            float tw = style.CalcSize(new GUIContent(text)).x;
            var pill = new Rect(110f, h - 86f, tw + 52f, 32f);
            var tint = steam ? CGreen : COrange;
            Rounded(pill, new Color(tint.r * 0.18f, tint.g * 0.18f, tint.b * 0.18f, 0.85f), new Color(tint.r, tint.g, tint.b, 0.45f), 16f);
            Rounded(new Rect(pill.x + 14f, pill.center.y - 4f, 8f, 8f), tint, Color.clear, 4f);
            GUI.Label(new Rect(pill.x + 30f, pill.y, tw + 10f, pill.height), text, style);

            bool over = PreviewNetwork < 0 && pill.Contains(Event.current.mousePosition);
            if (over || PreviewNetwork == 0)
            {
                string tip = !SteamPlatform.Ready ? "Lance Steam pour jouer avec tes amis"
                    : steam ? "Clique pour jouer en réseau local (LAN)" : "Clique pour repasser sur Steam";
                if (PreviewNetwork == 0) tip = "Lance Steam pour jouer avec tes amis";
                var tipStyle = St(Inter, 13, CText);
                float tipW = tipStyle.CalcSize(new GUIContent(tip)).x + 24f;
                var tipRect = new Rect(pill.x, pill.y - 40f, tipW, 30f);
                Rounded(tipRect, new Color(0.04f, 0.03f, 0.025f, 0.95f), CLine, 4f);
                GUI.Label(new Rect(tipRect.x + 12f, tipRect.y, tipW, 30f), tip, tipStyle);
            }
            if (interactive && SteamPlatform.Ready && GUI.Button(pill, GUIContent.none, GUIStyle.none)) PreferLocal = !PreferLocal;

            if (!string.IsNullOrEmpty(_status))
                GUI.Label(new Rect(pill.xMax + 18f, pill.y, 700f, pill.height), _status, St(InterItalic, 15, CText));

            var news = MenuNews.Current;
            string version = string.IsNullOrEmpty(news.version) ? "v" + Application.version : news.version;
            GUI.Label(new Rect(110f, h - 42f, 600f, 20f), version + " · en développement · " + news.release, St(Inter, 12, new Color(CMuted.r, CMuted.g, CMuted.b, 0.8f)));
        }

        void DrawKeyHints(float w, float h)
        {
            bool pad = _usingPad;
            var label = St(Inter, 14, new Color(CMuted.r, CMuted.g, CMuted.b, 0.9f));
            var key = St(InterSemi, 14, CText, TextAnchor.MiddleCenter);
            var parts = pad
                ? new[] { ("↑", "", false), ("↓", "naviguer", false), ("A", "valider", true), ("B", "retour", true) }
                : new[] { ("↑", "", false), ("↓", "naviguer", false), ("Entrée", "valider", false), ("Échap", "retour", false) };

            // Largeur totale, pour centrer.
            float total = 0f;
            foreach (var (k, l, round) in parts)
            {
                total += (round ? 24f : Mathf.Max(24f, key.CalcSize(new GUIContent(k)).x + 14f)) + 8f;
                if (l.Length > 0) total += label.CalcSize(new GUIContent(l)).x + 26f;
            }
            float x = w / 2f - total / 2f, y = h - 80f;
            foreach (var (k, l, round) in parts)
            {
                float kw = round ? 24f : Mathf.Max(24f, key.CalcSize(new GUIContent(k)).x + 14f);
                var cap = new Rect(x, y + 2f, kw, 24f);
                if (round)
                {
                    var c = k == "A" ? new Color(0.36f, 0.72f, 0.35f) : new Color(0.82f, 0.3f, 0.26f);
                    Rounded(cap, new Color(c.r, c.g, c.b, 0.25f), c, 12f, 1.5f);
                }
                else Rounded(cap, new Color(0f, 0f, 0f, 0.35f), new Color(CText.r, CText.g, CText.b, 0.45f), 4f);
                GUI.Label(cap, k, key);
                x += kw + 8f;
                if (l.Length > 0)
                {
                    float lw = label.CalcSize(new GUIContent(l)).x;
                    GUI.Label(new Rect(x, y, lw + 4f, 28f), l, label);
                    x += lw + 8f;
                    if (l != "retour") GUI.Label(new Rect(x, y, 10f, 28f), "·", label);
                    x += 18f;
                }
            }
        }

        void DrawSocial(float w, float h, bool interactive)
        {
            var news = MenuNews.Current;
            var links = new[] { ("Discord", news.discord) };
            float x = w - 70f;
            foreach (var (name, url) in links)
            {
                float bw = St(Inter, 14, CText).CalcSize(new GUIContent(name)).x + 30f;
                x -= bw;
                var r = new Rect(x, h - 86f, bw, 32f);
                bool enabled = !string.IsNullOrEmpty(url);
                if (SmallButton(r, name, interactive, enabled)) Application.OpenURL(url);
                if (!enabled && PreviewNetwork < 0 && r.Contains(Event.current.mousePosition))
                    GUI.Label(new Rect(r.x - 20f, r.y - 30f, bw + 40f, 24f), "Bientôt", St(Inter, 13, CMuted, TextAnchor.MiddleCenter));
                x -= 10f;
            }
        }

        // ------------------------------------------------------------------
        // Actions, clavier et manette
        // ------------------------------------------------------------------

        void Activate(MenuItemId id)
        {
            if (_trStart >= 0f) return;
            PlayUi(MenuSounds.Clac(), 0.7f);
            switch (id)
            {
                case MenuItemId.Create:
                    _joinOpen = false;
                    BeginTransition(Host);
                    break;
                case MenuItemId.Join:
                    _joinOpen = !_joinOpen;
                    _focusCode = _joinOpen;
                    break;
                case MenuItemId.Help:
                    _joinOpen = false;
                    OpenHelp();
                    break;
                case MenuItemId.Bestiary:
                    _joinOpen = false;
                    ReadingPanel.Open(LoreKind.Carnet);
                    break;
                case MenuItemId.Options:
                    _joinOpen = false;
                    SettingsPanel.IsOpen = true;
                    break;
                case MenuItemId.Credits:
                    _showCredits = true;
                    break;
                default:
                    Quit();
                    break;
            }
        }

        void PlayUi(AudioClip clip, float volume)
        {
            if (_uiAudio == null)
            {
                _uiAudio = gameObject.AddComponent<AudioSource>();
                _uiAudio.playOnAwake = false;
                _uiAudio.spatialBlend = 0f;
                if (Voice.GameMixer.Available) _uiAudio.outputAudioMixerGroup = Voice.GameMixer.GameGroup;
            }
            _uiAudio.PlayOneShot(clip, volume);
        }

        /// <summary>Clavier et manette au menu principal (la souris est gérée dans OnGUI).</summary>
        void UpdateMainMenuInput()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            // L'aide affiche les touches de la manette seulement quand on s'en sert vraiment
            // (Windows expose parfois une manette virtuelle : sa simple présence ne suffit pas).
            if (pad != null && (pad.buttonSouth.isPressed || pad.buttonEast.isPressed
                || pad.dpad.ReadValue().sqrMagnitude > 0.25f || pad.leftStick.ReadValue().sqrMagnitude > 0.25f || pad.startButton.isPressed))
                _usingPad = true;
            if ((kb != null && kb.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f))
                _usingPad = false;
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);

            if (ReadingPanel.IsOpen) { if (back) ReadingPanel.Close(); return; }
            if (SettingsPanel.IsOpen) { if (back && !SettingsPanel.WaitingForKey) SettingsPanel.Close(); return; }
            if (_showHelp || _showCredits || _editingName || _trStart >= 0f) return;
            if (back && _joinOpen) { _joinOpen = false; _clearFocus = true; return; }

            int dir = 0;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame) dir = -1;
                if (kb.downArrowKey.wasPressedThisFrame) dir = 1;
            }
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame) dir = -1;
                if (pad.dpad.down.wasPressedThisFrame) dir = 1;
                float stick = pad.leftStick.ReadValue().y;
                if (Mathf.Abs(stick) < 0.5f) _stickRepeat = 0f;
                else if (Time.unscaledTime >= _stickRepeat)
                {
                    dir = stick > 0f ? -1 : 1;
                    _stickRepeat = Time.unscaledTime + 0.25f;
                }
            }
            // Le champ du code a le clavier : les flèches n'y font rien.
            if (_joinOpen && _codeFocused) dir = 0;
            if (dir != 0)
            {
                _selected = (_selected + dir + Items.Length) % Items.Length;
                PlayUi(MenuSounds.Click(), 0.5f);
            }

            bool ok = (kb != null && !(_joinOpen && _codeFocused) &&
                       (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                      || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (ok) Activate(Items[_selected].id);
        }

        // ------------------------------------------------------------------
        // Transition : le menu s'efface, la caméra entre dans le camion, puis on arrive au lobby
        // ------------------------------------------------------------------

        void BeginTransition(System.Action action)
        {
            if (_trStart >= 0f) return;
            _status = "";
            _trStart = Time.unscaledTime;
            MovingTruck.SkipNextArrivalCinematic = true; // on arrive directement dans le camion
            _trAction = action;
            _trActedAt = _trArrivedAt = -1f;
            _clearFocus = true;
        }

        void UpdateTransition()
        {
            if (_trStart < 0f) return;
            float t = Time.unscaledTime - _trStart;
            if (t >= 0.3f && MenuCamera.FlyProgress < 0f && _trActedAt < 0f) MenuCamera.FlyIn(1.5f);
            if (t >= 1.8f && _trActedAt < 0f)
            {
                _trActedAt = Time.unscaledTime;
                _trAction?.Invoke();
            }
            if (_trActedAt < 0f) return;

            // Arrivé : le joueur est dans le camion du lobby.
            if (_trArrivedAt < 0f && PlayerNetwork.Local != null) _trArrivedAt = Time.unscaledTime;
            bool failed = !_nm.IsClient && !_nm.IsServer && Time.unscaledTime - _trActedAt > 0.3f;
            bool tooLong = _trArrivedAt < 0f && Time.unscaledTime - _trActedAt > 10f;
            if (failed || tooLong)
            {
                // Connexion impossible : retour à la rue, le message reste affiché.
                if (tooLong && (_nm.IsClient || _nm.IsServer)) _nm.Shutdown();
                if (string.IsNullOrEmpty(_status)) _status = "Connexion impossible.";
                MovingTruck.SkipNextArrivalCinematic = false;
                MenuCamera.ResetView();
                _trStart = -1f;
                return;
            }
            if (_trArrivedAt > 0f && Time.unscaledTime - _trArrivedAt > 0.8f) _trStart = -1f;
        }

        /// <summary>Fondu au noir de la fin de la transition (au-dessus de tout, même du lobby qui apparaît).</summary>
        void DrawTransitionFade(float w, float h)
        {
            if (_trStart < 0f) return;
            float t = Time.unscaledTime - _trStart;
            float a = Mathf.Clamp01((t - 1.45f) / 0.35f);
            if (_trArrivedAt > 0f) a = 1f - Mathf.Clamp01((Time.unscaledTime - _trArrivedAt - 0.15f) / 0.6f);
            if (a <= 0f) return;
            Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, a));
        }
    }
}
