using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// La servante du Level 10 (l'ampoule nue qu'on laisse allumée la nuit sur la scène des vrais théâtres) : elle projette
    /// sur le rideau l'ombre d'un homme en haut-de-forme... sans personne devant. Si on s'approche de trop près, l'ombre
    /// n'est plus là ; elle revient quand on s'éloigne. Effet à l'écran de chaque joueur.
    /// </summary>
    public class TopHatShadow : MonoBehaviour
    {
        [Tooltip("La silhouette invisible (elle ne fait que de l'ombre).")]
        public GameObject silhouette;
        public Light bulb;
        public float hideDistance = 4.5f, showDistance = 8f;
        float _base, _blink = -1f;
        Vector3 _home;

        void Awake()
        {
            if (bulb != null) _base = bulb.intensity;
            if (silhouette != null) _home = silhouette.transform.localPosition;
        }

        void Update()
        {
            var me = PlayerNetwork.Local;
            if (silhouette == null || me == null) return;
            float d = Vector3.Distance(me.transform.position, transform.position);
            if (d > 70f) return;
            bool show = silhouette.activeSelf ? d > hideDistance : d > showDistance;
            if (show != silhouette.activeSelf && _blink < 0f) _blink = 0.16f; // l'ampoule saute, et l'ombre a changé
            if (_blink >= 0f)
            {
                _blink -= Time.deltaTime;
                if (_blink < 0.06f && silhouette.activeSelf != show) silhouette.SetActive(show);
            }
            if (bulb != null) bulb.intensity = _blink >= 0f ? 0.1f : _base * (0.96f + 0.04f * Mathf.Sin(Time.time * 11f));
            // Presque immobile : il respire, ou c'est le courant d'air.
            silhouette.transform.localPosition = _home + Vector3.right * (Mathf.Sin(Time.time * 0.45f) * 0.03f);
        }
    }
}
