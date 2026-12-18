using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.Network
{
    /// <summary>
    /// Onglet « Tout le détail » de la page « Comment jouer » (l'ancienne page « But du jeu ») : l'histoire, le déroulement d'une partie (schéma), ce qu'on cherche,
    /// les missions, les monstres, comment survivre et les touches.
    /// </summary>
    public static class GameGuide
    {
        static Vector2 _scroll;
        static GUIStyle _title, _h2, _text, _cardTitle, _cardText, _key, _button, _arrow;
        static readonly Dictionary<Color, Texture2D> Textures = new();

        static readonly Color Background = new(0.05f, 0.035f, 0.03f, 0.97f);
        static readonly Color Gold = new(1f, 0.8f, 0.35f);
        static readonly Color Yellow = new(0.95f, 0.75f, 0.15f);
        static readonly Color Blue = new(0.2f, 0.4f, 0.75f);
        static readonly Color Purple = new(0.45f, 0.2f, 0.6f);
        static readonly Color Red = new(0.6f, 0.1f, 0.12f);
        static readonly Color Green = new(0.2f, 0.5f, 0.3f);
        static readonly Color Card = new(0.14f, 0.1f, 0.08f);

        /// <summary>Dessine la page. Renvoie true quand le joueur clique sur Retour.</summary>
        public static bool Draw(float width, float height)
        {
            EnsureStyles();
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Tex(Background));

            float pageWidth = Mathf.Min(1150f, width - 40f);
            var area = new Rect((width - pageWidth) / 2f, 20f, pageWidth, height - 40f);
            bool close = GUI.Button(new Rect(area.xMax - 160f, area.y, 160f, 44f), "Retour", _button);

            GUILayout.BeginArea(new Rect(area.x, area.y + 50f, area.width, area.height - 50f));
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("HÔTEL DE NUIT : BUT DU JEU", _title);
            GUILayout.Label(
                "Vous êtes une équipe de 1 à 4 « récupérateurs » envoyés de nuit dans un vieil hôtel hanté. " +
                "Un mystérieux client vous paie pour tout ce que vous ramenez : objets de valeur, matériaux, objets maudits... " +
                "Mais l'hôtel n'est pas vide. Fouillez, remplissez le chariot, retrouvez les bouts de carte pour descendre plus loin, " +
                "et surtout : revenez vivants. Un mélange de Lethal Company et de R.E.P.O., dans un hôtel.", _text);

            Section("Une partie, étape par étape");
            Flow(pageWidth - 30f,
                ("1. Salle d'attente", "L'hôte attend ses amis (4 max) puis appuie sur START.", Green),
                ("2. Fouille", "On explore l'hôtel : butin, coffres, bouts de carte, missions.", Blue),
                ("3. Retour au spawn", "Tout le monde revient devant l'hôtel avec le chariot et tire le levier.", Yellow),
                ("4. Boutique", "Le butin est vendu. On achète lampe, talkie, épée, bâton...", Purple),
                ("5. Étage suivant", "Carte complète (3/3) : nouvel étage. Sinon on refait la fouille.", Red));

            Section("Ce que vous cherchez");
            Cards(pageWidth - 30f,
                ("Bouts de carte", "3 par étage, cachés dans des coffres, malles, coffres-forts et valises (E pour ouvrir). " +
                                   "Ramenez-les au spawn : le carré jaune en haut à droite passe à 1/3, 2/3, 3/3. " +
                                   "Carte complète = étage suivant débloqué. Si vous mourez, ils tombent au sol.", Yellow),
                ("Butin", "Objets (chandeliers, montres, tableaux...) et matériaux (cuivre, bois, tissu, verre). " +
                          "Prenez-les (E), déposez-les dans le chariot (E). Attention : les objets FRAGILES perdent de la valeur " +
                          "s'ils tombent (G) ou si vous êtes blessé en les portant.", Blue),
                ("Objets maudits", "Rares et très chers : boîte à musique hantée, œil en bocal, poupée de porcelaine, " +
                                   "crâne doré, lanterne aux âmes... Ils brillent dans le noir. Souvent cachés dans les coffres.", Purple));

            Section("Les missions (en haut à droite)");
            GUILayout.Label(
                "Chaque étage, le client vous confie 3 missions bonus au hasard. Réussies, elles rapportent de l'argent en plus :\n" +
                "  •  Ramener au moins X $ de butin (le quota).\n" +
                "  •  Retrouver un objet maudit précis.\n" +
                "  •  Ramener plusieurs objets maudits, ou 3 matériaux.\n" +
                "  •  Ne pas réveiller la Pianiste Mystérieuse.\n" +
                "  •  Personne ne doit mourir.\n" +
                "[...] = en cours, [OK] = réussie, [RATÉ] = ratée. Le bilan est fait quand on tire le levier.", _text);

            Section("Les monstres");
            Cards(pageWidth - 30f,
                ("L'Araignée du plafond", "Elle arrive environ 3 minutes après le début. Elle ne se déplace QUE au plafond " +
                                          "et regarde vers le bas. Si elle vous voit, elle vous poursuit et se laisse tomber sur vous. " +
                                          "Une lampe allumée se voit de loin. Cachez-vous dans une armoire ou frappez-la pour la faire fuir.", Red),
                ("La Pianiste Mystérieuse", "Une mariée fantôme qui joue dans le salon du piano, où se cachent du butin précieux et un bout de carte. " +
                                        "1er bruit (voix, course, chute, chariot) : elle s'arrête, 15 secondes de SILENCE total. " +
                                        "2e bruit pendant ce temps : elle se lève en hurlant et tue celui qui a fait du bruit. " +
                                        "Elle ne quitte pas sa salle : fuyez !", Red));

            Section("Survivre");
            GUILayout.Label(
                "  •  Le chat vocal est de proximité (8 m) : vos amis vous entendent seulement de près, à travers les murs c'est étouffé.\n" +
                "  •  Parler, crier, courir fait du BRUIT : l'indicateur de bruit en bas à droite (barres du vert au rouge) vous le montre.\n" +
                "  •  Accroupi (C), vous êtes silencieux.  •  Courir vide l'endurance : essoufflé, il faut attendre.\n" +
                "  •  Armoires et placards : E pour s'y cacher. Les monstres ne vous voient plus... mais ils entendent encore.\n" +
                "  •  Le talkie-walkie (boutique) permet de parler à toute l'équipe, de partout.\n" +
                "  •  Mort ? Vous regardez vos amis et parlez avec les autres morts. Retour à la vie à la boutique.\n" +
                "  •  Toute l'équipe meurt : le chariot est perdu.  •  La carte en haut à gauche se dévoile pièce par pièce.", _text);

            Section("Les touches");
            Keys(
                ("Z Q S D", "Se déplacer"), ("Souris", "Regarder"), ("Maj", "Courir (endurance)"), ("C", "S'accroupir (silencieux)"),
                ("Espace", "Sauter"), ("E", "Utiliser : ramasser, ouvrir, pousser le chariot, se cacher"),
                ("G", "Lâcher l'objet porté"), ("1 à 4 / molette", "Choisir un équipement"), ("Clic gauche", "Frapper (épée, bâton)"),
                (HotelDeNuit.Player.KeyBindings.KeyName(HotelDeNuit.Player.GameAction.Lampe), "Allumer / éteindre la lampe"), ("V", "Parler (mode appuyer pour parler)"), ("P", "Changer le mode du micro"),
                ("T", "Parler au talkie-walkie"), ("H", "Cacher l'aide"), ("Échap", "Menu : paramètres, comment jouer, quitter"));

            GUILayout.Space(20f);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            return close;
        }

        static void Section(string title)
        {
            GUILayout.Space(22f);
            GUILayout.Label(title, _h2);
        }

        /// <summary>Le schéma du déroulement : des cartes colorées reliées par des flèches.</summary>
        static void Flow(float width, params (string title, string text, Color color)[] steps)
        {
            float arrowW = 26f;
            float cardW = (width - arrowW * (steps.Length - 1)) / steps.Length;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < steps.Length; i++)
            {
                CardBox(steps[i].title, steps[i].text, steps[i].color, cardW, 150f);
                if (i < steps.Length - 1) GUILayout.Label("→", _arrow, GUILayout.Width(arrowW), GUILayout.Height(150f));
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Puis on recommence à l'étape 2, jusqu'à ce que la carte soit complète.", _text);
        }

        static void Cards(float width, params (string title, string text, Color color)[] cards)
        {
            float gap = 12f;
            float cardW = (width - gap * (cards.Length - 1)) / cards.Length;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < cards.Length; i++)
            {
                CardBox(cards[i].title, cards[i].text, cards[i].color, cardW, 210f);
                if (i < cards.Length - 1) GUILayout.Space(gap);
            }
            GUILayout.EndHorizontal();
        }

        static void CardBox(string title, string text, Color color, float width, float height)
        {
            var rect = GUILayoutUtilityRect(width, height);
            GUI.DrawTexture(rect, Tex(Card));
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 8f), Tex(color));
            GUI.DrawTexture(new Rect(rect.x, rect.y, 4f, rect.height), Tex(color));
            GUI.Label(new Rect(rect.x + 14f, rect.y + 14f, rect.width - 24f, 30f), title, _cardTitle);
            GUI.Label(new Rect(rect.x + 14f, rect.y + 46f, rect.width - 24f, rect.height - 52f), text, _cardText);
        }

        static Rect GUILayoutUtilityRect(float width, float height) =>
            GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));

        static void Keys(params (string key, string action)[] keys)
        {
            for (int i = 0; i < keys.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                KeyRow(keys[i]);
                if (i + 1 < keys.Length) KeyRow(keys[i + 1]);
                GUILayout.EndHorizontal();
            }
        }

        static void KeyRow((string key, string action) k)
        {
            GUILayout.Label(k.key, _key, GUILayout.Width(170f), GUILayout.Height(34f));
            GUILayout.Label(k.action, _text, GUILayout.Width(380f), GUILayout.Height(34f));
        }

        static Texture2D Tex(Color color)
        {
            if (Textures.TryGetValue(color, out var tex) && tex != null) return tex;
            tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            Textures[color] = tex;
            return tex;
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _title.normal.textColor = Gold;
            _h2 = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
            _h2.normal.textColor = Gold;
            _text = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, richText = true };
            _text.normal.textColor = new Color(0.92f, 0.88f, 0.8f);
            _cardTitle = new GUIStyle(_text) { fontSize = 21, fontStyle = FontStyle.Bold };
            _cardTitle.normal.textColor = Color.white;
            _cardText = new GUIStyle(_text) { fontSize = 16 };
            _key = new GUIStyle(GUI.skin.box) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _key.normal.textColor = Gold;
            _button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
            _arrow = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
            _arrow.normal.textColor = Gold;
        }
    }
}
