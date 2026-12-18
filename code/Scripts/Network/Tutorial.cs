using System;
using System.Collections.Generic;
using System.Globalization;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.Network
{
    /// <summary>
    /// Page « Tutoriel » (menu principal et menu Échap) : le principe du jeu en quelques pages,
    /// chacune avec une vraie image du Level 1, des flèches qui montrent les choses importantes
    /// et une explication à côté. Les images et la position des repères viennent de Resources/Tutoriel
    /// (menu « Hotel de Nuit > Tutoriel > Prendre les images du tutoriel »).
    /// Flèches ← → du clavier ou boutons pour tourner les pages.
    /// </summary>
    public static class Tutorial
    {
        static int _page;
        static readonly Dictionary<string, Texture2D> Images = new();
        static Dictionary<string, Vector2> _marks;
        static Texture2D _ring;
        static GUIStyle _title, _sub, _text, _callout, _button, _mock, _mockCenter, _missing;

        static readonly Color Background = new(0.04f, 0.03f, 0.03f, 0.98f);
        static readonly Color Gold = new(1f, 0.8f, 0.35f);
        static readonly Color Panel = new(0.1f, 0.07f, 0.06f, 0.96f);

        // Le HUD du jeu est dessiné sur un écran virtuel de 1920×1080 : les schémas reprennent ses vraies positions.
        const float HudW = 1920f, HudH = 1080f;

        struct Page
        {
            public string title, image, text;
            public Action<Rect> overlay;
        }

        static Page[] _pages;

        /// <summary>Repart de la 1re page (et relit les touches, si le joueur les a changées).</summary>
        public static void Open()
        {
            _page = 0;
            _pages = null;
        }

        static string K(GameAction action) => "<color=#FFCC59><b>" + KeyBindings.KeyName(action) + "</b></color>";

        static Page[] BuildPages() => new[]
        {
            new Page
            {
                title = "Bienvenue à l'Hôtel de Nuit", image = "spawn",
                text = "Vous êtes une équipe de <b>1 à 4 récupérateurs</b> envoyés la nuit dans un vieil hôtel hanté.\n\n" +
                       "Le principe :\n" +
                       "1.  Entrer dans l'hôtel et le <b>fouiller</b>.\n" +
                       "2.  Ramener le <b>butin</b> dans le chariot.\n" +
                       "3.  Trouver les <b>3 bouts de carte</b> de l'étage.\n" +
                       "4.  Revenir ici et tirer le <b>levier</b>.\n" +
                       "5.  Vendre le butin à la <b>boutique</b>, s'équiper, et descendre plus loin.\n\n" +
                       "Et surtout : <b>revenir vivants</b>. L'hôtel n'est pas vide.",
                overlay = r =>
                {
                    Callout(r, At(r, "spawn", "porte", new Vector2(0.5f, 0.45f)), new Vector2(0.02f, -0.3f), "L'hôtel : on fouille à l'intérieur");
                    Callout(r, At(r, "spawn", "levier", new Vector2(0.25f, 0.6f)), new Vector2(-0.08f, 0.25f), "Le levier de départ");
                    Callout(r, At(r, "spawn", "chariot", new Vector2(0.75f, 0.7f)), new Vector2(0.06f, 0.18f), "Le chariot de l'équipe");
                },
            },
            new Page
            {
                title = "L'écran de jeu", image = "couloir",
                text = "Tout ce qu'il faut surveiller pendant la fouille :\n\n" +
                       "•  <b>La carte</b> (en haut à gauche) : noire au début, chaque pièce apparaît quand quelqu'un y entre.\n" +
                       "•  <b>Le carré jaune</b> : les bouts de carte déjà ramenés au spawn.\n" +
                       "•  <b>Tab (maintenu)</b> : l'étage, la caisse, le chariot, les missions bonus et les dernières annonces en entier.\n" +
                       "•  <b>Vie et endurance</b> : courir vide l'endurance.\n" +
                       "•  <b>L'équipement</b> : touches 1 à 4 ou molette.\n" +
                       "•  <b>Le bruit</b> (en bas à droite) : les barres s'allument du vert au rouge quand tu parles, cours ou fais tomber un objet. " +
                       "Plus il y a de barres, plus les monstres t'entendent de loin. Accroupi, tes pas ne font aucun bruit.",
                overlay = r =>
                {
                    MockHud(r, true, true);
                    Callout(r, V(r, 175f, 175f), new Vector2(0.2f, 0.08f), "La carte");
                    Callout(r, V(r, 140f, 375f), new Vector2(0.3f, 0.02f), "Étage, argent, chariot");
                    Callout(r, V(r, 1815f, 70f), new Vector2(-0.32f, 0f), "Bouts de carte ramenés");
                    Callout(r, V(r, 1675f, 200f), new Vector2(-0.12f, 0.16f), "Missions bonus");
                    Callout(r, V(r, 150f, 975f), new Vector2(0.1f, -0.16f), "Vie et endurance");
                    Callout(r, V(r, 960f, 1000f), new Vector2(0f, -0.2f), "Ton équipement (1 à 4)");
                    Callout(r, V(r, 1785f, 961f), new Vector2(-0.1f, -0.2f), "Le bruit que tu fais");
                },
            },
            new Page
            {
                title = "Fouiller les coffres", image = "coffre",
                text = "Coffres, malles, valises et coffres-forts sont cachés dans toutes les pièces.\n\n" +
                       "Regarde-en un et appuie sur " + K(GameAction.Utiliser) + " pour l'ouvrir : il contient du <b>butin</b>, " +
                       "parfois un <b>bout de carte</b> ou un <b>objet maudit</b> (rare et très cher).\n\n" +
                       "Quand tu peux utiliser quelque chose, le texte <b>[E]</b> apparaît au centre de l'écran.\n\n" +
                       "Certaines portes sont fermées à clé : les clés se trouvent aussi en fouillant.",
                overlay = r =>
                {
                    MockPrompt(r, "Ouvrir le coffre");
                    Callout(r, At(r, "coffre", "coffre", new Vector2(0.4f, 0.65f)), new Vector2(-0.18f, -0.3f), "Un coffre : " + KeyBindings.KeyName(GameAction.Utiliser) + " pour l'ouvrir");
                },
            },
            new Page
            {
                title = "Ramener le butin au chariot", image = "chariot",
                text = "Le butin se ramasse avec " + K(GameAction.Utiliser) + " et se porte à la main.\n\n" +
                       "Va jusqu'au <b>chariot</b> et appuie sur " + K(GameAction.Utiliser) + " pour le déposer dedans. " +
                       "Tu peux aussi <b>pousser le chariot</b> pour le rapprocher.\n\n" +
                       "•  " + K(GameAction.Lacher) + " lâche l'objet, " + K(GameAction.Lancer) + " le lance (pour faire diversion).\n" +
                       "•  Les objets <b>FRAGILES</b> perdent de la valeur s'ils tombent ou si tu es blessé en les portant.\n" +
                       "•  Le chariot a une limite de poids.\n" +
                       "•  Si toute l'équipe meurt, le chariot est perdu !",
                overlay = r => Callout(r, At(r, "chariot", "chariot", new Vector2(0.55f, 0.6f)), new Vector2(-0.22f, -0.3f), "Dépose le butin ici"),
            },
            new Page
            {
                title = "Les bouts de carte", image = "spawn",
                text = "Chaque étage cache <b>3 bouts de carte</b> dans ses coffres.\n\n" +
                       "Un bout de carte trouvé doit être <b>ramené au spawn</b> (devant l'hôtel) : le carré jaune passe alors à 1/3, 2/3, 3/3.\n\n" +
                       "Carte complète = <b>l'étage suivant est débloqué</b>. Sinon, on refait une fouille du même étage.\n\n" +
                       "Si tu meurs en portant un bout de carte, il tombe au sol : un ami peut le récupérer.",
                overlay = r =>
                {
                    MockHud(r, false, false);
                    Callout(r, V(r, 1815f, 70f), new Vector2(-0.24f, 0.18f), "1/3 : un bout de carte ramené");
                    Callout(r, At(r, "spawn", "porte", new Vector2(0.5f, 0.45f)), new Vector2(-0.2f, 0.25f), "Le spawn, devant l'hôtel");
                },
            },
            new Page
            {
                title = "La lampe torche", image = "couloir_noir",
                text = "Quand le courant saute, il fait noir. Appuie sur " + K(GameAction.Lampe) + " pour allumer ou éteindre ta lampe.\n\n" +
                       "•  La <b>batterie</b> se vide quand la lampe est allumée : éteins-la quand tu n'en as pas besoin.\n" +
                       "•  Batterie faible : la lumière faiblit et grésille.\n" +
                       "•  Des <b>piles</b> s'achètent à la boutique.\n" +
                       "•  Attention : une lampe allumée se voit de loin, les monstres aussi la voient.",
                overlay = r =>
                {
                    MockBattery(r);
                    Callout(r, new Vector2(r.x + r.width * 0.5f, r.y + r.height * 0.6f), new Vector2(0.2f, -0.25f), "Le faisceau : " + KeyBindings.KeyName(GameAction.Lampe));
                    Callout(r, V(r, 100f, 1047f), new Vector2(0.14f, -0.14f), "La batterie de la lampe");
                },
            },
            new Page
            {
                title = "Se cacher", image = "armoire",
                text = "Armoires, placards et grands meubles servent de <b>cachettes</b>.\n\n" +
                       "Appuie sur " + K(GameAction.Utiliser) + " devant une armoire pour entrer dedans : tu regardes dehors entre les lattes. " +
                       "Encore " + K(GameAction.Utiliser) + " pour sortir.\n\n" +
                       "Caché, les monstres <b>ne te voient plus</b>... mais ils t'<b>entendent</b> encore : reste silencieux.\n\n" +
                       "Accroupi (" + K(GameAction.Accroupir) + "), tu ne fais presque aucun bruit.",
                overlay = r =>
                {
                    MockPrompt(r, "Se cacher dans l'armoire");
                    Callout(r, At(r, "armoire", "armoire", new Vector2(0.6f, 0.45f)), new Vector2(-0.3f, -0.12f), "Une cachette");
                },
            },
            new Page
            {
                title = "Partir : le levier", image = "levier",
                text = "Quand l'équipe a fini de fouiller, tout le monde revient au <b>spawn</b> avec le chariot.\n\n" +
                       "Le <b>voyant</b> est rouge tant qu'il manque quelqu'un, vert quand tout le monde est là.\n\n" +
                       "Tire alors le <b>levier</b> avec " + K(GameAction.Utiliser) + " : le butin du chariot est vendu, " +
                       "les missions réussies sont payées, et l'équipe part à la boutique.\n\n" +
                       "Les morts reviennent à la vie à la boutique.",
                overlay = r =>
                {
                    Callout(r, At(r, "levier", "levier", new Vector2(0.5f, 0.3f)), new Vector2(-0.25f, -0.12f), "Le levier : " + KeyBindings.KeyName(GameAction.Utiliser));
                    Callout(r, At(r, "levier", "voyant", new Vector2(0.55f, 0.45f)), new Vector2(0.22f, 0.12f), "Voyant : rouge = il manque quelqu'un, vert = prêt");
                },
            },
            new Page
            {
                title = "La boutique", image = "boutique",
                text = "Entre deux fouilles, l'équipe passe à la <b>boutique</b>. L'argent est commun à toute l'équipe.\n\n" +
                       "Parle aux vendeurs pour acheter :\n" +
                       "•  une <b>lampe torche</b> et des <b>piles</b>,\n" +
                       "•  un <b>talkie-walkie</b> (pour parler à toute l'équipe, de partout),\n" +
                       "•  une <b>épée</b> ou un <b>bâton</b> pour repousser les monstres,\n" +
                       "•  des améliorations.\n\n" +
                       "Puis on repart : même étage si la carte n'est pas complète, étage suivant sinon.",
                overlay = r => Callout(r, At(r, "boutique", "vendeur", new Vector2(0.5f, 0.45f)), new Vector2(0.2f, 0.25f), "Les vendeurs"),
            },
        };

        /// <summary>Dessine le tutoriel. Renvoie true quand le joueur le ferme.</summary>
        public static bool Draw(float w, float h)
        {
            EnsureStyles();
            _pages ??= BuildPages();
            _page = Mathf.Clamp(_page, 0, _pages.Length - 1);
            var page = _pages[_page];

            var e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.RightArrow && _page < _pages.Length - 1) { _page++; e.Use(); }
                else if (e.keyCode == KeyCode.LeftArrow && _page > 0) { _page--; e.Use(); }
            }

            Fill(new Rect(0f, 0f, w, h), Background);
            GUI.Label(new Rect(40f, 22f, w - 300f, 54f), page.title.ToUpper(), _title);
            GUI.Label(new Rect(42f, 74f, w - 300f, 28f), $"TUTORIEL · {_page + 1}/{_pages.Length}", _sub);
            bool close = GUI.Button(new Rect(w - 200f, 28f, 160f, 46f), "Retour", _button);

            float top = 115f, bottom = h - 100f;
            if (page.image != null)
            {
                // L'image à gauche (16/9), l'explication à droite.
                float imgW = Mathf.Min(w - 80f - 470f, (bottom - top) * 16f / 9f);
                var img = new Rect(40f, top, imgW, imgW * 9f / 16f);
                var tex = Image(page.image);
                if (tex != null) GUI.DrawTexture(img, tex, ScaleMode.StretchToFill);
                else
                {
                    Fill(img, new Color(0.12f, 0.1f, 0.1f));
                    GUI.Label(img, "Image manquante : Hotel de Nuit > Tutoriel > Prendre les images du tutoriel", _missing);
                }
                Border(img, Gold, 2f);
                page.overlay?.Invoke(img);

                var panel = new Rect(img.xMax + 30f, top, w - img.xMax - 70f, img.height);
                Fill(panel, Panel);
                Fill(new Rect(panel.x, panel.y, 4f, panel.height), Gold);
                GUI.Label(new Rect(panel.x + 26f, panel.y + 22f, panel.width - 46f, panel.height - 40f), page.text, _text);
            }
            else
            {
                var area = new Rect(40f, top, w - 80f, bottom - top);
                GUI.Label(new Rect(area.x, area.y, area.width, 70f), page.text, _text);
                page.overlay?.Invoke(new Rect(area.x, area.y + 90f, area.width, area.height - 90f));
            }

            // Navigation : précédent, points des pages, suivant / terminer.
            float ny = h - 78f;
            if (_page > 0 && GUI.Button(new Rect(w / 2f - 420f, ny, 220f, 50f), "◀  Précédent", _button)) _page--;
            bool last = _page == _pages.Length - 1;
            if (GUI.Button(new Rect(w / 2f + 200f, ny, 220f, 50f), last ? "Terminer" : "Suivant  ▶", _button))
            {
                if (last) { close = true; _page = 0; }
                else _page++;
            }
            float dotsW = _pages.Length * 22f;
            for (int i = 0; i < _pages.Length; i++)
            {
                var dot = new Rect(w / 2f - dotsW / 2f + i * 22f + 5f, ny + 19f, 12f, 12f);
                Fill(dot, i == _page ? Gold : new Color(1f, 1f, 1f, 0.25f));
                if (GUI.Button(dot, GUIContent.none, GUIStyle.none)) _page = i;
            }
            return close;
        }

        // ------------------------------------------------------------------
        // Flèches et bulles
        // ------------------------------------------------------------------

        /// <summary>Une bulle de texte (décalée de « offset », en fraction de l'image) reliée par une flèche à « target ».</summary>
        static void Callout(Rect img, Vector2 target, Vector2 offset, string label)
        {
            var size = _callout.CalcSize(new GUIContent(label)) + new Vector2(28f, 14f);
            var center = target + new Vector2(offset.x * img.width, offset.y * img.height);
            var box = new Rect(center.x - size.x / 2f, center.y - size.y / 2f, size.x, size.y);
            box.x = Mathf.Clamp(box.x, img.x + 8f, img.xMax - box.width - 8f);
            box.y = Mathf.Clamp(box.y, img.y + 8f, img.yMax - box.height - 8f);

            // Cercle qui pulse autour de la chose montrée.
            float pulse = 1f + 0.12f * Mathf.Sin(Time.realtimeSinceStartup * 5f);
            float radius = 26f * pulse;
            var old = GUI.color;
            GUI.color = Gold;
            GUI.DrawTexture(new Rect(target.x - radius, target.y - radius, radius * 2f, radius * 2f), Ring());
            GUI.color = old;

            var dir = target - box.center;
            if (dir.magnitude > radius + 12f)
                Arrow(box.center, target - dir.normalized * (radius + 2f), Gold);

            Fill(box, new Color(0.05f, 0.03f, 0.02f, 0.92f));
            Border(box, Gold, 2f);
            GUI.Label(box, label, _callout);
        }

        static void Arrow(Vector2 from, Vector2 to, Color color)
        {
            var dir = (to - from).normalized;
            var n = new Vector2(-dir.y, dir.x);
            var shadow = new Color(0f, 0f, 0f, 0.6f);
            var s = new Vector2(2f, 2f);
            Line(from + s, to + s, 6f, shadow);
            Line(from, to, 4f, color);
            Line(to, to - dir * 20f + n * 11f, 4f, color);
            Line(to, to - dir * 20f - n * 11f, 4f, color);
        }

        /// <summary>Trait épais de a à b (rotation ajoutée après l'échelle du menu, sinon elle se déforme).</summary>
        static void Line(Vector2 a, Vector2 b, float thickness, Color color)
        {
            var d = b - a;
            float length = d.magnitude;
            if (length < 0.5f) return;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var matrix = GUI.matrix;
            var old = GUI.color;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one);
            GUI.color = color;
            GUI.DrawTexture(new Rect(0f, -thickness / 2f, length, thickness), Texture2D.whiteTexture);
            GUI.matrix = matrix;
            GUI.color = old;
        }

        // ------------------------------------------------------------------
        // Schémas du HUD, posés sur les images aux vraies positions
        // ------------------------------------------------------------------

        static Vector2 V(Rect img, float x, float y) => new(img.x + x / HudW * img.width, img.y + y / HudH * img.height);

        static Rect VR(Rect img, float x, float y, float width, float height)
        {
            var p = V(img, x, y);
            return new Rect(p.x, p.y, width / HudW * img.width, height / HudH * img.height);
        }

        static void MockStyles(Rect img)
        {
            float k = img.height / HudH;
            _mock.fontSize = Mathf.Max(9, Mathf.RoundToInt(20f * k));
            _mockCenter.fontSize = _mock.fontSize;
        }

        static void MockHud(Rect img, bool everything, bool missions)
        {
            MockStyles(img);
            float k = img.height / HudH;

            // Carte : pièces découvertes, le joueur au milieu.
            var map = VR(img, 15f, 15f, 320f, 320f);
            Fill(map, new Color(0f, 0f, 0f, 0.65f));
            Border(map, new Color(Gold.r, Gold.g, Gold.b, 0.6f), 1f);
            var room = new Color(0.55f, 0.5f, 0.42f, 0.8f);
            Fill(VR(img, 145f, 40f, 60f, 270f), room);   // couloir
            Fill(VR(img, 45f, 60f, 95f, 80f), room);     // chambres
            Fill(VR(img, 45f, 150f, 95f, 80f), room);
            Fill(VR(img, 210f, 100f, 95f, 80f), room);
            var me = V(img, 175f, 200f);
            Fill(new Rect(me.x - 4f, me.y - 4f, 8f, 8f), Gold);
            Line(me, me + new Vector2(0f, -14f * k * 2f), 3f, Gold);

            if (everything)
                GUI.Label(VR(img, 20f, 345f, 600f, 110f),
                    "<b>Étage 1</b> · Fouille en cours\nCaisse commune : <b>0 $</b>\nChariot : 240 $ · 18/60 kg", _mock);

            // Carré jaune des bouts de carte.
            var square = VR(img, 1730f, 15f, 170f, 110f);
            Fill(square, new Color(1f, 0.82f, 0.15f, 0.95f));
            var dark = new Color(0.12f, 0.08f, 0.02f);
            var oldColor = _mockCenter.normal.textColor;
            _mockCenter.normal.textColor = dark;
            int big = _mockCenter.fontSize;
            GUI.Label(VR(img, 1730f, 20f, 170f, 24f), "CARTE", _mockCenter);
            _mockCenter.fontSize = Mathf.RoundToInt(big * 1.9f);
            GUI.Label(VR(img, 1730f, 42f, 170f, 50f), "<b>1/3</b>", _mockCenter);
            _mockCenter.fontSize = big;
            _mockCenter.normal.textColor = oldColor;

            if (missions)
            {
                var panel = VR(img, 1450f, 137f, 450f, 126f);
                Fill(panel, new Color(0f, 0f, 0f, 0.6f));
                GUI.Label(VR(img, 1462f, 141f, 440f, 120f),
                    "<b>MISSIONS</b>\n<color=#FFD24A>[...]</color> Ramener 400 $ de butin\n" +
                    "<color=#7CFC7C>[OK]</color> Trouver un objet maudit\n<color=#FFD24A>[...]</color> Personne ne doit mourir", _mock);
            }

            if (!everything) return;
            // Vie et endurance.
            Fill(VR(img, 20f, 960f, 260f, 18f), new Color(0f, 0f, 0f, 0.6f));
            Fill(VR(img, 22f, 962f, 256f, 14f), new Color(0.75f, 0.15f, 0.15f));
            GUI.Label(VR(img, 20f, 928f, 300f, 30f), "Vie 100", _mock);
            Fill(VR(img, 20f, 984f, 260f, 12f), new Color(0f, 0f, 0f, 0.6f));
            Fill(VR(img, 22f, 986f, 180f, 8f), new Color(0.55f, 0.8f, 0.35f));
            // Équipement : 4 emplacements, la lampe sélectionnée.
            string[] slots = { "Lampe torche", "-", "-", "-" };
            for (int i = 0; i < 4; i++)
            {
                var slot = VR(img, 685f + i * 140f, 970f, 130f, 70f);
                Fill(slot, i == 0 ? new Color(0.9f, 0.75f, 0.4f, 0.8f) : new Color(0f, 0f, 0f, 0.55f));
                GUI.Label(slot, $"{i + 1}\n{slots[i]}", _mockCenter);
            }
            // L'indicateur de bruit, comme en jeu (ici : on vient de courir).
            NoiseMeter.Draw(VR(img, 1670f, 930f, NoiseMeter.Width, NoiseMeter.Height), 0.55f);
        }

        static void MockPrompt(Rect img, string action)
        {
            MockStyles(img);
            int size = _mockCenter.fontSize;
            _mockCenter.fontSize = Mathf.RoundToInt(size * 1.3f);
            GUI.Label(VR(img, 510f, 580f, 900f, 60f), "<b>[" + KeyBindings.KeyName(GameAction.Utiliser) + "]</b> " + action, _mockCenter);
            _mockCenter.fontSize = size;
        }

        static void MockBattery(Rect img)
        {
            var bar = VR(img, 20f, 1040f, 160f, 14f);
            Fill(bar, new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(bar.x + 1f, bar.y + 1f, (bar.width - 2f) * 0.65f, bar.height - 2f), new Color(0.9f, 0.85f, 0.6f));
        }

        // ------------------------------------------------------------------
        // Outils
        // ------------------------------------------------------------------

        static Texture2D Image(string name)
        {
            if (Images.TryGetValue(name, out var tex)) return tex;
            tex = Resources.Load<Texture2D>("Tutoriel/" + name);
            Images[name] = tex;
            return tex;
        }

        /// <summary>
        /// Position à l'écran d'un repère photographié avec l'image (sinon « fallback »).
        /// Repères et fallback sont en fraction de l'image (0..1, origine en haut à gauche).
        /// </summary>
        static Vector2 At(Rect img, string image, string name, Vector2 fallback)
        {
            if (_marks == null)
            {
                _marks = new Dictionary<string, Vector2>();
                var file = Resources.Load<TextAsset>("Tutoriel/reperes");
                if (file != null)
                    foreach (var line in file.text.Split('\n'))
                    {
                        var parts = line.Trim().Split(';');
                        if (parts.Length == 4 &&
                            float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                            float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                            _marks[parts[0] + "/" + parts[1]] = new Vector2(x, y);
                    }
            }
            var f = _marks.TryGetValue(image + "/" + name, out var v) ? v : fallback;
            return new Vector2(img.x + f.x * img.width, img.y + f.y * img.height);
        }

        static Texture2D Ring()
        {
            if (_ring != null) return _ring;
            const int size = 128;
            _ring = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 54f) / 6f);
                _ring.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            _ring.Apply();
            return _ring;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Border(Rect r, Color c, float t)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c);
            Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Fill(new Rect(r.x, r.y, t, r.height), c);
            Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold };
            _title.normal.textColor = Gold;
            _sub = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            _sub.normal.textColor = new Color(0.8f, 0.7f, 0.55f);
            _text = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, richText = true };
            _text.normal.textColor = new Color(0.94f, 0.9f, 0.82f);
            _callout = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            _callout.normal.textColor = new Color(1f, 0.92f, 0.75f);
            _button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            _mock = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = false };
            _mock.normal.textColor = Color.white;
            _mockCenter = new GUIStyle(_mock) { alignment = TextAnchor.MiddleCenter };
            _missing = new GUIStyle(_text) { alignment = TextAnchor.MiddleCenter };
        }
    }
}
