using HotelDeNuit.Game;
using System.Linq;
using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Inventaire du joueur : 4 emplacements d'équipement (touches 1 à 4),
    /// un objet porté dans les mains (à déposer dans le chariot), les bouts de carte,
    /// et les attaques à l'épée ou au bâton (clic gauche).
    /// </summary>
    public class PlayerInventory : NetworkBehaviour
    {
        public const int SlotCount = 4;

        [Header("Départ")]
        [Tooltip("Chaque joueur commence avec une lampe torche (les suivantes s'achètent à la boutique).")]
        public bool startWithFlashlight = true;

        [Header("Combat")]
        public float swordCooldown = 1.1f;
        public float batCooldown = 0.55f;
        public float attackRange = 2.4f;
        public int batMaxHits = 5;

        [Header("Visuels")]
        public Transform weaponPivot;
        public GameObject swordVisual;
        public GameObject batVisual;
        [Tooltip("Parent du modèle de l'objet porté dans les mains.")]
        public Transform carriedRoot;
        public Material lootMaterial;
        public Material lootGlowMaterial;

        [Header("Objets fragiles")]
        [Tooltip("Part de la valeur perdue quand un objet fragile tombe.")]
        [Range(0f, 1f)] public float fragileDropLoss = 0.25f;

        public readonly NetworkList<int> Slots = new();
        public readonly NetworkVariable<int> Selected = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<int> CarriedLoot = new(-1);
        /// <summary>Valeur actuelle de l'objet porté (il a pu être abîmé).</summary>
        public readonly NetworkVariable<int> CarriedValue = new();
        public readonly NetworkVariable<int> MapPieces = new();
        /// <summary>Clés de service (ouvrent une porte verrouillée chacune).</summary>
        public readonly NetworkVariable<int> Keys = new();
        /// <summary>Fusibles (réarment le tableau électrique après une coupure).</summary>
        public readonly NetworkVariable<int> Fuses = new();
        /// <summary>Clé de la lingerie (Level 3) : libère un coéquipier enfermé par la Femme de Ménage.</summary>
        public readonly NetworkVariable<int> LaundryKeys = new();
        public readonly NetworkVariable<int> BatHitsLeft = new();

        public bool IsCarrying => CarriedLoot.Value >= 0;
        public ItemType SelectedItem => GetSlot(Selected.Value);

        PlayerNetwork _player;
        float _nextAttack;
        float _swingTime = -10f;
        int _builtCarried = -1;

        void Awake() => _player = GetComponent<PlayerNetwork>();

        public override void OnNetworkSpawn()
        {
            if (!IsServer || Slots.Count > 0) return;
            for (int i = 0; i < SlotCount; i++) Slots.Add((int)ItemType.Aucun);
            if (startWithFlashlight) Slots[0] = (int)ItemType.LampeTorche;
        }

        public ItemType GetSlot(int index) => index >= 0 && index < Slots.Count ? (ItemType)Slots[index] : ItemType.Aucun;

        public bool Has(ItemType item)
        {
            for (int i = 0; i < Slots.Count; i++)
                if (Slots[i] == (int)item) return true;
            return false;
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner && !_player.DuelKo && !_player.IsDead && !_player.IsHidden && !_player.Controller.inputLocked) OwnerInput();
            UpdateVisuals();
        }

        void OwnerInput()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            if (keyboard.digit1Key.wasPressedThisFrame) Selected.Value = 0;
            if (keyboard.digit2Key.wasPressedThisFrame) Selected.Value = 1;
            if (keyboard.digit3Key.wasPressedThisFrame) Selected.Value = 2;
            if (keyboard.digit4Key.wasPressedThisFrame) Selected.Value = 3;
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0.1f) Selected.Value = (Selected.Value + SlotCount - 1) % SlotCount;
            if (scroll < -0.1f) Selected.Value = (Selected.Value + 1) % SlotCount;

            if (KeyBindings.Pressed(GameAction.Lacher) && !_player.InDuel.Value) // en duel, les armes sont prêtées : on ne les pose pas
            {
                if (IsCarrying) DropCarriedRpc();
                else if (SelectedItem == ItemType.PiedDeBiche) DropCrowbarRpc();
            }
            if (KeyBindings.Pressed(GameAction.Lancer) && IsCarrying) ThrowRpc();
            if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked) TryAttack();
        }

        void TryAttack()
        {
            var weapon = SelectedItem;
            bool fist = weapon == ItemType.Aucun; // mains vides : coup de poing (seulement contre les joueurs)
            bool duelCrowbar = weapon == ItemType.PiedDeBiche && _player.InDuel.Value; // en duel, le pied de biche frappe aussi
            if ((!fist && !duelCrowbar && !ItemCatalog.IsWeapon(weapon)) || Time.time < _nextAttack || IsCarrying) return;
            _nextAttack = Time.time + (fist ? fistCooldown : weapon == ItemType.Epee ? swordCooldown : duelCrowbar ? crowbarCooldown : batCooldown);
            SwingRpc(weapon);

            var cam = _player.cameraRoot;
            float range = fist ? attackRange * 0.75f : attackRange;
            foreach (var hit in Physics.SphereCastAll(cam.position, 0.35f, cam.forward, range, ~0, QueryTriggerInteraction.Collide)
                         .OrderBy(h => h.distance))
            {
                var target = hit.collider.GetComponentInParent<NetworkObject>();
                if (target == null || target == NetworkObject) continue;
                if (target.TryGetComponent<PlayerNetwork>(out var other))
                {
                    if (!other.IsDead && !other.IsHidden) PlayerAttackRpc(target, weapon);
                    return;
                }
                if (!fist && target.GetComponent<IHittable>() != null)
                {
                    AttackRpc(target, weapon);
                    return;
                }
                if (!hit.collider.isTrigger) return; // un mur ou un meuble arrête le coup
            }
        }

        [Header("Dégâts entre joueurs (sur 100 PV)")]
        public int fistDamage = 5;
        public int batDamage = 10;
        public int swordDamage = 15;
        public float fistCooldown = 0.5f;
        [Tooltip("Duel du camion : coup de pied de biche, et multiplicateur des dégâts (les duels doivent être courts).")]
        public int crowbarDamage = 12;
        public float crowbarCooldown = 0.8f;
        public float duelDamageMultiplier = 2f;

        /// <summary>Coup sur un autre joueur : le serveur vérifie tout (option de la partie, distance, arme tenue).</summary>
        [Rpc(SendTo.Server)]
        void PlayerAttackRpc(NetworkObjectReference targetRef, ItemType weapon)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool duel = gm.Phase.Value == GamePhase.Attente;
            if (duel ? !_player.InDuel.Value : !gm.FriendlyFire.Value) return; // dans le camion : seulement entre duellistes
            if (_player.IsDead || !targetRef.TryGet(out var target) || !target.TryGetComponent<PlayerNetwork>(out var victim)) return;
            if (victim == _player || victim.IsDead || victim.IsHidden) return;
            if (weapon != ItemType.Aucun && !Has(weapon)) return;
            if (Vector3.Distance(target.transform.position, transform.position) > attackRange + 1.5f) return;
            int damage = weapon == ItemType.Epee ? swordDamage : weapon == ItemType.Baton ? batDamage : weapon == ItemType.PiedDeBiche ? crowbarDamage : fistDamage;
            if (duel)
            {
                if (!victim.TryTakeDuelHit(Mathf.RoundToInt(damage * duelDamageMultiplier), _player, transform.position)) return;
                gm.Hit(target, transform.position, weapon);
                return; // armes prêtées : pas d'usure
            }
            if (!victim.TryTakePlayerDamage(damage, _player.DisplayName, transform.position)) return; // encore invulnérable
            gm.Hit(target, transform.position, weapon);
            NoiseSystem.Emit(new NoiseEvent(transform.position, 0.6f, OwnerClientId, NoiseKind.Arme));
            WearBat(weapon);
        }

        [Rpc(SendTo.Everyone)]
        void SwingRpc(ItemType weapon)
        {
            _swingTime = Time.time;
            if (IsServer) NoiseSystem.Emit(new NoiseEvent(transform.position, 0.35f, OwnerClientId, NoiseKind.Arme));
        }

        [Rpc(SendTo.Server)]
        void AttackRpc(NetworkObjectReference targetRef, ItemType weapon)
        {
            if (_player.IsDead || !Has(weapon) || !targetRef.TryGet(out var target)) return;
            if (Vector3.Distance(target.transform.position, transform.position) > attackRange + 3.5f) return;

            var hittable = target.GetComponent<IHittable>();
            if (hittable == null) return;
            hittable.OnHit(weapon, OwnerClientId);
            if (GameManager.Instance != null) GameManager.Instance.Hit(target, transform.position, weapon);
            NoiseSystem.Emit(new NoiseEvent(transform.position, 0.8f, OwnerClientId, NoiseKind.Arme));
            WearBat(weapon);
        }

        void WearBat(ItemType weapon)
        {
            if (weapon == ItemType.Baton)
            {
                BatHitsLeft.Value -= 1;
                if (BatHitsLeft.Value <= 0)
                {
                    Remove(ItemType.Baton);
                    _player.NotifyRpc("Ton bâton s'est cassé !");
                }
            }
        }

        // ------------------------------------------------------------------
        // Butin (serveur)
        // ------------------------------------------------------------------

        [Rpc(SendTo.Server)]
        public void PickUpRpc(NetworkObjectReference lootRef)
        {
            if (_player.IsDead || !lootRef.TryGet(out var obj) || !obj.IsSpawned) return;
            var loot = obj.GetComponent<LootItem>();
            if (loot == null || Vector3.Distance(obj.transform.position, transform.position) > 3.5f) return;

            var def = LootCatalog.Get(loot.LootId.Value);
            if (def.category == LootCategory.BoutDeCarte)
            {
                MapPieces.Value++;
                _player.NotifyRpc("Bout de carte récupéré.");
            }
            else if (def.category == LootCategory.Cle)
            {
                Keys.Value++;
                _player.NotifyRpc("Clé récupérée.");
            }
            else if (def.category == LootCategory.CleLingerie)
            {
                LaundryKeys.Value++;
                _player.NotifyRpc("Clé récupérée.");
            }
            else if (def.category == LootCategory.Fusible)
            {
                Fuses.Value++;
                _player.NotifyRpc("Fusible récupéré.");
            }
            else if (def.shape == LootShape.PiedDeBiche)
            {
                // Pied de biche posé par quelqu'un : un seul par personne.
                if (Has(ItemType.PiedDeBiche))
                {
                    _player.NotifyRpc("Tu as déjà un pied de biche.");
                    return;
                }
                if (!TryAdd(ItemType.PiedDeBiche))
                {
                    _player.NotifyRpc("Inventaire plein.");
                    return;
                }
                _player.NotifyRpc("Pied de biche récupéré.");
            }
            else if (def.category == LootCategory.Equipement)
            {
                // Lampe torche trouvée : elle va dans un emplacement libre (sinon elle reste par terre).
                if (!TryAdd(ItemType.LampeTorche))
                {
                    _player.NotifyRpc("Inventaire plein.");
                    return;
                }
                _player.NotifyRpc("Lampe torche récupérée.");
            }
            else
            {
                if (IsCarrying)
                {
                    _player.NotifyRpc("Tes mains sont pleines.");
                    return;
                }
                CarriedLoot.Value = loot.LootId.Value;
                CarriedValue.Value = loot.Value.Value;
            }
            obj.Despawn(true);
        }

        /// <summary>
        /// Lancer l'objet porté devant soi (jusqu'à 8 m) : il fait du bruit là où il tombe.
        /// Parfait pour attirer le Chef ailleurs. Un objet fragile s'abîme.
        /// </summary>
        [Rpc(SendTo.Server)]
        void ThrowRpc()
        {
            if (!IsCarrying || GameManager.Instance == null || _player.IsDead) return;
            var def = LootCatalog.Get(CarriedLoot.Value);
            var cam = _player.cameraRoot;
            var dir = cam.forward;
            var target = cam.position + dir * 8f;
            if (Physics.Raycast(cam.position + dir * 0.5f, dir, out var hit, 7.5f, ~0, QueryTriggerInteraction.Ignore))
                target = hit.point - dir * 0.3f;
            var landing = GroundPoint(target);

            int value = CarriedValue.Value;
            if (def.fragile)
            {
                int loss = Mathf.CeilToInt(value * fragileDropLoss * 1.5f);
                value -= loss;
                _player.ValueLossRpc(CarriedLoot.Value, value + loss, loss);
            }
            GameManager.Instance.SpawnLootAt(landing, CarriedLoot.Value, value);
            CarriedLoot.Value = -1;
            NoiseSystem.Emit(new NoiseEvent(landing, 0.75f, OwnerClientId, NoiseKind.Chute));
        }

        [Rpc(SendTo.Server)]
        void DropCarriedRpc()
        {
            if (!IsCarrying || GameManager.Instance == null) return;
            var def = LootCatalog.Get(CarriedLoot.Value);
            var position = GroundPoint(transform.position + transform.forward * 0.8f);

            // Comme dans R.E.P.O. : un objet fragile qui tombe perd de la valeur.
            int value = CarriedValue.Value;
            if (def.fragile)
            {
                int loss = Mathf.CeilToInt(value * fragileDropLoss);
                value -= loss;
                _player.ValueLossRpc(CarriedLoot.Value, value + loss, loss);
            }
            GameManager.Instance.SpawnLootAt(position, CarriedLoot.Value, value);
            CarriedLoot.Value = -1;
            // Plus c'est lourd, plus ça fait de bruit en tombant.
            NoiseSystem.Emit(new NoiseEvent(position, Mathf.Clamp01(0.3f + def.weight * 0.07f), OwnerClientId, NoiseKind.Chute));
        }

        /// <summary>G avec le pied de biche en main : on le pose devant soi (un coéquipier peut le ramasser).</summary>
        [Rpc(SendTo.Server)]
        void DropCrowbarRpc()
        {
            var gm = GameManager.Instance;
            if (gm == null || _player.IsDead || !Has(ItemType.PiedDeBiche)) return;
            Remove(ItemType.PiedDeBiche);
            var forward = transform.forward;
            forward.y = 0f;
            gm.SpawnLootAt(GroundPoint(transform.position + forward.normalized * 0.7f), LootCatalog.CrowbarId);
            NoiseSystem.Emit(new NoiseEvent(transform.position, 0.15f, OwnerClientId, NoiseKind.Chute));
        }

        /// <summary>Le joueur prend un coup : l'objet fragile qu'il porte s'abîme (serveur).</summary>
        public void DamageCarried()
        {
            if (!IsServer || !IsCarrying || !LootCatalog.Get(CarriedLoot.Value).fragile) return;
            int before = CarriedValue.Value;
            CarriedValue.Value = Mathf.FloorToInt(before * (1f - fragileDropLoss));
            if (before > CarriedValue.Value) _player.ValueLossRpc(CarriedLoot.Value, before, before - CarriedValue.Value);
        }

        [Rpc(SendTo.Server)]
        public void DepositToCartRpc()
        {
            var cart = Cart.Instance;
            if (cart == null || !IsCarrying || _player.IsDead) return;
            if (Vector3.Distance(cart.transform.position, transform.position) > 3.5f) return;
            if (!cart.TryAdd(CarriedLoot.Value, CarriedValue.Value))
            {
                _player.NotifyRpc("Le chariot est trop lourd !");
                return;
            }
            CarriedLoot.Value = -1;
            NoiseSystem.Emit(new NoiseEvent(cart.transform.position, 0.2f, OwnerClientId, NoiseKind.Chariot));
        }

        public bool TryAdd(ItemType item)
        {
            for (int i = 0; i < Slots.Count; i++)
            {
                if (Slots[i] != (int)ItemType.Aucun) continue;
                Slots[i] = (int)item;
                if (item == ItemType.Baton) BatHitsLeft.Value = batMaxHits;
                return true;
            }
            return false;
        }

        /// <summary>Armes prêtées pour le duel du camion (serveur) : on retient lesquelles, pour les reprendre à la sortie.</summary>
        public void GiveDuelWeapons()
        {
            _duelLoan.Clear();
            foreach (var w in new[] { ItemType.Epee, ItemType.Baton, ItemType.PiedDeBiche })
                if (!Has(w) && TryAdd(w)) _duelLoan.Add(w);
            BatHitsLeft.Value = batMaxHits;
        }

        public void TakeDuelWeapons()
        {
            foreach (var w in _duelLoan) Remove(w);
            _duelLoan.Clear();
        }
        readonly System.Collections.Generic.List<ItemType> _duelLoan = new();

        void Remove(ItemType item)
        {
            for (int i = 0; i < Slots.Count; i++)
            {
                if (Slots[i] != (int)item) continue;
                Slots[i] = (int)ItemType.Aucun;
                return;
            }
        }

        /// <summary>À la mort : l'objet porté et les bouts de carte tombent au sol (les coéquipiers peuvent les récupérer).</summary>
        public void DropEverythingOnDeath()
        {
            var gm = GameManager.Instance;
            if (!IsServer || gm == null) return;
            if (IsCarrying)
            {
                gm.SpawnLootAt(GroundPoint(transform.position), CarriedLoot.Value, CarriedValue.Value);
                CarriedLoot.Value = -1;
            }
            for (int i = 0; i < MapPieces.Value; i++)
            {
                var offset = new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
                gm.SpawnLootAt(GroundPoint(transform.position + offset), LootCatalog.MapPieceId);
            }
            MapPieces.Value = 0;
            for (int i = 0; i < Keys.Value; i++) gm.SpawnLootAt(GroundPoint(transform.position + Vector3.right * 0.5f), LootCatalog.KeyId);
            for (int i = 0; i < Fuses.Value; i++) gm.SpawnLootAt(GroundPoint(transform.position + Vector3.left * 0.5f), LootCatalog.FuseId);
            for (int i = 0; i < LaundryKeys.Value; i++) gm.SpawnLootAt(GroundPoint(transform.position + Vector3.forward * 0.5f), LootCatalog.LaundryKeyId);
            Keys.Value = 0;
            Fuses.Value = 0;
            LaundryKeys.Value = 0;

            // Règle de mort : on perd tout son équipement (lampe, talkie, armes).
            for (int i = 0; i < Slots.Count; i++) Slots[i] = (int)ItemType.Aucun;
        }

        /// <summary>Assommé (Level 4) : seuls l'objet porté et les bouts de carte tombent ; l'équipement est gardé.</summary>
        public void DropCarriedAndMapPieces()
        {
            var gm = GameManager.Instance;
            if (!IsServer || gm == null) return;
            if (IsCarrying)
            {
                gm.SpawnLootAt(GroundPoint(transform.position), CarriedLoot.Value, CarriedValue.Value);
                CarriedLoot.Value = -1;
            }
            for (int i = 0; i < MapPieces.Value; i++)
            {
                var offset = new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
                gm.SpawnLootAt(GroundPoint(transform.position + offset), LootCatalog.MapPieceId);
            }
            MapPieces.Value = 0;
        }

        /// <summary>Partie reprise (serveur) : les objets achetés reviennent dans les mêmes emplacements.</summary>
        public void Restore(System.Collections.Generic.List<int> items, int batHits)
        {
            if (items == null || items.Count == 0) return;
            for (int i = 0; i < Slots.Count; i++)
                Slots[i] = i < items.Count && System.Enum.IsDefined(typeof(ItemType), (byte)items[i]) ? items[i] : (int)ItemType.Aucun;
            BatHitsLeft.Value = Has(ItemType.Baton) ? Mathf.Clamp(batHits, 1, batMaxHits) : 0;
        }

        public void ResetForNewFloor()
        {
            CarriedLoot.Value = -1;
            MapPieces.Value = 0;
            Keys.Value = 0;
            Fuses.Value = 0;
            LaundryKeys.Value = 0;
        }

        static Vector3 GroundPoint(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point;
            return position;
        }

        // ------------------------------------------------------------------
        // Visuels (tout le monde)
        // ------------------------------------------------------------------

        void UpdateVisuals()
        {
            bool alive = !_player.IsDead && !_player.IsHidden;
            var item = SelectedItem;
            swordVisual.SetActive(alive && item == ItemType.Epee);
            batVisual.SetActive(alive && item == ItemType.Baton);

            // Petit mouvement de frappe.
            float t = (Time.time - _swingTime) / 0.3f;
            float angle = t < 1f ? Mathf.Sin(t * Mathf.PI) * 75f : 0f;
            weaponPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);

            // L'objet porté : son vrai modèle, réduit, devant la caméra.
            int carried = alive && IsCarrying ? CarriedLoot.Value : -1;
            if (carried == _builtCarried) return;
            _builtCarried = carried;
            for (int i = carriedRoot.childCount - 1; i >= 0; i--) Destroy(carriedRoot.GetChild(i).gameObject);
            if (carried < 0) return;
            var model = new GameObject("Modèle").transform;
            model.SetParent(carriedRoot, false);
            var size = LootCatalog.Get(carried).size;
            model.localScale = Vector3.one * Mathf.Min(1f, 0.45f / Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
            LootModels.Build(carried, model, lootMaterial, lootGlowMaterial);
        }
    }
}
