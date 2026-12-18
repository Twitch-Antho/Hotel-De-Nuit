using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.Etage5
{
    /// <summary>
    /// La lune du Jardin d'hiver dans la scène principale : une lumière directionnelle éclaire toute la scène,
    /// donc elle ne s'allume que pendant la fouille du Level 5.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class GardenMoon : MonoBehaviour
    {
        Light _light;

        void Awake() => _light = GetComponent<Light>();

        void Update()
        {
            var gm = GameManager.Instance;
            bool on = gm != null && gm.Level.Value == GameManager.GardenLevel && gm.Phase.Value == GamePhase.Exploration;
            if (_light.enabled != on) _light.enabled = on;
        }
    }
}
