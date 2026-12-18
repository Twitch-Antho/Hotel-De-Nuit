using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le chariot de l'équipe : un seul joueur le pousse à la fois.
    /// Plus il est chargé, plus il est lent et grince fort (le bruit attire les monstres).
    /// S'il n'est pas ramené au spawn, son contenu est perdu.
    /// </summary>
    public class Cart : NetworkBehaviour, IInteractable
    {
        public static Cart Instance { get; private set; }
        public const ulong NoPusher = ulong.MaxValue;

        [Header("Chargement")]
        public float maxWeight = 60f;
        [Tooltip("Ralentissement du joueur quand le chariot est plein (0.5 = moitié moins vite).")]
        [Range(0f, 1f)] public float maxSlowdown = 0.5f;

        [Header("Pousser")]
        public float holdDistance = 1.35f;
        [Tooltip("Le chariot est lâché si le joueur s'en éloigne trop (coincé contre un mur).")]
        public float maxLeash = 3f;

        [Header("Bruit (grincement)")]
        public float squeakInterval = 0.5f;
        public float baseSqueakNoise = 0.2f;
        public float loadSqueakNoise = 0.5f;

        [Header("Références")]
        public Transform contentsRoot;
        public Material contentsMaterial;
        public Material glowMaterial;
        public AudioSource squeakSource;
        public Vector3 bodyHalfExtents = new(0.4f, 0.35f, 0.6f);

        public readonly NetworkList<int> Contents = new();
        /// <summary>Valeur de chaque objet du chariot (même ordre que Contents, abîmés compris).</summary>
        public readonly NetworkList<int> Values = new();
        public readonly NetworkVariable<ulong> PusherId = new(NoPusher);

        public bool IsPushed => PusherId.Value != NoPusher;

        public int TotalValue
        {
            get
            {
                int total = 0;
                foreach (var v in Values) total += v;
                return total;
            }
        }

        public int CountCategory(LootCategory category)
        {
            int n = 0;
            foreach (var id in Contents) if (LootCatalog.Get(id).category == category) n++;
            return n;
        }

        public float TotalWeight
        {
            get
            {
                float total = 0f;
                foreach (var id in Contents) total += LootCatalog.Get(id).weight;
                return total;
            }
        }

        public float LoadRatio => Mathf.Clamp01(TotalWeight / maxWeight);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        bool _pushingLocally;
        bool _releaseRequested;
        float _squeakTimer;
        Vector3 _lastPosition;
        readonly Collider[] _overlaps = new Collider[8];

        public override void OnNetworkSpawn()
        {
            Instance = this;
            Contents.OnListChanged += OnContentsChanged;
            RefreshContents();
            _lastPosition = transform.position;

            squeakSource.clip = ProceduralAudio.Squeak();
            squeakSource.loop = true;
            squeakSource.volume = 0f;
            squeakSource.Play();
        }

        public override void OnNetworkDespawn()
        {
            Contents.OnListChanged -= OnContentsChanged;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------
        // Interaction
        // ------------------------------------------------------------------

        public string GetPrompt(PlayerNetwork player)
        {
            if (player.Inventory.IsCarrying)
                return $"Déposer « {LootCatalog.Get(player.Inventory.CarriedLoot.Value).name} » dans le chariot";
            if (PusherId.Value == player.OwnerClientId) return "Lâcher le chariot";
            if (IsPushed) return null;
            if (player.Inventory.SelectedItem == ItemType.Epee) return "Range l'épée pour pousser le chariot";
            return $"Pousser le chariot ({TotalValue} $ · {TotalWeight:0}/{maxWeight:0} kg)";
        }

        public void Interact(PlayerNetwork player)
        {
            if (player.Inventory.IsCarrying) player.Inventory.DepositToCartRpc();
            else if (PusherId.Value == player.OwnerClientId) ReleaseRpc();
            else if (!IsPushed && player.Inventory.SelectedItem != ItemType.Epee) GrabRpc();
        }

        [Rpc(SendTo.Server)]
        void GrabRpc(RpcParams rpcParams = default)
        {
            ulong id = rpcParams.Receive.SenderClientId;
            if (IsPushed || !PlayerNetwork.All.TryGetValue(id, out var player) || player.IsDead) return;
            if (Vector3.Distance(player.transform.position, transform.position) > 3.5f) return;
            PusherId.Value = id;
            // Celui qui pousse devient propriétaire : il déplace le chariot sans latence.
            if (OwnerClientId != id) NetworkObject.ChangeOwnership(id);
        }

        [Rpc(SendTo.Server)]
        void ReleaseRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId == PusherId.Value) ForceRelease();
        }

        // ------------------------------------------------------------------
        // Serveur
        // ------------------------------------------------------------------

        public void ForceRelease()
        {
            if (!IsServer) return;
            PusherId.Value = NoPusher;
            if (OwnerClientId != NetworkManager.ServerClientId) NetworkObject.RemoveOwnership();
        }

        public bool TryAdd(int lootId, int value)
        {
            if (TotalWeight + LootCatalog.Get(lootId).weight > maxWeight) return false;
            Values.Add(value);
            Contents.Add(lootId);
            return true;
        }

        public void Clear()
        {
            if (!IsServer) return;
            Values.Clear();
            Contents.Clear();
        }

        public void ResetTo(Vector3 position, Quaternion rotation)
        {
            ForceRelease();
            GetComponent<NetworkTransform>().Teleport(position, rotation, transform.localScale);
        }

        // ------------------------------------------------------------------
        // Déplacement (chez celui qui pousse) et grincement (tout le monde)
        // ------------------------------------------------------------------

        void Update()
        {
            if (!IsSpawned) return;

            var local = PlayerNetwork.Local;
            bool pushing = local != null && IsOwner && PusherId.Value == local.OwnerClientId;
            if (!pushing) _releaseRequested = false;

            if (pushing && !_releaseRequested)
            {
                bool tooFar = Vector3.Distance(local.transform.position, transform.position) > maxLeash;
                if (local.IsDead || local.IsHidden || tooFar || local.Inventory.SelectedItem == ItemType.Epee)
                {
                    _releaseRequested = true;
                    ReleaseRpc();
                }
                else Follow(local);
            }

            if (_pushingLocally && !pushing && local != null) local.Controller.speedMultiplier = 1f;
            _pushingLocally = pushing;

            float speed = (transform.position - _lastPosition).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            _lastPosition = transform.position;
            // Plus vite = plus fort et plus aigu ; chargé = plus fort et plus grave (lourd).
            float targetVolume = Mathf.Clamp01(speed / 3f) * (0.45f + 0.55f * LoadRatio);
            squeakSource.volume = Mathf.MoveTowards(squeakSource.volume, targetVolume, Time.deltaTime * 4f);
            squeakSource.pitch = Mathf.Lerp(squeakSource.pitch, 0.85f + Mathf.Clamp01(speed / 4f) * 0.35f - LoadRatio * 0.15f, Time.deltaTime * 5f);
        }

        void Follow(PlayerNetwork player)
        {
            player.Controller.speedMultiplier = 1f - maxSlowdown * LoadRatio;

            var target = player.transform.position + player.transform.forward * holdDistance;
            var rotation = player.transform.rotation;
            if (IsBlocked(target, rotation)) return; // contre un mur : le chariot reste sur place

            float moved = Vector3.Distance(target, transform.position);
            transform.SetPositionAndRotation(target, rotation);

            if (moved > 0.005f)
            {
                _squeakTimer -= Time.deltaTime;
                if (_squeakTimer <= 0f)
                {
                    _squeakTimer = squeakInterval;
                    player.EmitNoise(baseSqueakNoise + loadSqueakNoise * LoadRatio, NoiseKind.Chariot);
                }
            }
        }

        bool IsBlocked(Vector3 position, Quaternion rotation)
        {
            var center = position + Vector3.up * (bodyHalfExtents.y + 0.15f);
            int count = Physics.OverlapBoxNonAlloc(center, bodyHalfExtents, _overlaps, rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = _overlaps[i];
                if (c.transform.IsChildOf(transform) || c is CharacterController || c.GetComponentInParent<LootItem>() != null) continue;
                return true;
            }
            return false;
        }

        void OnContentsChanged(NetworkListEvent<int> change) => RefreshContents();

        /// <summary>Les objets du chariot, en miniature, pour voir ce qu'il contient.</summary>
        void RefreshContents()
        {
            for (int i = contentsRoot.childCount - 1; i >= 0; i--)
                Destroy(contentsRoot.GetChild(i).gameObject);

            for (int i = 0; i < Contents.Count; i++)
            {
                var def = LootCatalog.Get(Contents[i]);
                var model = new GameObject(def.name).transform;
                model.SetParent(contentsRoot, false);
                int col = i % 3, row = (i / 3) % 4, layer = i / 12;
                model.localPosition = new Vector3((col - 1) * 0.22f, layer * 0.18f, (row - 1.5f) * 0.25f);
                model.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
                model.localScale = Vector3.one * Mathf.Min(1f, 0.22f / Mathf.Max(def.size.x, Mathf.Max(def.size.y, def.size.z)));
                LootModels.Build(Contents[i], model, contentsMaterial, glowMaterial);
            }
        }
    }
}
