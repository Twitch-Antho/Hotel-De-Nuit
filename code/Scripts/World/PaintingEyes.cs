using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Tableau hanté (Étage 5) : les pupilles suivent la caméra du joueur.
    /// Le tableau regarde vers son axe Z local ; les pupilles glissent dans leur œil
    /// (dans le plan du tableau) vers la position de la caméra.
    /// Plus tard (mise à jour) : <see cref="WatchedTime"/> servira à prévenir la Fleur-Gueule.
    /// </summary>
    public class PaintingEyes : MonoBehaviour
    {
        public Transform[] pupils;
        [Tooltip("Déplacement maximal d'une pupille (m).")]
        public float amplitude = 0.012f;
        [Tooltip("Distance à laquelle le tableau « voit » le joueur.")]
        public float sightRange = 7f;
        public float followSharpness = 10f;

        /// <summary>Depuis combien de secondes le tableau fixe le joueur (0 si personne en face).</summary>
        public float WatchedTime { get; private set; }

        Vector3[] _rest;

        void Awake()
        {
            _rest = new Vector3[pupils.Length];
            for (int i = 0; i < pupils.Length; i++) _rest[i] = pupils[i].localPosition;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || _rest == null) return;
            Vector3 local = transform.InverseTransformPoint(cam.transform.position);
            bool inFront = local.z > 0.2f && local.magnitude < sightRange;
            WatchedTime = inFront ? WatchedTime + Time.deltaTime : 0f;

            float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            for (int i = 0; i < pupils.Length; i++)
            {
                Vector3 target = _rest[i];
                if (inFront)
                {
                    Vector3 d = local - _rest[i];
                    Vector2 off = new Vector2(d.x, d.y) / Mathf.Max(d.z, 0.3f);
                    off = Vector2.ClampMagnitude(off, 1f) * amplitude;
                    target += new Vector3(off.x, off.y, 0f);
                }
                pupils[i].localPosition = Vector3.Lerp(pupils[i].localPosition, target, k);
            }
        }
    }
}
