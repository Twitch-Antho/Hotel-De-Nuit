using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Une machine à coudre à pédale de la costumerie. E : elle démarre (la Costumière vient finir la couture, 20 s).
    /// De temps en temps, une machine démarre toute seule par rafales (juste le son).
    /// </summary>
    public class SewingMachine : MonoBehaviour, IInteractable
    {
        public int index;
        public Transform needle;
        public Transform wheel;
        public AudioSource audioSource;
        [Tooltip("Où la Costumière se place pour coudre.")]
        public Transform seat;

        float _ambient;
        bool _wasOn;

        public Vector3 SeatPosition => seat != null ? seat.position : transform.position + transform.forward * 0.8f;

        void Start() => _ambient = Random.Range(25f, 70f);

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || gm.SewingMachineOn.Value >= 0) return null;
            return "Démarrer la machine à coudre (elle viendra finir la couture)";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance?.StartSewingRpc(index);

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool on = gm.SewingMachineOn.Value == index && gm.Phase.Value == GamePhase.Exploration;
            if (on && !_wasOn && audioSource != null) { audioSource.clip = CostumeSounds.Sewing(); audioSource.loop = true; audioSource.Play(); }
            if (!on && _wasOn && audioSource != null) audioSource.Stop();
            _wasOn = on;
            if (on)
            {
                if (needle != null) needle.localPosition = new Vector3(needle.localPosition.x, 0.02f * Mathf.Sin(Time.time * 60f), needle.localPosition.z);
                if (wheel != null) wheel.Rotate(720f * Time.deltaTime, 0f, 0f, Space.Self);
                return;
            }
            // Rafales toutes seules (ambiance, en exploration au Level 8).
            if (gm.Phase.Value != GamePhase.Exploration || audioSource == null) return;
            _ambient -= Time.deltaTime;
            if (_ambient > 0f) return;
            _ambient = Random.Range(35f, 90f);
            audioSource.PlayOneShot(CostumeSounds.Sewing(), 0.55f);
        }
    }

}
