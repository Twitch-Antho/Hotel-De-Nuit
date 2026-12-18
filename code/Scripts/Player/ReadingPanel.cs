using HotelDeNuit.World;
using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Lecture plein écran : le contrat de démolition (parchemin) ou le carnet de l'équipe de nuit
    /// (un étage par double page, photos des monstres, cadenas sur les étages pas encore réussis).
    /// </summary>
    public static class ReadingPanel
    {
        public static bool IsOpen { get; private set; }
        static LoreKind _kind;
        static int _page;

        static GUIStyle _title, _body, _note, _bookTitle, _bookName, _bookText, _bookSmall, _tab, _plain;
        static Texture2D _parchment, _paper;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsOpen = false;
            _title = null;
            _parchment = _paper = null;
            _plans = null;
        }

        public static void Open(LoreKind kind)
        {
            _kind = kind;
            IsOpen = true;
            if (kind == LoreKind.PhotoMineurs) MineSet.Photo(); // prise maintenant, pas pendant l'affichage
            // Le carnet s'ouvre sur le dernier étage réussi.
            if (kind == LoreKind.Carnet) _page = Mathf.Clamp(Bestiary.CompletedFloors - 1, 0, Bestiary.Floors.Length - 1);
        }

        public static void Close() => IsOpen = false;

        static readonly Color Ink = new(0.18f, 0.11f, 0.06f), InkRed = new(0.55f, 0.08f, 0.05f), Gold = new(0.93f, 0.76f, 0.38f);

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };
            _title.normal.textColor = Ink;
            _body = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
            _body.normal.textColor = Ink;
            _note = new GUIStyle(_body) { fontSize = 22, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            _note.normal.textColor = InkRed;
            _bookTitle = new GUIStyle(_title) { fontSize = 34 };
            _bookName = new GUIStyle(_title) { fontSize = 26 };
            _bookText = new GUIStyle(_body) { fontSize = 18, alignment = TextAnchor.UpperCenter };
            _bookSmall = new GUIStyle(_body) { fontSize = 17, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            _tab = new GUIStyle(_title) { fontSize = 20 };
            _plain = new GUIStyle();
            _parchment = Paper(new Color(0.86f, 0.78f, 0.6f), new Color(0.62f, 0.5f, 0.33f), 7);
            _paper = Paper(new Color(0.93f, 0.89f, 0.78f), new Color(0.75f, 0.66f, 0.5f), 3);
        }

        /// <summary>Papier vieilli : taches et bords plus sombres.</summary>
        static Texture2D Paper(Color light, Color dark, int seed)
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)s, v = y / (float)s;
                float edge = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2f;
                float stain = Mathf.PerlinNoise(u * 6f + seed, v * 6f) * 0.6f + Mathf.PerlinNoise(u * 22f, v * 22f + seed) * 0.4f;
                float t = Mathf.Clamp01(Mathf.Pow(edge, 4f) * 0.8f + (stain - 0.5f) * 0.35f + 0.1f);
                tex.SetPixel(x, y, Color.Lerp(light, dark, t));
            }
            tex.Apply();
            return tex;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static bool Button(Rect r, string text, GUIStyle style)
        {
            bool over = r.Contains(Event.current.mousePosition);
            Fill(r, over ? new Color(0.35f, 0.08f, 0.09f) : new Color(0f, 0f, 0f, 0.55f));
            var old = style.normal.textColor;
            style.normal.textColor = Gold;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
            return GUI.Button(r, GUIContent.none, _plain);
        }

        /// <summary>Tourne autour d'un point de la page (RotateAroundPivot se trompe de pivot quand l'interface est mise à l'échelle).</summary>
        static void Turn(float angle, Vector2 pivot) =>
            GUI.matrix = GUI.matrix * Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle)) * Matrix4x4.Translate(-pivot);

        public static void Draw(float w, float h)
        {
            if (!IsOpen) return;
            EnsureStyles();
            Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.7f));
            if (_kind == LoreKind.Contrat) DrawContract(w, h);
            else if (_kind == LoreKind.CarnetDeBord) DrawLogbook(w, h);
            else if (_kind == LoreKind.DossierDirecteur) DrawDirectorFile(w, h);
            else if (_kind == LoreKind.PlansTheatre) DrawTheatrePlans(w, h);
            else if (_kind == LoreKind.ProgrammeSoiree) DrawProgramme(w, h);
            else if (_kind == LoreKind.PhotoMineurs) DrawMinersPhoto(w, h);
            else if (_kind == LoreKind.CompteRendu) DrawMinutes(w, h);
            else if (_kind == LoreKind.DossierConcession) DrawConcession(w, h);
            else DrawBook(w, h);
            if (Button(new Rect(w / 2f - 110f, h - 78f, 220f, 48f), "FERMER  <size=14>(Échap)</size>", _tab)) Close();
        }

        // ------------------------------------------------------------------

        static void DrawContract(float w, float h)
        {
            var page = new Rect(w / 2f - 400f, 40f, 800f, h - 140f);
            Fill(new Rect(page.x + 10f, page.y + 12f, page.width, page.height), new Color(0f, 0f, 0f, 0.5f)); // ombre
            GUI.DrawTexture(page, _parchment);

            GUI.Label(new Rect(page.x, page.y + 30f, page.width, 40f), Bestiary.ContractTitle, _title);
            Fill(new Rect(page.x + 120f, page.y + 78f, page.width - 240f, 2f), Ink);
            GUI.Label(new Rect(page.x + 60f, page.y + 100f, page.width - 120f, 560f), Bestiary.ContractText, _body);

            // Signatures.
            float sy = page.yMax - 250f;
            GUI.Label(new Rect(page.x + 60f, sy, 320f, 30f), "<b>Le propriétaire</b>", _body);
            GUI.Label(new Rect(page.x + 440f, sy, 320f, 30f), "<b>Pour Ferrand & Fils</b>", _body);
            GUI.Label(new Rect(page.x + 60f, sy + 30f, 320f, 40f), "<i><size=28>E. Valcourt</size></i>", _body);
            GUI.Label(new Rect(page.x + 440f, sy + 30f, 320f, 40f), "<i><size=28>L. Ferrand</size></i>", _body);
            GUI.Label(new Rect(page.x + 60f, sy + 72f, 600f, 26f), "<size=16>Fait à minuit, le 14 novembre 1957.</size>", _body);

            // Tampon rouge, de travers.
            var stamp = new Rect(page.xMax - 260f, sy - 120f, 200f, 70f);
            var matrix = GUI.matrix;
            Turn(-14f, stamp.center);
            var old = _title.normal.textColor;
            _title.normal.textColor = new Color(InkRed.r, InkRed.g, InkRed.b, 0.75f);
            Fill(new Rect(stamp.x, stamp.y, stamp.width, 4f), _title.normal.textColor);
            Fill(new Rect(stamp.x, stamp.yMax - 4f, stamp.width, 4f), _title.normal.textColor);
            GUI.Label(stamp, "APPROUVÉ", _title);
            _title.normal.textColor = old;
            GUI.matrix = matrix;

            // Note griffonnée en bas.
            GUI.Label(new Rect(page.x + 60f, page.yMax - 140f, page.width - 120f, 110f), Bestiary.ContractNote, _note);
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Level 6 : le carnet de bord du camion de la première équipe, trouvé au niveau -3 du parking.
        /// Quelques lignes au stylo bille, la dernière d'une autre main.
        /// </summary>
        static void DrawLogbook(float w, float h)
        {
            var page = new Rect(w / 2f - 330f, 50f, 660f, h - 150f);
            Fill(new Rect(page.x + 10f, page.y + 12f, page.width, page.height), new Color(0f, 0f, 0f, 0.5f));
            GUI.DrawTexture(page, _paper);
            GUI.Label(new Rect(page.x, page.y + 26f, page.width, 40f), "DÉMÉNAGEMENTS NOCTURNES", _title);
            GUI.Label(new Rect(page.x, page.y + 66f, page.width, 30f), "<size=18>Carnet de bord — camion n° 2</size>", _bookSmall);
            // Lignes du cahier.
            for (float y = page.y + 120f; y < page.yMax - 40f; y += 38f)
                Fill(new Rect(page.x + 40f, y, page.width - 80f, 1f), new Color(0.35f, 0.45f, 0.7f, 0.35f));
            float x = page.x + 50f, lw = page.width - 100f, ly = page.y + 128f;
            GUI.Label(new Rect(x, ly, lw, 76f), "<b>02/11</b> — Premier contrat de V. : vider le hall. Payé en liquide, le double du tarif.", _body);
            GUI.Label(new Rect(x, ly + 76f, lw, 76f), "<b>08/11</b> — Le chef dit qu'on ne pose pas de questions. On n'en pose pas.", _body);
            GUI.Label(new Rect(x, ly + 152f, lw, 76f), "<b>11/11</b> — Le petit dit avoir vu quelqu'un assis dans une des vieilles voitures. Personne n'est descendu vérifier.", _body);
            GUI.Label(new Rect(x, ly + 228f, lw, 76f), "<b>13/11, 23 h 40</b> — On entre par la grande porte. V. dit que ce sera la dernière fois.", _body);
            // La dernière ligne, d'une autre écriture, en travers.
            var note = new Rect(page.x + 40f, ly + 340f, page.width - 80f, 80f);
            var matrix = GUI.matrix;
            Turn(-4f, note.center);
            GUI.Label(note, "Le camion n'était pas garé ici.", _note);
            GUI.matrix = matrix;
        }

        static readonly string[] Missing =
        {
            "M. et Mme Delorme, ch. 112", "M. Armand Vasseur, ch. 118", "Mlle Odette Prieur, ch. 203", "M. Lucien Marchal, ch. 207",
            "Mme Hélène Brissac, ch. 214", "M. Paul Ferrière, ch. 301", "M. et Mme Castaing, ch. 306", "M. Jules Rameau, ch. 311",
            "Mme Yvonne Delattre, ch. 402",
            "Le pianiste du salon", "Le chef des cuisines", "Le maître d'hôtel", "La femme de ménage du 3e",
        };

        /// <summary>
        /// Level 7 : le dossier posé sur le bureau du directeur. À gauche, la liste des 15 disparus du 13 novembre 1957 ;
        /// à droite, un bon de commande récent, signé de la même main, pour une certaine équipe de déménageurs.
        /// </summary>
        static void DrawDirectorFile(float w, float h)
        {
            var left = new Rect(w / 2f - 640f, 50f, 620f, h - 150f);
            var right = new Rect(w / 2f + 20f, 70f, 620f, h - 190f);
            foreach (var page in new[] { left, right })
            {
                Fill(new Rect(page.x + 10f, page.y + 12f, page.width, page.height), new Color(0f, 0f, 0f, 0.5f));
                GUI.DrawTexture(page, page == left ? _parchment : _paper);
            }

            GUI.Label(new Rect(left.x, left.y + 24f, left.width, 40f), "MINUIT PALACE — DIRECTION", _title);
            GUI.Label(new Rect(left.x, left.y + 64f, left.width, 30f), "<size=18>Clients et personnel absents au matin du 14 novembre 1957</size>", _bookSmall);
            Fill(new Rect(left.x + 80f, left.y + 100f, left.width - 160f, 2f), Ink);
            float y = left.y + 118f;
            for (int i = 0; i < Missing.Length; i++)
            {
                GUI.Label(new Rect(left.x + 60f, y, left.width - 120f, 30f), $"<b>{i + 1:00}.</b>  {Missing[i]}", _body);
                y += Missing[i].StartsWith("M. et Mme") ? 30f : 28f;
            }
            GUI.Label(new Rect(left.x + 60f, y + 8f, left.width - 120f, 60f),
                "<size=16>Total : 15 personnes. Aucune n'a quitté l'hôtel par la grande porte.</size>", _body);
            var stamp = new Rect(left.xMax - 230f, left.yMax - 120f, 180f, 60f);
            var matrix = GUI.matrix;
            Turn(-12f, stamp.center);
            var old = _title.normal.textColor;
            _title.normal.textColor = new Color(InkRed.r, InkRed.g, InkRed.b, 0.75f);
            Fill(new Rect(stamp.x, stamp.y, stamp.width, 4f), _title.normal.textColor);
            Fill(new Rect(stamp.x, stamp.yMax - 4f, stamp.width, 4f), _title.normal.textColor);
            GUI.Label(stamp, "CLASSÉ", _title);
            _title.normal.textColor = old;
            GUI.matrix = matrix;

            GUI.Label(new Rect(right.x, right.y + 24f, right.width, 40f), "BON DE COMMANDE", _title);
            GUI.Label(new Rect(right.x, right.y + 62f, right.width, 30f), "<size=18>Société Déménagements Nocturnes — camion n° 2</size>", _bookSmall);
            Fill(new Rect(right.x + 80f, right.y + 98f, right.width - 160f, 2f), Ink);
            GUI.Label(new Rect(right.x + 50f, right.y + 120f, right.width - 100f, 330f),
                "Objet : vider les étages du Minuit Palace, de nuit uniquement.\n\n" +
                "Équipe de quatre. Entrée par la grande porte à 23 h 40.\n\n" +
                "Règlement : en liquide, le double du tarif. Aucune question.\n\n" +
                "Les plans déchirés devront être reconstitués étage par étage.", _body);
            GUI.Label(new Rect(right.x + 50f, right.yMax - 190f, 260f, 30f), "<b>Le commanditaire</b>", _body);
            GUI.Label(new Rect(right.x + 50f, right.yMax - 158f, 260f, 40f), "<i><size=28>E. Valcourt</size></i>", _body);
            var note = new Rect(right.x + 40f, right.yMax - 100f, right.width - 80f, 70f);
            Turn(-5f, note.center);
            GUI.Label(note, "Ils feront l'affaire. Les suivants aussi.", _note);
            GUI.matrix = matrix;
        }

        /// <summary>Level 8 : le programme de la Grande Soirée du 13 novembre 1957 (réserve des accessoires).</summary>
        static void DrawProgramme(float w, float h)
        {
            var page = new Rect(w / 2f - 330f, 40f, 660f, h - 130f);
            Fill(new Rect(page.x + 10f, page.y + 12f, page.width, page.height), new Color(0f, 0f, 0f, 0.5f));
            GUI.DrawTexture(page, _parchment);
            Fill(new Rect(page.x + 24f, page.y + 24f, page.width - 48f, 3f), InkRed);
            Fill(new Rect(page.x + 24f, page.yMax - 27f, page.width - 48f, 3f), InkRed);
            GUI.Label(new Rect(page.x, page.y + 44f, page.width, 30f), "<size=18>MINUIT PALACE · THÉÂTRE VALCOURT</size>", _bookSmall);
            GUI.Label(new Rect(page.x, page.y + 80f, page.width, 50f), "LA GRANDE SOIRÉE", _title);
            GUI.Label(new Rect(page.x, page.y + 128f, page.width, 30f), "<size=20>Mercredi 13 novembre 1957</size>", _bookSmall);
            Fill(new Rect(page.x + 160f, page.y + 168f, page.width - 320f, 2f), Ink);
            string[] lines =
            {
                "<b>20 h 00</b>   Ouverture des portes — champagne au foyer",
                "<b>20 h 30</b>   L'orchestre du Minuit Palace",
                "<b>21 h 00</b>   Le dîner, servi en salle",
                "<b>21 h 40</b>   Les danseuses de la Revue de Minuit",
                "<b>22 h 00</b>   <b>Le Grand Numéro de M. Valcourt</b>",
                "<b>22 h 30</b>   Rideau — le public est prié de rester assis",
            };
            float y = page.y + 196f;
            foreach (var line in lines)
            {
                GUI.Label(new Rect(page.x + 70f, y, page.width - 140f, 34f), line, _body);
                y += 40f;
            }
            GUI.Label(new Rect(page.x + 70f, y + 14f, page.width - 140f, 60f),
                "<size=16><i>Présenté par le Maître de Cérémonie. Costumes de la maison.\nAucune sortie pendant le Grand Numéro.</i></size>", _body);
            var note = new Rect(page.x + 80f, page.yMax - 140f, page.width - 160f, 70f);
            var matrix = GUI.matrix;
            Turn(-4f, note.center);
            GUI.Label(note, "Personne n'est ressorti après 22 h.", _note);
            GUI.matrix = matrix;
        }

        // ------------------------------------------------------------------
        // La mine Sainte-Barbe : la photo (Level 7), le compte rendu et le dossier (aile cachée du Level 8)
        // ------------------------------------------------------------------

        /// <summary>La lampe du portrait « portrait » pour cette partie (3, 7 ou 12).</summary>
        static int LampNumber(int portrait)
        {
            var gm = Game.GameManager.Instance;
            return Game.GameManager.MinerLampNumbers[gm != null ? gm.LampFor(portrait) : portrait];
        }

        /// <summary>Une photo sépia glissée entre les livres du directeur : trois mineurs, leurs noms, leurs lampes.</summary>
        static void DrawMinersPhoto(float w, float h)
        {
            float ph = h - 170f, pw = Mathf.Min(w - 160f, ph * 1.28f);
            var card = new Rect(w / 2f - pw / 2f, 45f, pw, ph);
            var matrix = GUI.matrix;
            Turn(-1.5f, card.center);
            Fill(new Rect(card.x + 10f, card.y + 12f, card.width, card.height), new Color(0f, 0f, 0f, 0.5f));
            GUI.DrawTexture(card, _paper);
            var image = new Rect(card.x + 34f, card.y + 34f, card.width - 68f, card.height - 190f);
            GUI.DrawTexture(image, MineSet.Photo(), ScaleMode.ScaleAndCrop);
            for (int i = 0; i < 3; i++)
            {
                var label = new Rect(image.x + image.width * (i / 3f), image.yMax + 10f, image.width / 3f, 70f);
                GUI.Label(label, $"<b>{Game.GameManager.MinerNames[i]}</b>\nlampe n° {LampNumber(i)}", _bookText);
            }
            GUI.Label(new Rect(card.x, card.yMax - 72f, card.width, 50f), "Sainte-Barbe, février 1911. Trois semaines avant.", _note);
            GUI.matrix = matrix;
        }

        static void DrawMinutes(float w, float h)
        {
            var page = new Rect(w / 2f - 330f, 50f, 660f, h - 150f);
            Fill(new Rect(page.x + 10f, page.y + 12f, page.width, page.height), new Color(0f, 0f, 0f, 0.5f));
            GUI.DrawTexture(page, _paper);
            GUI.Label(new Rect(page.x, page.y + 30f, page.width, 40f), "MINUIT PALACE — CONSEIL", _title);
            GUI.Label(new Rect(page.x, page.y + 72f, page.width, 30f), "<size=18>Compte rendu de la séance du 3 mai 1926</size>", _bookSmall);
            Fill(new Rect(page.x + 100f, page.y + 110f, page.width - 200f, 2f), Ink);
            GUI.Label(new Rect(page.x + 60f, page.y + 136f, page.width - 120f, 420f),
                "M. Valcourt père a fait remonter de la galerie les lampes des trois chefs d'équipe.\n\n" +
                "Chacune sera accrochée sous le portrait de l'homme qui la portait :\n\n" +
                $"    la lampe n° <b>{LampNumber(0)}</b> sous <b>{Game.GameManager.MinerNames[0]}</b>,\n" +
                $"    la lampe n° <b>{LampNumber(1)}</b> sous <b>{Game.GameManager.MinerNames[1]}</b>,\n" +
                $"    la lampe n° <b>{LampNumber(2)}</b> sous <b>{Game.GameManager.MinerNames[2]}</b>.\n\n" +
                "Le conseil demande pourquoi garder ces lampes. M. Valcourt père ne répond pas.", _body);
            var note = new Rect(page.x + 60f, page.yMax - 120f, page.width - 120f, 80f);
            var matrix = GUI.matrix;
            Turn(-4f, note.center);
            GUI.Label(note, "Quand elles brûlent toutes les trois, c'est ouvert.", _note);
            GUI.matrix = matrix;
        }

        /// <summary>Le dossier du cabinet secret : pourquoi Valcourt a vidé l'hôtel.</summary>
        static void DrawConcession(float w, float h)
        {
            var page = new Rect(w / 2f - 350f, 45f, 700f, h - 140f);
            Fill(new Rect(page.x + 10f, page.y + 12f, page.width, page.height), new Color(0f, 0f, 0f, 0.5f));
            GUI.DrawTexture(page, _parchment);
            GUI.Label(new Rect(page.x, page.y + 34f, page.width, 34f), "DOSSIER N° 12", _title);
            GUI.Label(new Rect(page.x, page.y + 72f, page.width, 44f), "LA CONCESSION", _bookTitle);
            Fill(new Rect(page.x + 120f, page.y + 124f, page.width - 240f, 2f), Ink);
            float x = page.x + 60f, lw = page.width - 120f, y = page.y + 150f;
            GUI.Label(new Rect(x, y, lw, 130f), "<b>1911.</b>  Mine d'or Sainte-Barbe. Effondrement de la galerie principale. La mine est fermée. Le filon n'est pas épuisé.", _body);
            GUI.Label(new Rect(x, y + 120f, lw, 130f), "<b>1926.</b>  Mon père achète la colline pour presque rien et construit un hôtel dessus. Il n'a jamais dit pourquoi.", _body);
            GUI.Label(new Rect(x, y + 240f, lw, 160f), "<b>1956.</b>  J'ai retrouvé l'entrée. Trop de bruit, trop de monde dans cet hôtel pour creuser.", _body);
            var note = new Rect(x, y + 360f, lw, 60f);
            var matrix = GUI.matrix;
            Turn(-3f, note.center);
            GUI.Label(note, "Il faudrait qu'ils partent tous.", _note);
            GUI.matrix = matrix;
            GUI.Label(new Rect(page.xMax - 220f, page.yMax - 100f, 160f, 40f), "<i><size=28>E. V.</size></i>", _body);
        }

        static Texture2D _plans;

        /// <summary>Level 7 : les plans du théâtre (1956) trouvés dans le coffre-fort, annotés au crayon rouge.</summary>
        static void DrawTheatrePlans(float w, float h)
        {
            if (_plans == null) _plans = Resources.Load<Texture2D>("Lore/PlanTheatre1956");
            float maxW = w - 120f, maxH = h - 150f;
            float aspect = _plans != null ? _plans.width / (float)_plans.height : 16f / 9f;
            float pw = Mathf.Min(maxW, maxH * aspect), ph = pw / aspect;
            var page = new Rect(w / 2f - pw / 2f, 40f + (maxH - ph) / 2f, pw, ph);
            Fill(new Rect(page.x + 10f, page.y + 12f, page.width, page.height), new Color(0f, 0f, 0f, 0.5f));
            if (_plans != null) GUI.DrawTexture(page, _plans, ScaleMode.ScaleToFit);
            else
            {
                GUI.DrawTexture(page, _paper);
                GUI.Label(page, "Les plans du théâtre (1956)", _title);
            }
        }

        static void DrawBook(float w, float h)
        {
            int completed = Bestiary.CompletedFloors;
            var book = new Rect(w / 2f - 720f, 60f, 1440f, h - 170f);
            // Couverture de cuir sous les pages.
            Fill(new Rect(book.x - 22f, book.y - 18f, book.width + 44f, book.height + 36f), new Color(0.25f, 0.06f, 0.05f));
            Fill(new Rect(book.x - 12f, book.y - 8f, book.width + 24f, book.height + 16f), new Color(0.45f, 0.32f, 0.12f));
            var left = new Rect(book.x, book.y, book.width / 2f - 4f, book.height);
            var right = new Rect(book.center.x + 4f, book.y, book.width / 2f - 4f, book.height);
            GUI.DrawTexture(left, _paper);
            GUI.DrawTexture(right, _paper);
            Fill(new Rect(book.center.x - 6f, book.y, 12f, book.height), new Color(0.2f, 0.14f, 0.08f, 0.6f)); // pli central

            var floor = Bestiary.Floors[_page];
            bool unlocked = completed > _page;

            GUI.Label(new Rect(left.x, left.y + 18f, left.width, 30f), "<size=18>CARNET DE L'ÉQUIPE DE NUIT</size>", _tab);
            GUI.Label(new Rect(right.x, right.y + 18f, right.width, 30f),
                unlocked ? $"<size=18><color=#2E6B2E>ÉTAGE {_page + 1} RÉUSSI</color></size>" : $"<size=18>ÉTAGE {_page + 1} — VERROUILLÉ</size>", _tab);

            if (unlocked)
            {
                DrawMonster(left, floor.a, -3f, $"Étage {_page + 1} · {floor.title}");
                if (floor.HasThird)
                {
                    // Deux monstres sur la page de droite : deux photos plus petites, côte à côte.
                    var half = right.width / 2f;
                    DrawMonsterSmall(new Rect(right.x, right.y, half, right.height), floor.b, 2.5f);
                    DrawMonsterSmall(new Rect(right.x + half, right.y, half, right.height), floor.c, -2f);
                }
                else DrawMonster(right, floor.b, 2.5f, null);
            }
            else
            {
                foreach (var side in new[] { left, right })
                {
                    Fill(new Rect(side.x + 40f, side.y + 70f, side.width - 80f, side.height - 160f), new Color(0.2f, 0.14f, 0.08f, 0.18f));
                    GUI.DrawTexture(new Rect(side.center.x - 90f, side.center.y - 140f, 180f, 180f), ShopIcons.Padlock());
                }
                GUI.Label(new Rect(left.x + 60f, left.center.y + 60f, left.width - 120f, 120f),
                    $"<b>Étage {_page + 1}</b>\n{floor.title}", _bookName);
                GUI.Label(new Rect(right.x + 60f, right.center.y + 60f, right.width - 120f, 120f),
                    $"Réussis l'étage {_page + 1} pour découvrir\nce qui le hante.", _bookSmall);
            }

            // Onglets des étages et flèches.
            float ty = book.yMax - 62f;
            for (int i = 0; i < Bestiary.Floors.Length; i++)
            {
                var tab = new Rect(book.center.x - (Bestiary.Floors.Length * 115f - 15f) / 2f + i * 115f, ty, 100f, 42f);
                bool current = i == _page;
                Fill(tab, current ? new Color(0.45f, 0.1f, 0.1f) : new Color(0.2f, 0.14f, 0.08f, 0.55f));
                var old = _tab.normal.textColor;
                _tab.normal.textColor = current ? Gold : new Color(0.95f, 0.9f, 0.8f);
                GUI.Label(tab, $"Étage {i + 1}", _tab);
                if (completed <= i) GUI.DrawTexture(new Rect(tab.x - 10f, tab.y - 12f, 30f, 30f), ShopIcons.Padlock());
                _tab.normal.textColor = old;
                if (GUI.Button(tab, GUIContent.none, _plain)) _page = i;
            }
            if (_page > 0 && Button(new Rect(book.x + 30f, ty, 110f, 42f), "PRÉC.", _tab)) _page--;
            if (_page < Bestiary.Floors.Length - 1 && Button(new Rect(book.xMax - 140f, ty, 110f, 42f), "SUIV.", _tab)) _page++;
        }

        /// <summary>Une demi-page : petite photo scotchée, nom, description (étage à trois monstres).</summary>
        static void DrawMonsterSmall(Rect column, Bestiary.Monster monster, float tilt)
        {
            float w = Mathf.Min(column.width - 40f, 250f);
            var photo = new Rect(column.center.x - w / 2f, column.y + 95f, w, w + 50f);
            var matrix = GUI.matrix;
            Turn(tilt, photo.center);
            Fill(new Rect(photo.x + 6f, photo.y + 8f, photo.width, photo.height), new Color(0f, 0f, 0f, 0.35f));
            Fill(photo, new Color(0.97f, 0.96f, 0.92f));
            var image = new Rect(photo.x + 12f, photo.y + 12f, photo.width - 24f, photo.width - 24f);
            var tex = Bestiary.Photo(monster.photo);
            if (tex != null) GUI.DrawTexture(image, tex, ScaleMode.ScaleAndCrop);
            else Fill(image, new Color(0.08f, 0.07f, 0.07f));
            GUI.Label(new Rect(photo.x, image.yMax + 4f, photo.width, 34f), $"<size=18><i>{monster.name}</i></size>", _title);
            Fill(new Rect(photo.center.x - 45f, photo.y - 12f, 90f, 24f), new Color(0.95f, 0.9f, 0.6f, 0.75f)); // scotch
            GUI.matrix = matrix;

            GUI.Label(new Rect(column.x + 20f, photo.yMax + 22f, column.width - 40f, 34f), monster.name.ToUpperInvariant(), _bookName);
            GUI.Label(new Rect(column.x + 24f, photo.yMax + 62f, column.width - 48f, column.yMax - photo.yMax - 130f), monster.Text, _bookSmall);
        }

        /// <summary>Une page : photo façon polaroïd scotchée, nom, description.</summary>
        static void DrawMonster(Rect page, Bestiary.Monster monster, float tilt, string header)
        {
            if (header != null) GUI.Label(new Rect(page.x, page.y + 50f, page.width, 30f), $"<size=20><i>{header}</i></size>", _tab);

            var photo = new Rect(page.center.x - 175f, page.y + 95f, 350f, 400f);
            var matrix = GUI.matrix;
            Turn(tilt, photo.center);
            Fill(new Rect(photo.x + 8f, photo.y + 10f, photo.width, photo.height), new Color(0f, 0f, 0f, 0.35f));
            Fill(photo, new Color(0.97f, 0.96f, 0.92f));
            var image = new Rect(photo.x + 18f, photo.y + 18f, photo.width - 36f, photo.width - 36f);
            var tex = Bestiary.Photo(monster.photo);
            if (tex != null) GUI.DrawTexture(image, tex, ScaleMode.ScaleAndCrop);
            else
            {
                Fill(image, new Color(0.08f, 0.07f, 0.07f));
                GUI.Label(image, "<size=60><color=#777>?</color></size>", _title);
            }
            GUI.Label(new Rect(photo.x, image.yMax + 8f, photo.width, 40f), $"<size=22><i>{monster.name}</i></size>", _title);
            Fill(new Rect(photo.center.x - 60f, photo.y - 14f, 120f, 30f), new Color(0.95f, 0.9f, 0.6f, 0.75f)); // scotch
            GUI.matrix = matrix;

            GUI.Label(new Rect(page.x + 50f, photo.yMax + 30f, page.width - 100f, 40f), monster.name.ToUpperInvariant(), _bookName);
            GUI.Label(new Rect(page.x + 60f, photo.yMax + 78f, page.width - 120f, page.yMax - photo.yMax - 150f), monster.Text, _bookText);
        }
    }
}
