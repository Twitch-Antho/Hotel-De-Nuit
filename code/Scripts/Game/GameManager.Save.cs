using System;
using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Sauvegarde automatique (serveur) : à la boutique, dès que quelque chose change (arrivée, achat).
    /// Quitter pendant une fouille ramène donc à la dernière boutique. L'hôte reprend la partie depuis le camion.
    /// </summary>
    public partial class GameManager
    {
        /// <summary>La partie que l'hôte va reprendre (vide : nouvelle partie). Les autres joueurs la voient aussi.</summary>
        public readonly NetworkVariable<FixedString128Bytes> ResumeLabel = new();

        SaveGame.Data _resume;
        string _gameId;
        List<SaveGame.Member> _crew = new();
        readonly Dictionary<ulong, SaveGame.Member> _crewOf = new();
        float _nextSave;
        string _lastSaved;
        bool _saveAnnounced;

        public string ResumeId => _resume?.id;

        /// <summary>Salle d'attente, hôte : choisit la partie à reprendre (null : nouvelle partie).</summary>
        public void SelectSave(SaveGame.Data save)
        {
            if (!IsServer || Phase.Value != GamePhase.Attente || _truckLeaving) return;
            _resume = save;
            ResumeLabel.Value = save != null ? save.Label : "";
            if (save != null) StartLevel.Value = (byte)Mathf.Clamp(save.level, 1, LastLevel);
#pragma warning disable CS0162 // inutile tant que LevelChoice est vrai
            else if (!LevelChoice) StartLevel.Value = 1;
#pragma warning restore CS0162
        }

        /// <summary>Au départ du camion : une nouvelle partie a son propre fichier.</summary>
        void BeginSave()
        {
            _gameId = _resume != null ? _resume.id : DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            _crew = _resume != null ? JsonUtility.FromJson<SaveGame.Data>(JsonUtility.ToJson(_resume)).crew : new List<SaveGame.Member>(); // une copie
            _crewOf.Clear();
            _lastSaved = null;
            FifthLevel = _resume != null && _resume.fifth >= 0 ? _resume.fifth : RollFifth();
        }

        /// <summary>Reprise : toute l'équipe arrive à la boutique où elle s'était arrêtée.</summary>
        void ResumeGame()
        {
            var save = _resume;
            _resume = null;
            ResumeLabel.Value = "";

            Level.Value = save.level;
            while (Level.Value > 1 && !LevelLayout.Exists(Level.Value)) Level.Value--;
            Money.Value = Mathf.Max(0, save.money);
            StaminaUpgrades.Value = Mathf.Clamp(save.stamina, 0, Upgrades.MaxLevel(UpgradeType.Endurance));
            HealthDrinks.Value = Mathf.Clamp(save.health, 0, Upgrades.MaxLevel(UpgradeType.Vie));
            ExtraRooms.Value = save.extraRooms;
            MapPieces.Value = Mathf.Clamp(save.mapPieces, 0, MapPiecesRequired);
            EndingReachedThisRun = ServerRoomUnlocked.Value = save.serverRoom;
            SequelDiskUnlocked.Value = save.sequelDisk;
            MineDiskUnlocked.Value = save.mineDisk;
            _cameFromGarden = save.fromGarden;

            var layout = LevelLayout.Instance;
            if (Cart.Instance != null) Cart.Instance.ResetTo(layout.cartSpawn.position, layout.cartSpawn.rotation);
            UpdateCrew();
            foreach (var p in PlayerNetwork.All.Values)
            {
                p.Revive();
                p.Inventory.ResetForNewFloor();
            }
            Phase.Value = GamePhase.Boutique;
            TeleportAll(layout.shopSpawnPoints);
            Announce($"Partie reprise à la boutique, après le Level {Level.Value}.");
            _saveAnnounced = true; // rien de nouveau à annoncer pour cette visite
        }

        /// <summary>Chaque joueur retrouve ses affaires par son pseudo, même s'il se reconnecte en cours de partie.</summary>
        void UpdateCrew()
        {
            foreach (var gone in _crewOf.Keys.Where(id => !PlayerNetwork.All.ContainsKey(id)).ToList()) _crewOf.Remove(gone);
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (_crewOf.ContainsKey(p.OwnerClientId) || !p.IsSpawned || p.Inventory.Slots.Count == 0) continue;
                string name = p.PlayerName.Value.ToString();
                if (string.IsNullOrEmpty(name)) continue; // son pseudo n'est pas encore arrivé
                var member = _crew.FirstOrDefault(m => m.name == name && !_crewOf.ContainsValue(m));
                if (member != null) p.Inventory.Restore(member.items, member.batHits);
                else _crew.Add(member = new SaveGame.Member { name = name });
                _crewOf[p.OwnerClientId] = member;
            }
        }

        void UpdateSave()
        {
            if (Phase.Value == GamePhase.Attente || Time.unscaledTime < _nextSave) return;
            _nextSave = Time.unscaledTime + 1f;
            if (_gameId == null) BeginSave();
            UpdateCrew();
            if (Phase.Value != GamePhase.Boutique)
            {
                _saveAnnounced = false;
                return;
            }

            foreach (var pair in _crewOf)
            {
                if (!PlayerNetwork.All.TryGetValue(pair.Key, out var p)) continue;
                pair.Value.items.Clear();
                foreach (var item in p.Inventory.Slots) pair.Value.items.Add(item);
                pair.Value.batHits = p.Inventory.BatHitsLeft.Value;
            }
            var data = new SaveGame.Data
            {
                id = _gameId,
                level = Level.Value, mapPieces = MapPieces.Value, money = Money.Value,
                stamina = StaminaUpgrades.Value, health = HealthDrinks.Value, extraRooms = ExtraRooms.Value,
                serverRoom = ServerRoomUnlocked.Value, sequelDisk = SequelDiskUnlocked.Value, mineDisk = MineDiskUnlocked.Value,
                fromGarden = _cameFromGarden,
                fifth = FifthLevel,
                crew = _crew,
            };
            string state = JsonUtility.ToJson(data); // sans l'heure : on n'écrit que si la partie a changé
            if (state == _lastSaved) return;
            data.savedAt = DateTime.UtcNow.Ticks;
            if (!SaveGame.Write(data)) { _nextSave = Time.unscaledTime + 10f; return; }
            _lastSaved = state;
            if (!_saveAnnounced) Announce("Partie sauvegardée.");
            _saveAnnounced = true;
        }
    }
}
