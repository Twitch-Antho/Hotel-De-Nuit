using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Petites LED des baies de serveurs : quelques-unes clignotent au hasard.</summary>
    public class BlinkingLeds : MonoBehaviour
    {
        public Renderer[] leds;
        float _next;

        void Update()
        {
            if (leds == null || leds.Length == 0 || Time.time < _next) return;
            _next = Time.time + Random.Range(0.05f, 0.18f);
            var r = leds[Random.Range(0, leds.Length)];
            if (r != null) r.enabled = !r.enabled;
        }
    }
}
