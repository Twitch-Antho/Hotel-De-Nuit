using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Voyant qui clignote doucement (talkie de l'Équipier) : allumé, puis éteint un instant.</summary>
    public class SlowBlink : MonoBehaviour
    {
        public Renderer[] renderers;
        public Light[] lights;
        public float period = 1.6f, onFraction = 0.7f;
        float _offset;

        void Awake() => _offset = Random.value * period;

        void Update()
        {
            bool on = Mathf.Repeat(Time.time + _offset, period) < period * onFraction;
            if (renderers != null) foreach (var r in renderers) if (r != null && r.enabled != on) r.enabled = on;
            if (lights != null) foreach (var l in lights) if (l != null && l.enabled != on) l.enabled = on;
        }
    }
}
