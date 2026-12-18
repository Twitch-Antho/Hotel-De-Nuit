using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Brume propre à une zone (l'entrée garde l'ancienne brume, la boutique presque aucune) :
    /// quand la caméra y entre, la brume passe en douceur aux réglages de la zone, puis revient en sortant.
    /// Plusieurs zones cohabitent : une seule d'entre elles applique le mélange de toutes.
    /// Le post-traitement de chaque zone est géré par un Volume local sur le même objet.
    /// </summary>
    public class AmbianceZone : MonoBehaviour
    {
        public Bounds bounds;
        public Color fogColor = new(0.01f, 0.01f, 0.015f);
        public float fogDensity = 0.024f;
        [Tooltip("Vitesse du fondu de brume en entrant / sortant.")]
        public float blendSpeed = 2f;

        static readonly List<AmbianceZone> Zones = new();
        static bool _hasBase;
        static Color _baseColor;
        static float _baseDensity;
        float _blend;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Zones.Clear();
            _hasBase = false;
        }

        void OnEnable()
        {
            if (!_hasBase)
            {
                _baseColor = RenderSettings.fogColor;
                _baseDensity = RenderSettings.fogDensity;
                _hasBase = true;
            }
            Zones.Add(this);
        }

        void OnDisable()
        {
            Zones.Remove(this);
            if (Zones.Count > 0) return;
            RenderSettings.fogColor = _baseColor;
            RenderSettings.fogDensity = _baseDensity;
            _hasBase = false;
        }

        void LateUpdate()
        {
            if (Zones.Count == 0 || Zones[0] != this) return; // la première zone applique pour toutes
            var cam = Camera.main;
            if (cam == null) return;
            var color = _baseColor;
            float density = _baseDensity;
            foreach (var zone in Zones)
            {
                bool inside = zone.bounds.Contains(cam.transform.position);
                zone._blend = Mathf.MoveTowards(zone._blend, inside ? 1f : 0f, Time.deltaTime * zone.blendSpeed);
                color = Color.Lerp(color, zone.fogColor, zone._blend);
                density = Mathf.Lerp(density, zone.fogDensity, zone._blend);
            }
            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = density;
        }
    }
}
