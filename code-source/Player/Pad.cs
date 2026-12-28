using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;

namespace HotelDeNuit.Player
{
    /// <summary>Les boutons d'une manette, par leur place (A = celui du bas, comme sur une manette Xbox).</summary>
    public enum PadButton { Aucun, A, B, X, Y, LB, RB, LT, RT, L3, R3, Haut, Bas, Gauche, Droite, Select, Start }

    /// <summary>
    /// La manette, à côté du clavier et de la souris : on peut changer à tout moment, le jeu suit le dernier appareil touché.
    /// Stick gauche : marcher ; stick droit : regarder ; les autres boutons se règlent dans Paramètres → Manette.
    /// Les menus se parcourent avec la croix ou le stick gauche.
    /// </summary>
    public static class Pad
    {
        // ------------------------------------------------------------------
        // Réglages (gardés sur le PC du joueur)
        // ------------------------------------------------------------------

        static readonly Dictionary<GameAction, PadButton> Defaults = new()
        {
            { GameAction.Courir, PadButton.L3 }, { GameAction.Accroupir, PadButton.B }, { GameAction.Sauter, PadButton.A },
            { GameAction.Utiliser, PadButton.X }, { GameAction.Lacher, PadButton.Bas }, { GameAction.Lampe, PadButton.Y },
            { GameAction.Parler, PadButton.Droite }, { GameAction.Talkie, PadButton.Haut }, { GameAction.Lancer, PadButton.Gauche },
        };
        static readonly Dictionary<GameAction, PadButton> Current = new();

        /// <summary>Les actions qu'on peut changer de bouton (marcher et regarder restent sur les sticks).</summary>
        public static IEnumerable<GameAction> Actions => Defaults.Keys;

        /// <summary>Boutons gardés par le jeu : frapper, viser, objets, détails, menu.</summary>
        public static bool Reserved(PadButton b) => b is PadButton.Aucun or PadButton.LT or PadButton.RT or PadButton.LB or PadButton.RB or PadButton.Select or PadButton.Start;

        public static float LookSpeed { get; private set; } = 1f;
        public static bool InvertY { get; private set; }
        public static bool Rumble { get; private set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            Current.Clear();
            foreach (var pair in Defaults) Current[pair.Key] = (PadButton)PlayerPrefs.GetInt("hdn_manette_" + pair.Key, (int)pair.Value);
            LookSpeed = PlayerPrefs.GetFloat("hdn_manette_regard", 1f);
            InvertY = PlayerPrefs.GetInt("hdn_manette_inverse", 0) == 1;
            Rumble = PlayerPrefs.GetInt("hdn_manette_vibre", 1) == 1;
            Used = false;
            _run = _crouch = false;
            _playingSince = -1;
            var driver = new GameObject("Manette") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(driver);
            driver.AddComponent<PadDriver>();
        }

        public static PadButton Get(GameAction action) => Current.TryGetValue(action, out var b) ? b : PadButton.Aucun;

        /// <summary>Donne un bouton à une action ; s'il servait déjà, les deux actions échangent leurs boutons.</summary>
        public static void Set(GameAction action, PadButton button)
        {
            var old = Get(action);
            foreach (var other in Defaults.Keys)
                if (other != action && Get(other) == button) Store(other, old);
            Store(action, button);
            PlayerPrefs.Save();
        }

        static void Store(GameAction action, PadButton button)
        {
            Current[action] = button;
            PlayerPrefs.SetInt("hdn_manette_" + action, (int)button);
        }

        public static void SetLook(float speed, bool invert, bool rumble)
        {
            LookSpeed = speed;
            InvertY = invert;
            Rumble = rumble;
            PlayerPrefs.SetFloat("hdn_manette_regard", speed);
            PlayerPrefs.SetInt("hdn_manette_inverse", invert ? 1 : 0);
            PlayerPrefs.SetInt("hdn_manette_vibre", rumble ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            foreach (var pair in Defaults) Store(pair.Key, pair.Value);
            SetLook(1f, false, true);
        }

        // ------------------------------------------------------------------
        // Lecture
        // ------------------------------------------------------------------

        /// <summary>Le joueur se sert de la manette (sinon : clavier et souris). Change au premier bouton touché.</summary>
        public static bool Used { get; private set; }

        static Gamepad G => Gamepad.current;
        static int _playingSince = -1;

        /// <summary>
        /// La souris est prise par le jeu : les boutons commandent le personnage, pas les menus.
        /// Une image d'écart : le bouton qui ferme un menu ne fait pas aussi sauter.
        /// </summary>
        static bool Playing => _playingSince >= 0 && Time.frameCount > _playingSince + 1;

        static ButtonControl Control(PadButton b) => G == null ? null : b switch
        {
            PadButton.A => G.buttonSouth, PadButton.B => G.buttonEast, PadButton.X => G.buttonWest, PadButton.Y => G.buttonNorth,
            PadButton.LB => G.leftShoulder, PadButton.RB => G.rightShoulder, PadButton.LT => G.leftTrigger, PadButton.RT => G.rightTrigger,
            PadButton.L3 => G.leftStickButton, PadButton.R3 => G.rightStickButton,
            PadButton.Haut => G.dpad.up, PadButton.Bas => G.dpad.down, PadButton.Gauche => G.dpad.left, PadButton.Droite => G.dpad.right,
            PadButton.Select => G.selectButton, PadButton.Start => G.startButton,
            _ => null,
        };

        static bool Down(PadButton b) => Control(b)?.isPressed ?? false;
        static bool Hit(PadButton b) => Control(b)?.wasPressedThisFrame ?? false;

        static bool _run, _crouch;

        public static bool Held(GameAction action)
        {
            if (!Playing) return false;
            if (action == GameAction.Courir) return _run;
            if (action == GameAction.Accroupir) return _crouch;
            return Down(Get(action));
        }

        public static bool Pressed(GameAction action) => Playing && Hit(Get(action));

        public static Vector2 Move => Playing && G != null ? G.leftStick.ReadValue() : Vector2.zero;

        /// <summary>Regard au stick droit, en degrés pour cette image : fin au centre, rapide au bord.</summary>
        public static Vector2 Look
        {
            get
            {
                if (!Playing || G == null) return Vector2.zero;
                var stick = G.rightStick.ReadValue();
                float size = Mathf.Min(1f, stick.magnitude);
                if (size < 0.01f) return Vector2.zero;
                var v = stick / size * (size * size) * LookSpeed * Time.deltaTime;
                return new Vector2(v.x * 170f, v.y * 115f * (InvertY ? -1f : 1f));
            }
        }

        /// <summary>Gâchette droite : la même chose que le clic gauche.</summary>
        public static bool FirePressed => Playing && Hit(PadButton.RT);
        public static bool FireHeld => Playing && Down(PadButton.RT);
        /// <summary>Gâchette gauche : la même chose que le clic droit.</summary>
        public static bool AimPressed => Playing && Hit(PadButton.LT);
        public static bool AimHeld => Playing && Down(PadButton.LT);
        /// <summary>Objet suivant (+1) ou précédent (-1) de l'inventaire.</summary>
        public static int SlotStep => !Playing ? 0 : Hit(PadButton.RB) ? 1 : Hit(PadButton.LB) ? -1 : 0;
        public static bool DetailsHeld => Playing && Down(PadButton.Select);

        public static bool SelectPressed => Hit(PadButton.Select);
        public static bool StartPressed => Hit(PadButton.Start);
        /// <summary>Retour dans les menus (bouton de droite).</summary>
        public static bool Back => !Playing && Hit(PadButton.B) && !Capturing;

        /// <summary>L'écran des réglages attend un bouton : les menus ne doivent pas l'utiliser (ni juste après).</summary>
        public static bool Capturing => Time.frameCount <= _captureFrame + 1;
        static int _captureFrame = -10;
        public static void KeepCapturing() => _captureFrame = Time.frameCount;
        /// <summary>Passer un film : maintenir le bouton du bas.</summary>
        public static bool SkipHeld => Down(PadButton.A);

        // Pour les menus.
        public static bool Accept => Hit(PadButton.A);
        public static bool Erase => Hit(PadButton.X);
        public static bool Cancel => Hit(PadButton.B);
        public static float Scroll => G == null ? 0f : G.rightStick.ReadValue().y;

        static float _repeatAt;
        static Vector2Int _lastDir;

        /// <summary>Direction demandée dans un menu (croix ou stick gauche), répétée si on la maintient.</summary>
        public static Vector2Int MenuStep()
        {
            if (G == null) return Vector2Int.zero;
            var v = G.dpad.ReadValue();
            if (v.sqrMagnitude < 0.25f) v = G.leftStick.ReadValue();
            var dir = v.magnitude < 0.55f ? Vector2Int.zero : Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2Int(Math.Sign(v.x), 0) : new Vector2Int(0, Math.Sign(v.y));
            if (dir == Vector2Int.zero) { _lastDir = dir; return dir; }
            float now = Time.unscaledTime;
            if (dir != _lastDir) { _lastDir = dir; _repeatAt = now + 0.38f; return dir; }
            if (now < _repeatAt) return Vector2Int.zero;
            _repeatAt = now + 0.11f;
            return dir;
        }

        /// <summary>Le bouton touché cette image (écran « Appuie sur un bouton »).</summary>
        public static PadButton AnyPressed()
        {
            for (var b = PadButton.A; b <= PadButton.Start; b++) if (Hit(b)) return b;
            return PadButton.Aucun;
        }

        // ------------------------------------------------------------------
        // Noms des boutons, selon la manette branchée
        // ------------------------------------------------------------------

        public static string Name(GameAction action) => Name(Get(action));

        public static string Name(PadButton b)
        {
            bool ps = G is DualShockGamepad, nintendo = G is SwitchProControllerHID;
            return b switch
            {
                PadButton.Aucun => "—",
                PadButton.A => ps ? "✕" : nintendo ? "B" : "A",
                PadButton.B => ps ? "○" : nintendo ? "A" : "B",
                PadButton.X => ps ? "□" : nintendo ? "Y" : "X",
                PadButton.Y => ps ? "△" : nintendo ? "X" : "Y",
                PadButton.LB => ps ? "L1" : nintendo ? "L" : "LB",
                PadButton.RB => ps ? "R1" : nintendo ? "R" : "RB",
                PadButton.LT => ps ? "L2" : nintendo ? "ZL" : "LT",
                PadButton.RT => ps ? "R2" : nintendo ? "ZR" : "RT",
                PadButton.Haut => "↑", PadButton.Bas => "↓", PadButton.Gauche => "←", PadButton.Droite => "→",
                PadButton.Select => ps ? "Share" : nintendo ? "-" : "Select",
                PadButton.Start => ps ? "Options" : nintendo ? "+" : "Start",
                _ => b.ToString(),
            };
        }

        // ------------------------------------------------------------------
        // Vibrations
        // ------------------------------------------------------------------

        static float _shake, _shakeUntil;

        /// <summary>Fait vibrer la manette (0 à 1) pendant quelques instants.</summary>
        public static void Shake(float strength, float seconds)
        {
            if (!Used || !Rumble || G == null) return;
            _shake = Mathf.Max(_shake, strength);
            _shakeUntil = Mathf.Max(_shakeUntil, Time.unscaledTime + seconds);
            G.SetMotorSpeeds(_shake * 0.8f, _shake);
        }

        internal static void StopShake()
        {
            _shake = 0f;
            G?.ResetHaptics();
        }

        // ------------------------------------------------------------------
        // À chaque image
        // ------------------------------------------------------------------

        internal static void Tick()
        {
            if (Cursor.lockState != CursorLockMode.Locked) _playingSince = -1;
            else if (_playingSince < 0) _playingSince = Time.frameCount;

            // Windows expose parfois une manette virtuelle : sa présence ne suffit pas, il faut qu'on s'en serve.
            if (G != null && (AnyPressed() != PadButton.Aucun || G.leftStick.ReadValue().sqrMagnitude > 0.2f || G.rightStick.ReadValue().sqrMagnitude > 0.2f)) Used = true;
            else if (Used && (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame
                              || Mouse.current != null && (Mouse.current.delta.ReadValue().sqrMagnitude > 9f || Mouse.current.leftButton.wasPressedThisFrame)))
            {
                Used = false;
                _run = _crouch = false;
                StopShake();
            }
            if (!Used) return;

            // Courir et s'accroupir : un appui suffit (tenir le stick enfoncé fait mal au pouce).
            if (!Playing) _run = false;
            else
            {
                if (Hit(Get(GameAction.Courir))) { _run = !_run; if (_run) _crouch = false; }
                if (G != null && G.leftStick.ReadValue().magnitude < 0.35f) _run = false;
                if (Hit(Get(GameAction.Accroupir))) { _crouch = !_crouch; _run = false; }
                if (Hit(Get(GameAction.Sauter))) _crouch = false;
            }
            if (_shake > 0f && Time.unscaledTime > _shakeUntil) StopShake();
        }
    }

    /// <summary>Lit la manette avant tous les autres scripts, et coupe les vibrations quand le jeu passe derrière.</summary>
    [DefaultExecutionOrder(-1000)]
    sealed class PadDriver : MonoBehaviour
    {
        void Update() => Pad.Tick();
        void OnApplicationFocus(bool focus) { if (!focus) Pad.StopShake(); }
        void OnApplicationPause(bool paused) { if (paused) Pad.StopShake(); }
        void OnDisable() => Pad.StopShake();
    }
}
