using HotelDeNuit.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Déplacement à la première personne : marcher (ZQSD/WASD), courir (Maj),
    /// s'accroupir (C ou Ctrl), sauter (Espace) et regarder à la souris.
    /// Les propriétés IsMoving / IsRunning / IsCrouching serviront plus tard
    /// au système de bruit (courir = bruyant, accroupi = discret).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Vitesses (mètres par seconde)")]
        public float walkSpeed = 3f;
        public float runSpeed = 5.5f;
        public float crouchSpeed = 1.5f;
        [Tooltip("Plus c'est haut, plus le personnage démarre et s'arrête vite.")]
        public float acceleration = 12f;

        [Header("Saut et gravité")]
        public float jumpHeight = 0.8f;
        public float gravity = -20f;

        [Header("Accroupi")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.1f;
        public float cameraStandY = 1.65f;
        public float cameraCrouchY = 0.95f;
        public float crouchTransitionSpeed = 10f;

        [Header("Regard à la souris")]
        [Tooltip("La caméra du joueur (enfant de cet objet).")]
        public Transform cameraRoot;
        [Tooltip("Degrés de rotation par pixel de souris.")]
        public float mouseSensitivity = 0.08f;
        public float maxLookAngle = 85f;

        [Header("Endurance (course)")]
        [Tooltip("Endurance perdue par seconde de course (0.2 = 5 s de course).")]
        public float staminaDrain = 0.2f;
        [Tooltip("Endurance regagnée par seconde.")]
        public float staminaRegen = 0.15f;
        [Tooltip("Pause avant que l'endurance remonte.")]
        public float staminaRegenDelay = 1f;
        [Tooltip("À bout de souffle : on peut recourir quand l'endurance remonte à ce niveau.")]
        [Range(0f, 1f)] public float staminaRecoverThreshold = 0.3f;

        [Header("Contrôlé par d'autres scripts")]
        [Tooltip("Bloque les contrôles (boutique ouverte...).")]
        public bool inputLocked;
        [Tooltip("Multiplie la vitesse (chariot chargé = plus lent).")]
        public float speedMultiplier = 1f;
        [Tooltip("Enroulé dans le ruban de la Costumière : on ne peut plus que regarder.")]
        public bool rooted;
        [Tooltip("Sac de sable porté à deux mains : plus lent, ni course ni saut.")]
        public float carryMultiplier = 1f;

        // Lu par d'autres scripts (bruit, animations...)
        public bool IsMoving { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsGrounded => _controller.isGrounded;
        public float Pitch => _pitch;
        public float Stamina { get; private set; } = 1f;
        /// <summary>Le joueur vient de sauter (pour le son).</summary>
        public event System.Action Jumped;
        public bool Exhausted { get; private set; }

        CharacterController _controller;
        Vector3 _horizontalVelocity;
        float _verticalVelocity;
        float _pitch;
        float _staminaRegenTimer;

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (cameraRoot == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraRoot = cam.transform;
            }
        }

        void Start()
        {
            LockCursor(true);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            if (!inputLocked)
            {
                // Échap libère la souris, un clic la reprend.
                if (keyboard.escapeKey.wasPressedThisFrame) LockCursor(false);
                if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);

                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    if (seated) LookSeated(mouse.delta.ReadValue());
                    else Look(mouse.delta.ReadValue());
                }
            }
            if (seated) return; // assis dans le camion : on regarde autour de soi, on ne marche pas

            HandleCrouch(keyboard);
            Move(keyboard);
        }

        /// <summary>Assis (salle d'attente dans le camion) : pas de déplacement, la tête tourne sans le corps.</summary>
        public bool seated { get; private set; }
        float _seatYaw;
        public float SeatYaw => _seatYaw;
        /// <summary>Orientation de la caméra voulue par la souris (sans les secousses).</summary>
        public Quaternion LookRotation => Quaternion.Euler(_pitch, _seatYaw, 0f);

        public void SetSeated(bool on)
        {
            if (seated == on) return;
            seated = on;
            if (!on)
            {
                transform.Rotate(Vector3.up, _seatYaw);
                _seatYaw = 0f;
            }
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            if (cameraRoot != null) cameraRoot.localRotation = LookRotation;
        }

        void LookSeated(Vector2 mouseDelta)
        {
            _seatYaw = Mathf.Clamp(_seatYaw + mouseDelta.x * mouseSensitivity, -115f, 115f);
            _pitch = Mathf.Clamp(_pitch - mouseDelta.y * mouseSensitivity, -maxLookAngle, maxLookAngle);
            if (cameraRoot != null) cameraRoot.localRotation = LookRotation;
        }

        /// <summary>Déplace le joueur d'un coup (le CharacterController doit être coupé pendant ce temps).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = wasEnabled;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
        }

        void Look(Vector2 mouseDelta)
        {
            // Gauche/droite : on tourne tout le corps.
            transform.Rotate(Vector3.up, mouseDelta.x * mouseSensitivity);

            // Haut/bas : on incline seulement la caméra, avec une limite.
            _pitch -= mouseDelta.y * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, -maxLookAngle, maxLookAngle);
            if (cameraRoot != null)
                cameraRoot.localEulerAngles = new Vector3(_pitch, 0f, 0f);
        }

        void HandleCrouch(Keyboard keyboard)
        {
            bool wantsCrouch = !inputLocked && (KeyBindings.Held(GameAction.Accroupir) || keyboard.leftCtrlKey.isPressed);

            if (wantsCrouch)
                IsCrouching = true;
            else if (IsCrouching && CanStandUp())
                IsCrouching = false;

            // Hauteur du corps et de la caméra, en douceur.
            float targetHeight = IsCrouching ? crouchHeight : standHeight;
            float t = 1f - Mathf.Exp(-crouchTransitionSpeed * Time.deltaTime);
            _controller.height = Mathf.Lerp(_controller.height, targetHeight, t);
            _controller.center = new Vector3(0f, _controller.height / 2f, 0f);

            if (cameraRoot != null)
            {
                float targetCamY = IsCrouching ? cameraCrouchY : cameraStandY;
                Vector3 p = cameraRoot.localPosition;
                p.y = Mathf.Lerp(p.y, targetCamY, t);
                cameraRoot.localPosition = p;
            }
        }

        bool CanStandUp()
        {
            // Y a-t-il un plafond juste au-dessus de la tête ?
            float radius = _controller.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (_controller.height - radius);
            float distance = standHeight - _controller.height + 0.05f;
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance,
                ~0, QueryTriggerInteraction.Ignore);
        }

        void Move(Keyboard keyboard)
        {
            // Lecture du clavier (ZQSD sur AZERTY = WASD physique, Unity gère la position des touches).
            Vector2 input = Vector2.zero;
            if (!inputLocked)
            {
                if (KeyBindings.Held(GameAction.Avancer) || keyboard.upArrowKey.isPressed) input.y += 1f;
                if (KeyBindings.Held(GameAction.Reculer) || keyboard.downArrowKey.isPressed) input.y -= 1f;
                if (KeyBindings.Held(GameAction.Droite) || keyboard.rightArrowKey.isPressed) input.x += 1f;
                if (KeyBindings.Held(GameAction.Gauche) || keyboard.leftArrowKey.isPressed) input.x -= 1f;
            }
            input = Vector2.ClampMagnitude(input, 1f);

            IsMoving = input.sqrMagnitude > 0.01f;
            bool wantsRun = IsMoving && !IsCrouching && carryMultiplier >= 1f && KeyBindings.Held(GameAction.Courir) && input.y > 0f;
            IsRunning = wantsRun && !Exhausted;
            UpdateStamina();

            float speed = (IsCrouching ? crouchSpeed : (IsRunning ? runSpeed : walkSpeed)) * speedMultiplier * carryMultiplier * (rooted ? 0f : 1f);
            Vector3 targetVelocity = (transform.right * input.x + transform.forward * input.y) * speed;
            float t = 1f - Mathf.Exp(-acceleration * Time.deltaTime);
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, targetVelocity, t);

            // Gravité et saut.
            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f; // reste collé au sol
            if (_controller.isGrounded && !IsCrouching && !inputLocked && !rooted && carryMultiplier >= 1f && KeyBindings.Pressed(GameAction.Sauter))
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                Jumped?.Invoke();
            }
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = _horizontalVelocity + Vector3.up * _verticalVelocity;
            _controller.Move(motion * Time.deltaTime);
        }

        /// <summary>Niveau de l'amélioration « Entraînement » achetée par l'équipe.</summary>
        static int StaminaLevel => GameManager.Instance != null ? GameManager.Instance.StaminaUpgrades.Value : 0;

        /// <summary>Courir vide l'endurance ; à zéro, on est essoufflé jusqu'à ce qu'elle remonte un peu.</summary>
        void UpdateStamina()
        {
            if (IsRunning)
            {
                Stamina -= staminaDrain * Upgrades.StaminaDrainFactor(StaminaLevel) * Time.deltaTime;
                _staminaRegenTimer = staminaRegenDelay;
                if (Stamina <= 0f)
                {
                    Stamina = 0f;
                    Exhausted = true;
                }
            }
            else
            {
                _staminaRegenTimer -= Time.deltaTime;
                if (_staminaRegenTimer <= 0f) Stamina = Mathf.Min(1f, Stamina + staminaRegen * Upgrades.StaminaRegenFactor(StaminaLevel) * Time.deltaTime);
            }
            if (Exhausted && Stamina >= staminaRecoverThreshold) Exhausted = false;
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
