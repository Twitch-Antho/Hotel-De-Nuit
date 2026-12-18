using UnityEngine;
using UnityEngine.InputSystem;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Lampe torche : F pour allumer/éteindre, batterie qui se vide,
    /// grésillement quand la batterie est faible, et léger retard
    /// sur les mouvements de la caméra pour un effet plus naturel.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class Flashlight : MonoBehaviour
    {
        [Header("Batterie (en secondes d'éclairage)")]
        public float maxBattery = 180f;
        public float battery = 180f;
        [Range(0f, 1f)] public float lowBatteryThreshold = 0.2f;
        [Tooltip("Vitesse à laquelle la batterie se vide (1 = une seconde de batterie par seconde allumée).")]
        public float drainRate = 0.85f;

        [Header("Lumière")]
        public bool isOn = true;
        public float intensity = 6f;

        [Header("Réseau")]
        [Tooltip("Faux pour la lampe des autres joueurs : pas de touche F ni de batterie, l'état vient du réseau.")]
        public bool isLocalPlayer = true;
        [Tooltip("Faux si le joueur n'a pas de lampe dans son inventaire.")]
        public bool hasFlashlight = true;

        [Header("Lampe en main (vue à la 1re personne)")]
        [Tooltip("Le modèle de la lampe tenue en main, vu seulement par son propriétaire tant qu'il a la lampe.")]
        public GameObject viewModel;
        [Tooltip("Le verre de la lampe : lumineux quand elle est allumée.")]
        public Renderer lens;
        public Material lensOn, lensOff;

        [Header("Retard sur la caméra")]
        [Tooltip("Plus c'est haut, plus la lampe suit vite la caméra.")]
        public float followSharpness = 14f;

        [Header("Affichage de test")]
        public bool showDebugHud = true;

        public float BatteryPercent => maxBattery > 0f ? battery / maxBattery : 0f;
        public bool IsLit => hasFlashlight && isOn;

        Light _light;
        Transform _followTarget;
        Quaternion _smoothedRotation;

        void Awake()
        {
            _light = GetComponent<Light>();
            _followTarget = transform.parent;
            _smoothedRotation = transform.rotation;
            if (_followTarget != null) _lastPosition = _followTarget.position;
        }

        void Update()
        {
            // La lampe en main : seulement chez le joueur qui la porte (les autres la voient dans la main de son corps).
            bool showModel = isLocalPlayer && hasFlashlight;
            if (viewModel != null && viewModel.activeSelf != showModel) viewModel.SetActive(showModel);
            if (lens != null && lensOn != null && lensOff != null)
            {
                var wanted = hasFlashlight && isOn ? lensOn : lensOff;
                if (lens.sharedMaterial != wanted) lens.sharedMaterial = wanted;
            }

            if (!hasFlashlight)
            {
                _light.enabled = false;
                return;
            }

            if (isLocalPlayer)
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && KeyBindings.Pressed(GameAction.Lampe))
                    isOn = !isOn && battery > 0f;

                if (isOn)
                {
                    battery = Mathf.Max(0f, battery - Time.deltaTime * drainRate);
                    if (battery <= 0f) isOn = false;
                }
            }

            _light.enabled = isOn;
            if (!isOn) return;

            // Batterie faible : la lumière faiblit et grésille.
            float level = 1f;
            if (BatteryPercent < lowBatteryThreshold)
            {
                float lowness = 1f - BatteryPercent / lowBatteryThreshold; // 0 -> 1
                float noise = Mathf.PerlinNoise(Time.time * 12f, 0f);
                level = Mathf.Lerp(1f, 0.35f, lowness);
                if (noise < 0.25f * lowness) level *= 0.1f; // coupure brève
            }
            _light.intensity = intensity * level;
        }

        [Header("Balancement")]
        [Tooltip("Amplitude (degrés) du balancement quand on marche ; doublée en courant.")]
        public float walkSway = 0.9f;
        [Tooltip("Respiration à l'arrêt (degrés).")]
        public float idleSway = 0.25f;

        Vector3 _lastPosition;
        float _speed, _stepPhase;

        void LateUpdate()
        {
            if (_followTarget == null) return;
            float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            _smoothedRotation = Quaternion.Slerp(_smoothedRotation, _followTarget.rotation, t);

            // La lampe est tenue à la main : elle suit les pas (en 8 couché) et la respiration.
            var delta = _followTarget.position - _lastPosition;
            delta.y = 0f;
            _lastPosition = _followTarget.position;
            float speed = Mathf.Min(delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f), 8f);
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-6f * Time.deltaTime));
            _stepPhase += Time.deltaTime * Mathf.Lerp(0f, 11f, Mathf.Clamp01(_speed / 5f));
            float walk = Mathf.Clamp01(_speed / 3f) * walkSway * (1f + Mathf.Clamp01((_speed - 3f) / 2f));
            float pitch = Mathf.Sin(_stepPhase * 2f) * walk * 0.6f + Mathf.Sin(Time.time * 1.3f) * idleSway;
            float yaw = Mathf.Sin(_stepPhase) * walk + Mathf.Sin(Time.time * 0.7f + 1f) * idleSway * 0.6f;
            transform.rotation = _smoothedRotation * Quaternion.Euler(pitch, yaw, 0f);
        }

        /// <summary>Appelé plus tard par les piles achetées à la boutique.</summary>
        public void Recharge(float seconds)
        {
            battery = Mathf.Min(maxBattery, battery + seconds);
        }

        void OnGUI()
        {
            if (!showDebugHud || !isLocalPlayer || !hasFlashlight) return;
            var gm = HotelDeNuit.Game.GameManager.Instance;
            if (gm != null && gm.Phase.Value == HotelDeNuit.Game.GamePhase.Attente) return; // lobby : pas de HUD
            GUI.matrix = Matrix4x4.identity;
            const float w = 160f, h = 14f;
            var back = new Rect(20f, Screen.height - 40f, w, h);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(back, Texture2D.whiteTexture);
            GUI.color = BatteryPercent < lowBatteryThreshold ? new Color(0.9f, 0.3f, 0.2f) : new Color(0.9f, 0.85f, 0.6f);
            GUI.DrawTexture(new Rect(back.x + 2f, back.y + 2f, (w - 4f) * BatteryPercent, h - 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
