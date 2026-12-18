using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Portail en fer forgé devant l'hôtel (Level 1) : deux battants sur charnières, ouverts seulement pendant
    /// la cinématique de départ du camion (TruckCinematic). Purement visuel et local : la collision de la grille ne bouge pas.
    /// </summary>
    public class HotelGate : MonoBehaviour
    {
        public static HotelGate Instance { get; private set; }

        public Transform leftLeaf;
        public Transform rightLeaf;
        [Tooltip("Angle d'ouverture des battants (vers la cour).")]
        public float openAngle = 95f;

        Quaternion _leftRest, _rightRest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            if (leftLeaf != null) _leftRest = leftLeaf.localRotation;
            if (rightLeaf != null) _rightRest = rightLeaf.localRotation;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>0 = fermé, 1 = grand ouvert. Les battants s'ouvrent vers l'hôtel.</summary>
        public void SetOpen(float amount)
        {
            float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(amount)) * openAngle;
            if (leftLeaf != null) leftLeaf.localRotation = _leftRest * Quaternion.Euler(0f, -a, 0f);
            if (rightLeaf != null) rightLeaf.localRotation = _rightRest * Quaternion.Euler(0f, a, 0f);
        }
    }
}
