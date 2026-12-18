using System;
using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Network;
using HotelDeNuit.World;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Le joueur en réseau : caméra et contrôles seulement pour son propriétaire,
    /// vie et mort (mode spectateur), téléportations et bruit des pas.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerInventory))]
    public class PlayerNetwork : NetworkBehaviour
    {
        public static readonly Dictionary<ulong, PlayerNetwork> All = new();
        public static PlayerNetwork Local { get; private set; }

        /// <summary>Messages pour le joueur local seulement (HUD).</summary>
        public static event Action<string> Notified;

        [Header("Références")]
        public Transform cameraRoot;
        public Camera playerCamera;
        public AudioListener audioListener;
        public Flashlight flashlight;
        public PlayerHud hud;
        public Renderer[] bodyRenderers;
        [Tooltip("Parties du corps à la couleur du joueur (la combinaison). Vide : tout le corps.")]
        public Renderer[] tintedRenderers;
        [Tooltip("L'insigne de poitrine : le nom du joueur.")]
        public TextMesh badge;

        [Header("Vie")]
        public int maxHealth = 100;

        /// <summary>Vie max, avec les boissons fortifiantes de la boutique (+25 chacune).</summary>
        public int MaxHealth => maxHealth + (GameManager.Instance != null ? GameManager.Instance.HealthDrinks.Value * Upgrades.HealthPerDrink : 0);

        [Header("Bruit des pas (0 = silence, 1 = très fort)")]
        public float walkNoise = 0.25f;
        public float runNoise = 0.6f;
        public float landNoise = 0.5f;
        public float stepInterval = 0.5f;

        public readonly NetworkVariable<int> Health = new(100);
        public readonly NetworkVariable<bool> Dead = new();
        public readonly NetworkVariable<float> Pitch = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<bool> FlashlightOn = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Accroupi (Level 9 : les Spectateurs et le faisceau du projecteur ne voient que ceux qui sont debout).</summary>
        public readonly NetworkVariable<bool> Crouched = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<FixedString32Bytes> PlayerName = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Numéro de la cachette où est le joueur (-1 = pas caché).</summary>
        public readonly NetworkVariable<int> HidingSpotIndex = new(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Couleur de la combinaison de déménageur (0-4), choisie dans le lobby. Le serveur refuse une couleur déjà prise.</summary>
        public readonly NetworkVariable<byte> ColorIndex = new(0);
        /// <summary>Siège dans le camion (0-3), donné par le serveur à l'arrivée.</summary>
        public readonly NetworkVariable<byte> Seat = new(0);
        /// <summary>Prêt à partir (bouton PRÊT du lobby).</summary>
        public readonly NetworkVariable<bool> Ready = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Duel dans la Rotonde pendant l'attente (bouton « Duel » du camion) : debout, armé, hors de son siège.</summary>
        public readonly NetworkVariable<bool> InDuel = new(false);
        /// <summary>K.O. infligés en duel depuis l'arrivée dans le camion.</summary>
        public readonly NetworkVariable<byte> DuelWins = new(0);
        /// <summary>K.O. subis pendant ce duel.</summary>
        public readonly NetworkVariable<byte> DuelLosses = new(0);
        /// <summary>K.O. : assis par terre jusqu'à cette heure (serveur), puis retour sur un médaillon. 0 = debout.</summary>
        public readonly NetworkVariable<float> DuelKoUntil = new(0f);
        public bool DuelKo => InDuel.Value && DuelKoUntil.Value > 0f;

        /// <summary>Nouveau duel (serveur) : scores à zéro, debout, en pleine forme.</summary>
        public void ResetDuelScore()
        {
            DuelWins.Value = 0;
            DuelLosses.Value = 0;
            DuelKoUntil.Value = 0f;
            Health.Value = MaxHealth;
        }

        public bool IsDead => Dead.Value;
        public bool IsHidden => HidingSpotIndex.Value >= 0;
        public Color PlayerColor => SuitColors[ColorIndex.Value % SuitColors.Length];
        public string ColorName => SuitColorNames[ColorIndex.Value % SuitColors.Length];
        public string DisplayName => PlayerName.Value.IsEmpty ? "Joueur " + (OwnerClientId + 1) : PlayerName.Value.ToString();
        public FirstPersonController Controller { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public float LastNoiseTime { get; private set; } = -10f;
        public float LastNoiseLoudness { get; private set; }
        public float LastHurtTime { get; private set; } = -10f;
        public PlayerNetwork SpectateTarget { get; private set; }

        /// <summary>Les 5 couleurs de combinaison : rouge, bleu, vert, jaune, violet.</summary>
        public static readonly Color[] SuitColors =
        {
            new Color32(0xC8, 0x36, 0x3A, 255), new Color32(0x3A, 0x7B, 0xD5, 255), new Color32(0x3F, 0xA3, 0x4D, 255),
            new Color32(0xE3, 0xB2, 0x3C, 255), new Color32(0x8E, 0x5B, 0xD0, 255),
        };
        public static readonly string[] SuitColorNames = { "Rouge", "Bleu", "Vert", "Jaune", "Violet" };

        /// <summary>Le joueur qui porte cette couleur (null si elle est libre).</summary>
        public static PlayerNetwork ColorOwner(int index) => All.Values.FirstOrDefault(p => p.IsSpawned && p.ColorIndex.Value == index);

        /// <summary>Choix d'une couleur dans le lobby : refusé si un autre joueur la porte déjà.</summary>
        [Rpc(SendTo.Server)]
        public void RequestColorRpc(byte index)
        {
            if (index >= SuitColors.Length) return;
            var owner = ColorOwner(index);
            if (owner != null && owner != this) return;
            ColorIndex.Value = index;
        }

        /// <summary>Serveur : première couleur libre et premier siège libre pour un joueur qui arrive.</summary>
        void AssignColorAndSeat()
        {
            for (byte i = 0; i < SuitColors.Length; i++)
                if (All.Values.All(p => p == this || p.ColorIndex.Value != i)) { ColorIndex.Value = i; break; }
            for (byte s = 0; s < NetworkBootstrap.MaxPlayers; s++)
                if (All.Values.All(p => p == this || p.Seat.Value != s)) { Seat.Value = s; break; }
        }

        public void ApplySuitColor()
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", PlayerColor);
            foreach (var r in tintedRenderers != null && tintedRenderers.Length > 0 ? tintedRenderers : bodyRenderers)
                if (r != null) r.SetPropertyBlock(block);
        }

        void OnColorChanged(byte previous, byte current)
        {
            ApplySuitColor();
            // Le menu principal affiche le badge du joueur dans sa couleur, et on la redemande à la partie suivante.
            if (IsOwner) { PlayerPrefs.SetInt(PreferredColorKey, current); PlayerPrefs.Save(); }
        }

        public const string PreferredColorKey = "hdn_couleur";

        /// <summary>Couleur choisie la dernière fois (badge du menu principal).</summary>
        public static int PreferredColor => Mathf.Clamp(PlayerPrefs.GetInt(PreferredColorKey, 0), 0, SuitColors.Length - 1);

        CharacterController _characterController;
        Vector3 _cameraLocalPosition;
        float _stepTimer;
        float _airTime;
        bool _wasGrounded = true;

        // Le rechargement de domaine est désactivé dans ce projet : on vide les statiques à chaque Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
            Local = null;
            Notified = null;
        }

        public enum BodySound : byte { Pas, Saut, Reception }

        AudioSource _bodyAudio;

        void OnJumped() => BodySoundRpc(BodySound.Saut);

        /// <summary>Sons du corps (pas de course, saut, réception) entendus en 3D par tout le monde.</summary>
        [Rpc(SendTo.Everyone)]
        void BodySoundRpc(BodySound sound)
        {
            if (_bodyAudio == null)
            {
                _bodyAudio = gameObject.AddComponent<AudioSource>();
                _bodyAudio.playOnAwake = false;
                _bodyAudio.spatialBlend = 1f;
                _bodyAudio.rolloffMode = AudioRolloffMode.Linear;
                _bodyAudio.minDistance = 1.5f;
                _bodyAudio.maxDistance = 18f;
                _bodyAudio.dopplerLevel = 0f;
            }
            switch (sound)
            {
                case BodySound.Pas:
                    var steps = ProceduralAudio.RunSteps();
                    _bodyAudio.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
                    _bodyAudio.PlayOneShot(steps[UnityEngine.Random.Range(0, steps.Length)], IsOwner ? 0.12f : 0.25f);
                    break;
                case BodySound.Saut:
                    _bodyAudio.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                    _bodyAudio.PlayOneShot(ProceduralAudio.Jump(), 0.25f);
                    break;
                case BodySound.Reception:
                    _bodyAudio.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                    _bodyAudio.PlayOneShot(ProceduralAudio.Land(), 0.35f);
                    break;
            }
        }

        void Awake()
        {
            Controller = GetComponent<FirstPersonController>();
            Inventory = GetComponent<PlayerInventory>();
            _characterController = GetComponent<CharacterController>();
            _cameraLocalPosition = cameraRoot.localPosition;
        }

        public override void OnNetworkSpawn()
        {
            All[OwnerClientId] = this;
            if (GetComponent<World.RibbonBinding>() == null) gameObject.AddComponent<World.RibbonBinding>();
            Debug.Log($"[Hotel de Nuit] Joueur {OwnerClientId} apparu (local : {IsOwner})");

            Controller.enabled = IsOwner;
            playerCamera.enabled = IsOwner;
            audioListener.enabled = IsOwner;
            flashlight.isLocalPlayer = IsOwner;
            hud.enabled = IsOwner;

            if (IsServer) AssignColorAndSeat();
            ApplySuitColor();
            ColorIndex.OnValueChanged += OnColorChanged;
            // On ne voit pas son propre corps, ni son ombre : son bras tendu (qui tient la lampe) et son casque
            // sont devant la caméra, leur ombre bouchait tout le faisceau de la lampe torche.
            if (IsOwner)
                foreach (var r in bodyRenderers) r.forceRenderingOff = true;

            if (IsOwner)
            {
                Local = this;
                PlayerName.Value = new FixedString32Bytes(NetworkBootstrap.LocalPlayerName);
                // La couleur de la dernière partie (celle du badge du menu), si elle est libre.
                if (PlayerPrefs.HasKey(PreferredColorKey) && PreferredColor != ColorIndex.Value) RequestColorRpc((byte)PreferredColor);
                MenuCamera.SetActive(false);
            }

            // Un joueur qui arrive après nous : il apparaît sur son siège dans un halo doré.
            if (!IsOwner && Local != null && IsSeated && MovingTruck.Instance.TryGetSeat(Seat.Value, out var seatPos, out var seatRot))
                SeatArrival.Play(this, seatPos, seatRot);

            Dead.OnValueChanged += OnDeadChanged;
            if (IsOwner) Controller.Jumped += OnJumped;
            HidingSpotIndex.OnValueChanged += OnHidingChanged;
            ApplyState();
        }

        public override void OnNetworkDespawn()
        {
            Dead.OnValueChanged -= OnDeadChanged;
            ColorIndex.OnValueChanged -= OnColorChanged;
            Controller.Jumped -= OnJumped;
            HidingSpotIndex.OnValueChanged -= OnHidingChanged;
            if (All.TryGetValue(OwnerClientId, out var p) && p == this) All.Remove(OwnerClientId);
            if (Local == this)
            {
                Local = null;
                MenuCamera.SetActive(true);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) OwnerUpdate();
            else RemoteUpdate();
        }

        bool _arrived, _leftTruck;

        /// <summary>Salle d'attente dans le camion : chaque joueur reste assis sur son siège.</summary>
        public bool IsSeated => GameManager.Instance != null && GameManager.Instance.Phase.Value == GamePhase.Attente
                                && MovingTruck.Instance != null && !IsDead && !InDuel.Value;

        void UpdateSeat()
        {
            // Téléporté hors du camion (départ) : le message peut arriver avant le changement de phase, on ne se rassoit pas.
            if (!IsSeated) _leftTruck = false;
            if (IsSeated && !_leftTruck && MovingTruck.Instance.TryGetSeat(Seat.Value, out var pos, out var rot))
            {
                if (!Controller.seated)
                {
                    Controller.Teleport(pos, rot);
                    Controller.SetSeated(true);
                    _characterController.enabled = false;
                    if (!_arrived)
                    {
                        _arrived = true;
                        MovingTruck.Instance.BeginArrival();
                        SeatArrival.Play(this, pos, rot);
                    }
                }
                else transform.SetPositionAndRotation(pos, rot);
            }
            else if (Controller.seated)
            {
                // Il se lève : debout dans l'allée du camion (le corps assis est plus bas que le plancher).
                var up = transform.position + Vector3.up * MovingTruck.SeatDrop + transform.forward * 0.45f;
                Controller.SetSeated(false);
                LocalTeleport(up, transform.rotation);
                _characterController.enabled = !IsDead && !IsHidden;
            }
        }

        bool _duelStuck;

        void OwnerUpdate()
        {
            UpdateSeat();
            bool stuck = DuelKo || InDuel.Value && GameManager.Instance != null && GameManager.Instance.DuelPhase.Value == GameManager.DuelOver;
            if (stuck != _duelStuck) Controller.rooted = _duelStuck = stuck;
            if (Mathf.Abs(Pitch.Value - Controller.Pitch) > 0.5f) Pitch.Value = Controller.Pitch;
            if (Crouched.Value != Controller.IsCrouching) Crouched.Value = Controller.IsCrouching;

            flashlight.hasFlashlight = !IsDead && !IsHidden && Inventory.Has(ItemType.LampeTorche);
            if (FlashlightOn.Value != flashlight.IsLit) FlashlightOn.Value = flashlight.IsLit;

            if (IsDead)
            {
                SpectatorInput();
                return;
            }
            if (!IsHidden) Footsteps();
        }

        string _badgeName;

        /// <summary>Son nom sur l'insigne, rétréci s'il est long.</summary>
        void UpdateBadge()
        {
            string name = DisplayName;
            if (badge == null || name == _badgeName) return;
            _badgeName = name;
            badge.text = name.Length > 12 ? name.Substring(0, 12) : name;
            badge.characterSize = 0.015f / Mathf.Max(5, badge.text.Length);
        }

        void RemoteUpdate()
        {
            UpdateBadge();
            // Les autres joueurs : on applique l'inclinaison de leur tête et l'état de leur lampe.
            float t = 1f - Mathf.Exp(-15f * Time.deltaTime);
            cameraRoot.localRotation = Quaternion.Slerp(cameraRoot.localRotation, Quaternion.Euler(Pitch.Value, 0f, 0f), t);
            flashlight.hasFlashlight = FlashlightOn.Value;
            flashlight.isOn = FlashlightOn.Value;
        }

        void Footsteps()
        {
            bool grounded = Controller.IsGrounded;
            if (!grounded) _airTime += Time.deltaTime;
            else
            {
                if (!_wasGrounded && _airTime > 0.35f)
                {
                    EmitNoise(landNoise, NoiseKind.Saut);
                    BodySoundRpc(BodySound.Reception);
                }
                _airTime = 0f;
            }
            _wasGrounded = grounded;

            // Accroupi = silencieux.
            if (grounded && Controller.IsMoving && !Controller.IsCrouching)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f)
                {
                    bool running = Controller.IsRunning;
                    _stepTimer = running ? stepInterval * 0.65f : stepInterval;
                    EmitNoise(running ? runNoise : walkNoise, NoiseKind.Pas);
                    if (running) BodySoundRpc(BodySound.Pas);
                }
            }
            else _stepTimer = Mathf.Min(_stepTimer, 0.1f);
        }

        /// <summary>Le joueur local fait un bruit : envoyé au serveur, qui prévient les monstres.</summary>
        public void EmitNoise(float loudness, NoiseKind kind)
        {
            if (!IsOwner || IsDead) return;
            LastNoiseTime = Time.time;
            LastNoiseLoudness = loudness;
            NoiseRpc(transform.position, loudness, kind);
        }

        [Rpc(SendTo.Server)]
        void NoiseRpc(Vector3 position, float loudness, NoiseKind kind)
        {
            NoiseSystem.Emit(new NoiseEvent(position, Mathf.Clamp01(loudness), OwnerClientId, kind));
        }

        // ------------------------------------------------------------------
        // Vie et mort (serveur)
        // ------------------------------------------------------------------

        public void TakeDamage(int amount, string cause) => TakeDamage(amount, cause, transform.position + transform.forward);

        /// <summary>« from » = d'où vient le coup (pour la bande rouge du côté du choc).</summary>
        public void TakeDamage(int amount, string cause, Vector3 from)
        {
            if (!IsServer || IsDead) return;
            Health.Value = Mathf.Max(0, Health.Value - amount);
            Inventory.DamageCarried();
            HurtRpc(from);
            if (Health.Value == 0) Die(cause);
        }

        /// <summary>Invulnérabilité après un coup d'un autre joueur.</summary>
        public const float PlayerHitImmunity = 0.6f;
        float _lastPlayerHit = -10f;

        // ------------------------------------------------------------------
        // Duel dans la cour (salle d'attente)
        // ------------------------------------------------------------------

        /// <summary>Le joueur entre dans l'arène ou en sort (bouton du camion). Seulement pendant l'attente.</summary>
        [Rpc(SendTo.Server)]
        public void DuelRpc(bool join)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Attente || gm.TruckLeaving || IsDead || join == InDuel.Value) return;
            if (join)
            {
                InDuel.Value = true;
                ResetDuelScore();
                Inventory.GiveDuelWeapons();
                var spot = GameManager.DuelSpot(Seat.Value);
                TeleportRpc(spot.position, spot.rotation);
                gm.Announce($"{DisplayName} entre dans la Rotonde !");
            }
            else EndDuel();
        }

        /// <summary>Sortie de l'arène (serveur) : armes rendues, santé pleine ; le client se rassoit tout seul.</summary>
        public void EndDuel()
        {
            if (!IsServer || !InDuel.Value) return;
            InDuel.Value = false;
            DuelKoUntil.Value = 0f;
            Inventory.TakeDuelWeapons();
            Health.Value = MaxHealth;
        }

        /// <summary>
        /// Coup reçu en duel (serveur). Personne ne meurt : à zéro, le perdant est K.O.,
        /// et le gagnant marque un point.
        /// </summary>
        public bool TryTakeDuelHit(int amount, PlayerNetwork attacker, Vector3 from)
        {
            var gm = GameManager.Instance;
            if (!IsServer || !InDuel.Value || DuelKo || attacker.DuelKo || gm.DuelPhase.Value == GameManager.DuelOver || Time.time - _lastPlayerHit < PlayerHitImmunity) return false;
            _lastPlayerHit = Time.time;
            HurtRpc(from);
            if (Health.Value > amount)
            {
                Health.Value -= amount;
                return true;
            }
            // K.O. : assis 2 s sous la poursuite, puis GameManager.UpdateDuel le relève sur un médaillon.
            Health.Value = 0;
            DuelKoUntil.Value = gm.ServerNow + GameManager.DuelKoTime;
            if (DuelLosses.Value < 255) DuelLosses.Value++;
            if (attacker.DuelWins.Value < 255) attacker.DuelWins.Value++;
            gm.Announce($"{attacker.DisplayName} met {DisplayName} K.O. !");
            return true;
        }

        /// <summary>Coup d'un autre joueur (serveur) : refusé pendant 0,6 s après le précédent.</summary>
        public bool TryTakePlayerDamage(int amount, string attacker, Vector3 from)
        {
            if (!IsServer || IsDead || Time.time - _lastPlayerHit < PlayerHitImmunity) return false;
            _lastPlayerHit = Time.time;
            TakeDamage(amount, attacker, from);
            return true;
        }

        void Die(string cause)
        {
            Dead.Value = true;
            Inventory.DropEverythingOnDeath();
            var cart = Cart.Instance;
            if (cart != null && cart.PusherId.Value == OwnerClientId) cart.ForceRelease();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Announce($"{DisplayName} a été tué par {cause}.");
                GameManager.Instance.OnPlayerDied();
            }
        }

        public void Revive()
        {
            if (!IsServer) return;
            Health.Value = MaxHealth;
            Dead.Value = false;
        }

        /// <summary>D'où venait le dernier coup reçu (joueur local), pour la bande rouge sur le bord de l'écran.</summary>
        public Vector3 LastHurtFrom { get; private set; }

        [Rpc(SendTo.Owner)]
        void HurtRpc(Vector3 from)
        {
            LastHurtTime = Time.time;
            LastHurtFrom = from;
            CameraShake.Add(0.8f, 0.3f);
            var audio = GetComponent<AudioSource>();
            if (audio == null) audio = gameObject.AddComponent<AudioSource>();
            audio.spatialBlend = 0f;
            audio.PlayOneShot(HitSounds.Breath(), 0.8f);
        }

        /// <summary>Fin de l'écran « assommé » (joueur local) : il se réveille au spawn.</summary>
        public float KnockedOutUntil { get; private set; } = -10f;
        public const float KnockOutDuration = 4f;

        /// <summary>Assommé par un garde (Level 4) : le joueur tombe au noir, se réveille au spawn, les mains vides.</summary>
        public void KnockOut(Vector3 wakeUpPosition, Quaternion wakeUpRotation)
        {
            if (!IsServer || IsDead) return;
            Inventory.DropCarriedAndMapPieces();
            var cart = Cart.Instance;
            if (cart != null && cart.PusherId.Value == OwnerClientId) cart.ForceRelease();
            TeleportRpc(wakeUpPosition, wakeUpRotation);
            KnockedOutRpc();
        }

        [Rpc(SendTo.Owner)]
        void KnockedOutRpc()
        {
            KnockedOutUntil = Time.time + KnockOutDuration;
            LastHurtTime = Time.time;
            StartCoroutine(KnockOutLock());
        }

        System.Collections.IEnumerator KnockOutLock()
        {
            Controller.inputLocked = true;
            yield return new WaitForSeconds(KnockOutDuration);
            // Un menu a pu s'ouvrir entre-temps : le HUD reprend la main sur le blocage dans ce cas.
            if (hud == null || !hud.ShopOpen) Controller.inputLocked = false;
        }

        [Rpc(SendTo.Owner)]
        public void TeleportRpc(Vector3 position, Quaternion rotation)
        {
            if (IsHidden) HidingSpotIndex.Value = -1;
            if (Controller.seated)
            {
                _leftTruck = true;
                Controller.SetSeated(false);
                _characterController.enabled = !IsDead;
            }
            LocalTeleport(position, rotation);
        }

        void LocalTeleport(Vector3 position, Quaternion rotation)
        {
            Controller.Teleport(position, rotation);
            GetComponent<NetworkTransform>().Teleport(position, rotation, transform.localScale);
        }

        // ------------------------------------------------------------------
        // Cachettes (joueur local)
        // ------------------------------------------------------------------

        public void EnterHiding(HidingSpot spot)
        {
            if (!IsOwner || IsHidden || IsDead || spot == null) return;
            HidingSpotIndex.Value = spot.Index;
            LocalTeleport(spot.hidePoint.position, spot.hidePoint.rotation);
            ApplyState();
        }

        public void ExitHiding()
        {
            if (!IsOwner || !IsHidden) return;
            var spot = HidingSpot.Get(HidingSpotIndex.Value);
            HidingSpotIndex.Value = -1;
            ApplyState();
            if (spot != null) LocalTeleport(spot.exitPoint.position, spot.exitPoint.rotation);
        }

        void OnHidingChanged(int previous, int current) => ApplyState();

        [Rpc(SendTo.Owner)]
        public void NotifyRpc(string message) => Notified?.Invoke(message);

        /// <summary>Un objet fragile s'abîme : bandeau en haut de l'écran pour toute l'équipe (la valeur descend, la perte en rouge).</summary>
        [Rpc(SendTo.Everyone)]
        public void ValueLossRpc(int lootId, int before, int loss)
            => PlayerHud.ShowValueLoss(Game.LootCatalog.Get(lootId).name, DisplayName, before, loss);

        [Rpc(SendTo.Owner)]
        public void RechargeFlashlightRpc() => flashlight.Recharge(flashlight.maxBattery);

        void OnDeadChanged(bool previous, bool dead) => ApplyState();

        /// <summary>Mort ou caché : corps invisible, pas de collision, pas de contrôle.</summary>
        void ApplyState()
        {
            bool dead = IsDead;
            bool active = !dead && !IsHidden;
            foreach (var r in bodyRenderers) r.enabled = active;
            _characterController.enabled = active;
            if (!IsOwner) return;

            Controller.enabled = active;
            if (dead) SpectateTarget = NextAlive(SpectateTarget);
            else SpectateTarget = null;
            if (active)
            {
                cameraRoot.localPosition = _cameraLocalPosition;
                cameraRoot.localRotation = Quaternion.Euler(Controller.Pitch, 0f, 0f);
            }
        }

        // ------------------------------------------------------------------
        // Spectateur (joueur mort)
        // ------------------------------------------------------------------

        void SpectatorInput()
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) SpectateTarget = NextAlive(SpectateTarget);
            if (SpectateTarget == null || SpectateTarget.IsDead || !SpectateTarget.IsSpawned) SpectateTarget = NextAlive(null);
        }

        void LateUpdate()
        {
            if (!IsSpawned || !IsOwner) return;

            // Caché : la caméra regarde dehors à travers les fentes de la cachette.
            if (IsHidden && !IsDead)
            {
                var spot = HidingSpot.Get(HidingSpotIndex.Value);
                if (spot != null) cameraRoot.SetPositionAndRotation(spot.viewPoint.position, spot.viewPoint.rotation);
                return;
            }

            // Secousses de caméra (camion qui roule, freinage, pas lourds d'un monstre).
            if (!IsDead) cameraRoot.localRotation = Controller.LookRotation * CameraShake.Current();

            if (!IsDead || SpectateTarget == null) return;
            var view = SpectateTarget.cameraRoot;
            cameraRoot.SetPositionAndRotation(view.position + view.forward * 0.15f, view.rotation); // vue à la première personne du joueur choisi
        }

        static PlayerNetwork NextAlive(PlayerNetwork current)
        {
            var alive = All.Values.Where(p => p != Local && !p.IsDead).OrderBy(p => p.OwnerClientId).ToList();
            if (alive.Count == 0) return null;
            int index = current == null ? -1 : alive.IndexOf(current);
            return alive[(index + 1) % alive.Count];
        }
    }
}
