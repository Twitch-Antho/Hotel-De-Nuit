using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Caméra de surveillance (Level 4) : elle balaie le couloir de gauche à droite. Si elle filme un joueur,
    /// le garde le plus proche vient voir. Le générateur coupé, elle s'éteint (voyant éteint, plus de balayage).
    /// La détection tourne sur le serveur ; le mouvement et le voyant sur tous les clients.
    /// </summary>
    public class SecurityCamera : MonoBehaviour
    {
        [Tooltip("Partie qui pivote (la tête de la caméra).")]
        public Transform head;
        public Renderer led;
        [Tooltip("Repère de l'objectif (son avant = la direction filmée). Sinon : l'avant de la tête.")]
        public Transform lens;
        [Tooltip("Le voyant est dessiné dans la texture d'émission du modèle : on ne change que l'émission, pas la couleur du boîtier.")]
        public bool ledEmissionOnly;
        public float sweepAngle = 35f;
        public float sweepSpeed = 0.35f;
        public float range = 13f;
        public float fieldOfView = 38f;
        public float reportCooldown = 5f;

        Quaternion _rest;
        float _sightTimer, _lastReport = -100f, _seenFlash;
        MaterialPropertyBlock _block;

        void Awake()
        {
            if (head != null) _rest = head.localRotation;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool on = gm == null || gm.CamerasOn.Value;
            if (head != null && on)
                head.localRotation = _rest * Quaternion.Euler(0f, Mathf.Sin(Time.time * sweepSpeed + transform.position.z) * sweepAngle, 0f);

            // Voyant : rouge fixe en marche, clignote vite quand elle filme quelqu'un, éteint sans courant.
            _seenFlash -= Time.deltaTime;
            Color color = !on ? Color.black : _seenFlash > 0f && Mathf.Repeat(Time.time, 0.2f) < 0.1f ? Color.white : new Color(1f, 0.05f, 0.03f);
            if (led != null)
            {
                _block ??= new MaterialPropertyBlock();
                if (!ledEmissionOnly) _block.SetColor("_BaseColor", color);
                _block.SetColor("_EmissionColor", color * 4f);
                led.SetPropertyBlock(_block);
            }

            if (!on || gm == null || !gm.IsServer || gm.Phase.Value != GamePhase.Exploration || head == null) return;
            _sightTimer -= Time.deltaTime;
            if (_sightTimer > 0f) return;
            _sightTimer = 0.3f;
            var eye = lens != null ? lens : head; // l'objectif réel (le modèle du pack ne regarde pas forcément vers son +z)
            var seen = Vision.Closest(eye.position + eye.forward * 0.2f, eye.forward, range, fieldOfView);
            if (seen == null) return;
            _seenFlash = 1.5f;
            if (Time.time - _lastReport < reportCooldown) return;
            _lastReport = Time.time;
            gm.ReportCameraSighting(seen);
        }
    }
}
