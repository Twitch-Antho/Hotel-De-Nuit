using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Budget d'ombres : une lampe ponctuelle avec ombres coûte 6 ombres (une par face d'un cube), et URP
    /// n'en loge qu'un nombre limité dans son atlas (sinon il baisse la qualité et inonde le journal d'avertissements).
    /// Seules les lampes ponctuelles les plus proches de la caméra gardent leurs ombres ; les spots (lampes torches)
    /// ne sont pas concernés. Démarre tout seul au chargement de la scène.
    /// </summary>
    public class ShadowBudget : MonoBehaviour
    {
        [Tooltip("Nombre de lampes ponctuelles qui gardent leurs ombres en même temps.")]
        public int maxShadowedPointLights = 4;
        [Tooltip("Au-delà de cette distance (m), une lampe perd ses ombres.")]
        public float maxDistance = 18f;
        public float refreshInterval = 0.4f;

        readonly List<Light> _lights = new();
        readonly List<Light> _sorted = new();
        float _timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (FindAnyObjectByType<ShadowBudget>() != null) return;
            new GameObject("Budget d'ombres").AddComponent<ShadowBudget>();
        }

        void Start()
        {
            // Les lampes ponctuelles prévues avec ombres (choisies par le constructeur du niveau).
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.type == LightType.Point && l.shadows != LightShadows.None) _lights.Add(l);
            foreach (var l in _lights) l.shadows = LightShadows.None;
        }

        void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = refreshInterval;
            var cam = Camera.main;
            if (cam == null) return;
            var origin = cam.transform.position;

            _sorted.Clear();
            foreach (var l in _lights)
                if (l != null && l.isActiveAndEnabled && (l.transform.position - origin).sqrMagnitude < maxDistance * maxDistance) _sorted.Add(l);
            _sorted.Sort((a, b) => (a.transform.position - origin).sqrMagnitude.CompareTo((b.transform.position - origin).sqrMagnitude));

            foreach (var l in _lights)
            {
                if (l == null) continue;
                int rank = _sorted.IndexOf(l);
                var wanted = rank >= 0 && rank < maxShadowedPointLights ? LightShadows.Soft : LightShadows.None;
                if (l.shadows != wanted) l.shadows = wanted;
            }
        }
    }
}
