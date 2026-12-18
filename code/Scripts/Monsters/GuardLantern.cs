using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Lanterne d'un garde d'étage (Level 4, d'après la planche de Claude Design) : elle balaie devant lui ET elle
    /// sert de champ de vision. Ce que la lumière touche, le garde le voit : le joueur lit d'un coup d'œil où il regarde.
    ///
    /// Le balayage est calculé à partir du temps serveur : tous les clients voient exactement le même mouvement
    /// sans rien synchroniser. Le mode et le point visé suivent l'état du garde (déjà synchronisé par GuardMonster).
    /// </summary>
    public class GuardLantern : MonoBehaviour
    {
        public enum Mode : byte { Patrouille, Inspection, Enquete, Poursuite, Eteinte }

        [Tooltip("Pivot qui tourne (enfant du garde, à hauteur de la lanterne). La Spot Light est son enfant.")]
        public Transform pivot;
        public Light spot;
        [Tooltip("Halo autour de la flamme (point light faible), éteint avec la lanterne.")]
        public Light glow;
        [Tooltip("Verre de la lanterne (émissif), éteint avec elle.")]
        public Renderer glass;

        [Header("Balayage")]
        public float sweepAngle = 32f;
        public float sweepPeriod = 3.4f;
        public float sweepPitch = -12f;
        public float bobDegrees = 1.4f;

        [Header("Vision")]
        public float viewRange = 12f;
        [Tooltip("Ouverture totale du cône (°), = angle de la Spot Light.")]
        public float viewAngle = 40f;
        public float[] probeHeights = { 0.3f, 1.1f, 1.6f };

        [Header("Intensité")]
        public float patrolIntensity = 14f;
        public float chaseIntensity = 22f;

        public Mode CurrentMode { get; private set; } = Mode.Patrouille;

        Quaternion _baseLocal;
        float _seed = -1f;
        Vector3? _forcedPoint;

        void Awake()
        {
            if (pivot == null) pivot = transform;
            _baseLocal = pivot.localRotation;
            if (spot != null) spot.spotAngle = viewAngle;
        }

        static float NetTime()
        {
            var nm = NetworkManager.Singleton;
            return nm != null && nm.IsListening ? (float)nm.ServerTime.Time : Time.time;
        }

        public void SetMode(Mode mode)
        {
            if (mode == CurrentMode) return;
            CurrentMode = mode;
            bool on = mode != Mode.Eteinte;
            if (spot != null) spot.enabled = on;
            if (glow != null) glow.enabled = on;
            if (glass != null && glass.sharedMaterial != null)
                glass.material.SetColor("_EmissionColor", on ? new Color(1f, 0.81f, 0.44f) * 2.2f : Color.black);
        }

        /// <summary>Pointe la lanterne vers un point précis (null = balayage normal).</summary>
        public void PointAt(Vector3? worldPoint) => _forcedPoint = worldPoint;

        /// <summary>Le point que la lanterne éclaire, à 4 m devant elle (la tête du garde le suit).</summary>
        public Vector3 AimPoint => pivot.position + pivot.forward * 4f;

        void LateUpdate()
        {
            // Décalage propre à chaque garde, le même chez tous les joueurs (tiré de son identifiant réseau).
            if (_seed < 0f) { var no = GetComponentInParent<NetworkObject>(); _seed = no != null && no.IsSpawned ? (no.NetworkObjectId % 97) * 0.37f : -1f; }
            float t = NetTime() + Mathf.Max(0f, _seed);
            float yaw = 0f, pitch = sweepPitch;
            switch (CurrentMode)
            {
                case Mode.Patrouille:
                    yaw = Mathf.Sin(t * Mathf.PI * 2f / sweepPeriod) * sweepAngle;
                    break;
                case Mode.Inspection: // devant une porte : droit devant, plus bas
                    yaw = Mathf.Sin(t * 1.7f) * 6f;
                    pitch = sweepPitch - 10f;
                    break;
                case Mode.Enquete: // bruit entendu : balayage plus large et plus lent, à hauteur d'homme
                    yaw = Mathf.Sin(t * Mathf.PI * 2f / (sweepPeriod * 1.6f)) * sweepAngle * 1.5f;
                    pitch = -4f;
                    break;
                case Mode.Poursuite: // droit devant, la lanterne saute avec la course
                    yaw = Mathf.Sin(t * 9f) * 4f;
                    pitch = -6f + Mathf.Sin(t * 18f) * 3f;
                    break;
            }
            pitch += Mathf.Sin(t * 7.3f) * bobDegrees;
            var target = _baseLocal * Quaternion.Euler(pitch, yaw, 0f);
            if (_forcedPoint.HasValue && pivot.parent != null)
            {
                var dir = _forcedPoint.Value - pivot.position;
                if (dir.sqrMagnitude > 0.01f)
                    target = Quaternion.Inverse(pivot.parent.rotation) * Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
            pivot.localRotation = Quaternion.Slerp(pivot.localRotation, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (spot != null)
                spot.intensity = Mathf.Lerp(spot.intensity, CurrentMode == Mode.Poursuite ? chaseIntensity : patrolIntensity, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (glow != null) glow.intensity = 0.9f + Mathf.PerlinNoise(t * 3f, Mathf.Max(0f, _seed)) * 0.5f; // la flamme vacille
        }

        /// <summary>Le point est-il dans la lumière (cône + portée + rien entre les deux, sauf « target » lui-même) ?</summary>
        public bool IsLit(Vector3 point, Transform target)
        {
            if (CurrentMode == Mode.Eteinte || spot == null) return false;
            var origin = spot.transform.position;
            var to = point - origin;
            float distance = to.magnitude;
            if (distance > viewRange || distance < 0.01f) return false;
            if (Vector3.Angle(spot.transform.forward, to) > viewAngle * 0.5f) return false;
            if (Physics.Raycast(origin, to / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
                return target != null && hit.collider.transform.IsChildOf(target);
            return true;
        }

        /// <summary>Le joueur est-il vu ? Vu si la lumière touche ses pieds, son torse ou sa tête. (Serveur.)</summary>
        public bool CanSee(PlayerNetwork player)
        {
            if (player == null || player.IsDead || player.IsHidden) return false;
            foreach (float h in probeHeights)
                if (IsLit(player.transform.position + Vector3.up * h, player.transform)) return true;
            return false;
        }
    }
}
