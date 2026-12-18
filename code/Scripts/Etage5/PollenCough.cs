using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HotelDeNuit.Etage5
{
    /// <summary>
    /// Le pollen de la Fleur-Gueule (Étage 5), chez le joueur local.
    /// Dans le nuage (près de la fleur sortie de terre), le pollen monte : à saturation, le joueur tousse.
    /// Une toux, c'est du bruit (la Fleur-Gueule l'entend) et tout le monde l'entend autour.
    /// Retenir sa respiration (B, maintenu) protège du pollen, mais le souffle s'épuise en 8 secondes ;
    /// à bout de souffle, on reprend son air en toussant.
    /// </summary>
    public class PollenCough : MonoBehaviour
    {
        public float cloudRadius = 4f;
        [Tooltip("Secondes dans le nuage avant de tousser.")]
        public float timeToCough = 2.5f;
        [Tooltip("Durée maximale d'apnée (s).")]
        public float breathSeconds = 8f;
        public float breathRecovery = 5f;
        public Key holdBreathKey = Key.B;

        float _pollen;
        float _breath = 1f;
        bool _holding, _exhausted;
        float _coughCooldown;
        GUIStyle _label;

        void Update()
        {
            var local = PlayerNetwork.Local;
            var game = Etage5Game.Instance;
            if (local == null || local.IsDead || game == null) { _pollen = 0f; _holding = false; return; }

            var keyboard = Keyboard.current;
            bool wantHold = keyboard != null && keyboard[holdBreathKey].isPressed && !_exhausted && !local.Controller.inputLocked;
            _holding = wantHold;
            if (_holding)
            {
                _breath -= Time.deltaTime / breathSeconds;
                if (_breath <= 0f)
                {
                    _breath = 0f;
                    _exhausted = true; // plus d'air : on reprend son souffle en toussant
                    Cough(local, game);
                }
            }
            else
            {
                _breath = Mathf.Min(1f, _breath + Time.deltaTime / breathRecovery);
                if (_exhausted && _breath > 0.3f) _exhausted = false;
            }

            var fleur = FleurGueuleMonster.Instance;
            bool inCloud = fleur != null && fleur.Surfaced && Vector3.Distance(local.transform.position + Vector3.up * 1.6f, fleur.HeadPosition) < cloudRadius;
            if (inCloud && !_holding) _pollen += Time.deltaTime / timeToCough;
            else _pollen = Mathf.Max(0f, _pollen - Time.deltaTime / timeToCough);

            _coughCooldown -= Time.deltaTime;
            if (_pollen >= 1f)
            {
                _pollen = 0.35f;
                Cough(local, game);
            }
        }

        void Cough(PlayerNetwork local, Etage5Game game)
        {
            if (_coughCooldown > 0f) return;
            _coughCooldown = 1.2f;
            local.EmitNoise(0.85f, NoiseKind.Voix);
            game.CoughRpc(local.transform.position + Vector3.up * 1.6f);
        }

        void OnGUI()
        {
            var local = PlayerNetwork.Local;
            if (local == null || local.IsDead || World.BasementCinematic.IsPlaying) return;
            if (_breath >= 1f && _pollen <= 0.01f && !_holding) return;
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;
            _label ??= new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            float x = w / 2f - 130f, y = 1080f - 230f;
            Bar(new Rect(x, y, 260f, 12f), _breath, _exhausted ? new Color(0.9f, 0.3f, 0.2f) : new Color(0.6f, 0.85f, 1f), "Souffle");
            if (_pollen > 0.01f) Bar(new Rect(x, y + 32f, 260f, 12f), _pollen, new Color(0.85f, 1f, 0.3f), "Pollen");
            // Apnée : les bords de l'écran s'assombrissent.
            if (_holding)
            {
                GUI.color = new Color(0f, 0f, 0.03f, (1f - _breath) * 0.45f);
                GUI.DrawTexture(new Rect(0f, 0f, w, 1080f), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            GUI.matrix = Matrix4x4.identity;
        }

        void Bar(Rect r, float value, Color color, string text)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x, r.y - 20f, r.width, 18f), text, _label);
        }
    }
}
