using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Actus du menu principal (carte « DERNIÈRE MISE À JOUR », en haut à droite) et liens des réseaux.
    /// Fichier à modifier dans l'Inspector : Assets/_HotelDeNuit/Resources/ActusMenu.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "ActusMenu", menuName = "Hotel de Nuit/Actus du menu")]
    public class MenuNews : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public string title;
            [TextArea(2, 4)] public string text;
        }

        [Tooltip("2 ou 3 actus : elles défilent toutes les 8 secondes (petits points pour choisir).")]
        public Entry[] entries =
        {
            new Entry { title = "Le lobby du camion", text = "Choisis ta couleur, règle ton micro et attends tes coéquipiers assis à l'arrière du camion." },
            new Entry { title = "Un nouveau menu", text = "La rue sous la pluie, l'enseigne qui grésille… et le camion qui t'attend, portes ouvertes." },
            new Entry { title = "Sortie prévue en 2028", text = "Le jeu est en développement. Suis l'avancée en direct sur Twitch et YouTube." },
        };

        [Header("Liens (en bas à droite). Vide : le bouton est grisé « bientôt ».")]
        public string discord = "https://discord.com/invite/ad7aMevNMx";
        public string twitch = "https://www.twitch.tv/twitch_antho_off";
        public string youtube = "https://www.youtube.com/@Royale_Antho";

        [Header("Bas de l'écran")]
        public string version = "v0.1";
        public string release = "sortie prévue en 2028";

        static MenuNews _loaded;

        /// <summary>Le fichier du dossier Resources, ou les valeurs par défaut s'il manque.</summary>
        public static MenuNews Current
        {
            get
            {
                if (_loaded == null) _loaded = Resources.Load<MenuNews>("ActusMenu");
                if (_loaded == null) _loaded = CreateInstance<MenuNews>();
                return _loaded;
            }
        }
    }
}
