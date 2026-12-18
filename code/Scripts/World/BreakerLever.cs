using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Disjoncteur (Level 3) : à chaque coupure, son levier retombe. On le relève (E) pour rallumer.
    /// Voyant rouge clignotant pendant la coupure, vert sinon.
    /// </summary>
    public class BreakerLever : MonoBehaviour, IInteractable
    {
        public Transform handle;
        [Tooltip("Rotation du levier quand le courant est coupé (levier tombé).")]
        public Vector3 trippedEuler = new(100f, 0f, 0f);
        public Renderer statusLamp;
        public Light statusLight;
        public AudioSource audioSource;

        Quaternion _up;
        float _down;
        bool _wasOn = true;
        MaterialPropertyBlock _block;

        void Awake()
        {
            if (handle != null) _up = handle.localRotation;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            // Level 6 : le levier retombe aussi quand une zone de néons s'éteint.
            bool on = gm == null || (gm.PowerOn.Value && gm.DarkZones.Value == 0);
            if (on != _wasOn && audioSource != null) audioSource.PlayOneShot(ProceduralAudio.LeverDeparture(), on ? 0.5f : 0.8f);
            _wasOn = on;
            _down = Mathf.MoveTowards(_down, on ? 0f : 1f, Time.deltaTime * 6f);
            if (handle != null) handle.localRotation = Quaternion.Slerp(_up, _up * Quaternion.Euler(trippedEuler), _down);

            var color = on ? new Color(0.2f, 1f, 0.3f) : (Mathf.Repeat(Time.time, 0.8f) < 0.4f ? new Color(1f, 0.1f, 0.05f) : new Color(0.2f, 0.02f, 0.01f));
            _block ??= new MaterialPropertyBlock();
            if (statusLamp != null)
            {
                _block.SetColor("_BaseColor", color);
                _block.SetColor("_EmissionColor", color * 3f);
                statusLamp.SetPropertyBlock(_block);
            }
            if (statusLight != null) statusLight.color = color;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || (gm.PowerOn.Value && gm.DarkZones.Value == 0)) return null;
            return gm.DarkZones.Value != 0 ? "Relever le disjoncteur général (rallumer les néons)" : "Relever le levier du disjoncteur";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.ResetBreakerRpc();
    }
}
