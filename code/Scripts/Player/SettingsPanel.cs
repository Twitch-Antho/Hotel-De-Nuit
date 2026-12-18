using HotelDeNuit.Voice;
using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Fenêtre « Paramètres » : son du casque (sortie) et micro (entrée).
    /// Ouverte depuis la salle d'attente ou en jeu (Échap → Paramètres).
    /// </summary>
    public static class SettingsPanel
    {
        public static bool IsOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsOpen = false;

        public static void Close()
        {
            IsOpen = false;
            AudioPrefs.Save();
        }

        static int _tab;
        static GameAction? _waiting;

        /// <summary>Vrai pendant « Appuie sur une touche » (Échap annule au lieu de fermer).</summary>
        public static bool WaitingForKey => _waiting.HasValue;

        public static void Draw(float screenWidth, float screenHeight, ProximityVoice voice, GUIStyle label, GUIStyle small, GUIStyle title)
        {
            const float w = 700f, h = 800f;
            var box = new Rect(screenWidth / 2f - w / 2f, Mathf.Max(10f, screenHeight / 2f - h / 2f), w, h);
            UiKit.Panel(box, new Color(0.11f, 0.083f, 0.063f, 0.97f), new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.4f), 12, 1);

            float x = box.x + 30f, y = box.y + 15f, cw = w - 60f;
            GUI.Label(new Rect(box.x, y, w, 50f), UiKit.Spaced("Paramètres"), UiKit.Label(32, UiKit.Gold, TextAnchor.MiddleCenter, true, true));
            y += 58f;

            // Onglets.
            int tab = UiKit.Segments(new Rect(x, y, cw, 40f), new[] { "Son et micro", "Image", "Touches" }, _tab, true, 18);
            if (tab != _tab)
            {
                _tab = tab;
                _waiting = null;
                UiKit.CloseDropdowns();
            }
            y += 50f;

            if (_tab == 2) DrawKeys(x, y, cw, label, small);
            else if (_tab == 1) DrawImage(x, y, cw, label, small);
            else DrawAudio(x, y, cw, voice, label, small);

            if (UiKit.Button(new Rect(box.x + w / 2f - 110f, box.y + h - 64f, 220f, 48f), "Fermer"))
                Close();
            UiKit.DrawDeferred();
        }

        static void DrawKeys(float x, float y, float cw, GUIStyle label, GUIStyle small)
        {
            // Une touche est en attente : la prochaine touche appuyée la remplace.
            if (_waiting.HasValue)
            {
                var pressed = KeyBindings.AnyKeyPressedThisFrame();
                if (pressed == UnityEngine.InputSystem.Key.Escape) _waiting = null;
                else if (pressed != UnityEngine.InputSystem.Key.None)
                {
                    // Si la touche servait déjà à autre chose, on échange les deux.
                    var action = _waiting.Value;
                    var old = KeyBindings.Get(action);
                    foreach (GameAction other in System.Enum.GetValues(typeof(GameAction)))
                        if (other != action && KeyBindings.Get(other) == pressed) KeyBindings.Set(other, old);
                    KeyBindings.Set(action, pressed);
                    _waiting = null;
                }
            }

            GUI.Label(new Rect(x, y, cw, 30f), "Clique sur une touche puis appuie sur la nouvelle (Échap pour annuler).", small);
            y += 34f;
            foreach (GameAction action in System.Enum.GetValues(typeof(GameAction)))
            {
                GUI.Label(new Rect(x, y + 3f, cw - 200f, 30f), KeyBindings.ActionName(action), label);
                string keyText = _waiting == action ? "Appuie sur une touche..." : KeyBindings.KeyName(action);
                if (GUI.Button(new Rect(x + cw - 190f, y, 190f, 32f), keyText)) _waiting = action;
                y += 36f;
            }
            if (GUI.Button(new Rect(x, y + 6f, 260f, 34f), "Touches par défaut"))
            {
                KeyBindings.ResetAll();
                _waiting = null;
            }
        }

        static void DrawAudio(float x, float y, float cw, ProximityVoice voice, GUIStyle label, GUIStyle small)
        {
            // Les mêmes réglages que dans le lobby, plus le volume du micro.
            LobbyMenu.DrawAudio(new Rect(x, y, cw, 470f), voice);
            y += 486f;
            UiKit.Caption(new Rect(x, y, cw, 22f), "Volume du micro (ce que les autres entendent)");
            y += 22f;
            float gain = UiKit.Slider(new Rect(x, y, cw, 26f), AudioPrefs.MicGain, 0.2f, 4f);
            if (!Mathf.Approximately(gain, AudioPrefs.MicGain))
            {
                AudioPrefs.MicGain = gain;
                AudioPrefs.Apply();
            }
        }

        static void DrawImage(float x, float y, float cw, GUIStyle label, GUIStyle small)
        {
            float v = Brightness.Value;
            v = Slider(x, ref y, cw, "Luminosité", v, Brightness.Min, Brightness.Max, label, (v >= 0f ? "+" : "") + Mathf.RoundToInt(v * 100f));
            Brightness.Value = v;
            GUI.Label(new Rect(x, y, cw, 60f), "Règle-la pour que le symbole du milieu soit à peine visible. L'hôtel doit rester sombre : la lampe torche est faite pour ça.", small);
            y += 66f;
            // Mire : trois carrés presque noirs.
            for (int i = 0; i < 3; i++)
                UiKit.Panel(new Rect(x + cw / 2f - 150f + i * 105f, y, 90f, 90f), new Color(0.02f + i * 0.025f, 0.02f + i * 0.025f, 0.02f + i * 0.025f, 1f), new Color(1f, 1f, 1f, 0.15f), 4, 1);
            y += 104f;
            if (UiKit.Button(new Rect(x + cw / 2f - 110f, y, 220f, 42f), "Par défaut")) Brightness.Value = 0f;
            y += 62f;

            // Pixelisation (style rétro) : 4 boutons.
            GUI.Label(new Rect(x, y, cw, 30f), "Pixelisation (style rétro)", label);
            y += 34f;
            float bw = (cw - 3f * 8f) / 4f;
            for (int i = 0; i < Pixelation.Names.Length; i++)
            {
                string text = Pixelation.Level == i ? "▶ " + Pixelation.Names[i] : Pixelation.Names[i];
                if (UiKit.Button(new Rect(x + i * (bw + 8f), y, bw, 40f), text)) Pixelation.Level = i;
            }
        }

        static float Slider(float x, ref float y, float width, string text, float value, float min, float max, GUIStyle label, string valueText)
        {
            GUI.Label(new Rect(x, y, width - 90f, 30f), text, label);
            GUI.Label(new Rect(x + width - 90f, y, 90f, 30f), valueText, label);
            y += 32f;
            value = GUI.HorizontalSlider(new Rect(x, y, width, 22f), value, min, max);
            y += 30f;
            return value;
        }

        static string Percent(float value) => Mathf.RoundToInt(value * 100f) + " %";
    }
}
