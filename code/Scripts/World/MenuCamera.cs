using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Caméra du menu, coupée dès que le joueur local apparaît.
    /// Basse dans la rue, elle dérive très lentement (quelques centimètres, boucle de 20 s).
    /// Quand on crée ou rejoint une partie, elle avance vers le camion et entre par les portes arrière (FlyIn).
    /// </summary>
    public class MenuCamera : MonoBehaviour
    {
        static MenuCamera _instance;

        [Tooltip("Point juste à l'intérieur des portes arrière du camion du menu (fin de la transition).")]
        public Transform truckInside;
        [Tooltip("Point devant les portes du camion (milieu de la transition).")]
        public Transform truckDoor;

        Vector3 _position;
        Quaternion _rotation;
        float _flyStart = -1f, _flyDuration = 1.5f;
        Vector3 _flyFromPos;
        Quaternion _flyFromRot;

        /// <summary>La caméra du menu est affichée (on est au menu principal).</summary>
        public static bool Active => _instance != null && _instance.isActiveAndEnabled;

        /// <summary>0 → 1 pendant l'entrée dans le camion (1 = arrivé), -1 sinon.</summary>
        public static float FlyProgress => _instance == null || _instance._flyStart < 0f ? -1f
            : Mathf.Clamp01((Time.unscaledTime - _instance._flyStart) / _instance._flyDuration);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        void Awake()
        {
            _instance = this;
            _position = transform.position;
            _rotation = transform.rotation;
        }

        void OnEnable() => _flyStart = -1f;

        /// <summary>Lance l'entrée dans le camion (durée en secondes).</summary>
        public static void FlyIn(float duration)
        {
            if (_instance == null || _instance.truckInside == null) return;
            _instance._flyStart = Time.unscaledTime;
            _instance._flyDuration = duration;
            _instance._flyFromPos = _instance.transform.position;
            _instance._flyFromRot = _instance.transform.rotation;
        }

        /// <summary>Retour à la vue de la rue (transition annulée : connexion impossible...).</summary>
        public static void ResetView()
        {
            if (_instance != null) _instance._flyStart = -1f;
        }

        void LateUpdate()
        {
            if (_flyStart >= 0f && truckInside != null)
            {
                float u = Mathf.Clamp01((Time.unscaledTime - _flyStart) / _flyDuration);
                // Deux temps : on s'approche des portes (en regardant l'intérieur), puis on entre.
                var door = truckDoor != null ? truckDoor : truckInside;
                float e = u * u * (3f - 2f * u);
                Vector3 a = Vector3.Lerp(_flyFromPos, door.position, e);
                Vector3 b = Vector3.Lerp(door.position, truckInside.position, e);
                transform.position = Vector3.Lerp(a, b, e);
                var look = Quaternion.Slerp(_flyFromRot, truckInside.rotation, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.6f)));
                transform.rotation = look;
                return;
            }

            // Dérive lente : boucle parfaite de 20 s.
            float t = Time.time * Mathf.PI * 2f / 20f;
            transform.position = _position + new Vector3(Mathf.Sin(t) * 0.06f, Mathf.Sin(t * 2f) * 0.025f, Mathf.Cos(t) * 0.04f);
            transform.rotation = _rotation * Quaternion.Euler(Mathf.Sin(t * 2f + 1f) * 0.25f, Mathf.Sin(t) * 0.5f, Mathf.Sin(t + 2f) * 0.15f);
        }

        public static void SetActive(bool active)
        {
            if (_instance != null) _instance.gameObject.SetActive(active);
        }
    }
}
