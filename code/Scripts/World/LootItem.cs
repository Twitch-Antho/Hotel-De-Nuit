using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Un objet, un matériau, un objet maudit ou un bout de carte posé dans l'hôtel.
    /// Sa forme vient de LootModels, sa valeur actuelle peut baisser s'il est fragile et qu'il tombe.
    /// </summary>
    public class LootItem : NetworkBehaviour, IInteractable
    {
        [Tooltip("Parent du modèle 3D construit au spawn.")]
        public Transform modelRoot;
        public BoxCollider box;
        public Material baseMaterial;
        public Material glowMaterial;
        [Tooltip("Petite lueur pour repérer les bouts de carte et les objets maudits.")]
        public Light glow;

        public readonly NetworkVariable<int> LootId = new();
        /// <summary>Valeur actuelle en $ (baisse si l'objet fragile s'abîme).</summary>
        public readonly NetworkVariable<int> Value = new();

        int _initialId = -1, _initialValue;

        /// <summary>
        /// Contenu choisi avant le spawn (serveur) : appliqué dans OnNetworkSpawn, une fois la NetworkVariable
        /// prête (l'écrire avant le spawn fait un avertissement Netcode). Les clients reçoivent ces valeurs dès l'apparition.
        /// </summary>
        public void Init(int lootId, int value)
        {
            _initialId = lootId;
            _initialValue = value;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer && _initialId >= 0)
            {
                LootId.Value = _initialId;
                Value.Value = _initialValue;
            }
            LootId.OnValueChanged += OnLootChanged;
            Apply();
        }

        public override void OnNetworkDespawn() => LootId.OnValueChanged -= OnLootChanged;

        void OnLootChanged(int previous, int current) => Apply();

        void Apply()
        {
            var def = LootCatalog.Get(LootId.Value);
            LootModels.Build(LootId.Value, modelRoot, baseMaterial, glowMaterial);

            // Collider un peu plus gros que l'objet : plus facile à viser.
            box.size = Vector3.Max(def.size + Vector3.one * 0.25f, Vector3.one * 0.4f);
            box.center = Vector3.up * def.size.y / 2f;

            if (glow == null) return;
            // Bouts de carte, objets maudits, clés et fusibles brillent pour qu'on les repère dans le noir.
            bool special = def.category is LootCategory.BoutDeCarte or LootCategory.Maudit or LootCategory.Cle or LootCategory.Fusible or LootCategory.CleLingerie;
            glow.enabled = special;
            glow.color = def.category == LootCategory.BoutDeCarte ? new Color(1f, 0.85f, 0.5f) : def.color;
            glow.intensity = def.category == LootCategory.Fusible ? 1.6f : 0.8f;
            glow.range = def.category == LootCategory.Fusible ? 3.5f : 2.5f;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var def = LootCatalog.Get(LootId.Value);
            if (def.category == LootCategory.BoutDeCarte) return "Ramasser le bout de carte";
            string damaged = Value.Value < def.value ? " (abîmé)" : "";
            string fragile = def.fragile ? ", fragile" : "";
            return $"Prendre : {def.name}{damaged} ({LootCatalog.CategoryName(def.category)}{fragile}, {Value.Value} $, {def.weight:0.#} kg)";
        }

        public void Interact(PlayerNetwork player) => player.Inventory.PickUpRpc(NetworkObject);
    }
}
