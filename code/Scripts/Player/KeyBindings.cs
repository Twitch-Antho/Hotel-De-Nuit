using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace HotelDeNuit.Player
{
    /// <summary>Les actions du joueur qu'on peut réassigner dans Paramètres → Touches.</summary>
    public enum GameAction
    {
        Avancer, Reculer, Gauche, Droite, Courir, Accroupir, Sauter,
        Utiliser, Lacher, Lampe, Parler, ModeMicro, Talkie, Lancer,
    }

    /// <summary>
    /// Touches du joueur, sauvegardées sur son PC. Les touches sont « physiques » :
    /// Avancer = la touche en haut à gauche (Z sur un clavier AZERTY, W en QWERTY).
    /// </summary>
    public static class KeyBindings
    {
        static readonly Key[] Defaults =
        {
            Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.C, Key.Space,
            Key.E, Key.G, Key.F, Key.V, Key.P, Key.T, Key.R,
        };

        static readonly Key[] Current = (Key[])Defaults.Clone();

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            Changed = null;
            for (int i = 0; i < Current.Length; i++)
                Current[i] = (Key)PlayerPrefs.GetInt("hdn_touche_" + (GameAction)i, (int)Defaults[i]);
            // La lampe est passée quelque temps sur L, puis revenue sur F : un réglage resté sur L (ce défaut-là) revient à F.
            if (PlayerPrefs.GetInt("hdn_touches_version", 1) < 3)
            {
                if (Current[(int)GameAction.Lampe] == Key.L) Set(GameAction.Lampe, Key.F);
                PlayerPrefs.SetInt("hdn_touches_version", 3);
                PlayerPrefs.Save();
            }
        }

        public static Key Get(GameAction action) => Current[(int)action];

        public static void Set(GameAction action, Key key)
        {
            Current[(int)action] = key;
            PlayerPrefs.SetInt("hdn_touche_" + action, (int)key);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < Current.Length; i++) Set((GameAction)i, Defaults[i]);
        }

        static KeyControl Control(GameAction action)
        {
            var keyboard = Keyboard.current;
            var key = Get(action);
            return keyboard == null || key == Key.None ? null : keyboard[key];
        }

        /// <summary>La touche est maintenue.</summary>
        public static bool Held(GameAction action) => Control(action)?.isPressed ?? false;

        /// <summary>La touche vient d'être enfoncée cette image.</summary>
        public static bool Pressed(GameAction action) => Control(action)?.wasPressedThisFrame ?? false;

        /// <summary>Nom de la touche selon la disposition du clavier du joueur (ex. « Z » en AZERTY).</summary>
        public static string KeyName(GameAction action)
        {
            var control = Control(action);
            return control != null ? control.displayName : Get(action).ToString();
        }

        public static string ActionName(GameAction action) => action switch
        {
            GameAction.Avancer => "Avancer",
            GameAction.Reculer => "Reculer",
            GameAction.Gauche => "Aller à gauche",
            GameAction.Droite => "Aller à droite",
            GameAction.Courir => "Courir",
            GameAction.Accroupir => "S'accroupir",
            GameAction.Sauter => "Sauter",
            GameAction.Utiliser => "Utiliser / ramasser / se cacher",
            GameAction.Lacher => "Lâcher l'objet porté (ou poser le pied de biche)",
            GameAction.Lampe => "Lampe torche",
            GameAction.Parler => "Parler (appuyer pour parler)",
            GameAction.ModeMicro => "Changer le mode du micro",
            GameAction.Talkie => "Talkie-walkie",
            GameAction.Lancer => "Lancer l'objet porté (diversion)",
            _ => action.ToString(),
        };

        /// <summary>Touche enfoncée cette image (pour l'écran « Appuie sur une touche »), ou Key.None.</summary>
        public static Key AnyKeyPressedThisFrame()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return Key.None;
            foreach (var control in keyboard.allKeys)
                if (control != null && control.wasPressedThisFrame) return control.keyCode;
            return Key.None;
        }
    }
}
