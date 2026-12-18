using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Lampe d'hôtel qui grésille : variations d'intensité et coupures au hasard.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlickeringLight : MonoBehaviour
    {
        public float baseIntensity = 1.5f;
        [Range(0f, 1f)] public float flickerAmount = 0.4f;
        public float flickerSpeed = 8f;
        [Tooltip("Probabilité de coupure par seconde.")]
        public float blackoutChance = 0.15f;
        public Vector2 blackoutDuration = new Vector2(0.05f, 0.6f);
        [Tooltip("Objet lumineux (ampoule) à allumer/éteindre avec la lumière.")]
        public Renderer bulbRenderer;

        Light _light;
        float _seed;
        float _blackoutTimer;

        void Awake()
        {
            _light = GetComponent<Light>();
            _seed = Random.value * 100f;
        }

        void Update()
        {
            if (_blackoutTimer > 0f)
            {
                _blackoutTimer -= Time.deltaTime;
                SetLit(false);
                return;
            }

            if (Random.value < blackoutChance * Time.deltaTime)
                _blackoutTimer = Random.Range(blackoutDuration.x, blackoutDuration.y);

            float n = Mathf.PerlinNoise(_seed, Time.time * flickerSpeed);
            _light.intensity = baseIntensity * (1f - flickerAmount + flickerAmount * n);
            SetLit(true);
        }

        bool _bulbLit = true;

        void SetLit(bool lit)
        {
            _light.enabled = lit;
            if (bulbRenderer == null || lit == _bulbLit) return;
            _bulbLit = lit;
            LampGlow.SetLit(bulbRenderer, lit);
        }
    }
}
