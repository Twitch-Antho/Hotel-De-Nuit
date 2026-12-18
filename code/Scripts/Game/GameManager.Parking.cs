using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Level 6 : le parking souterrain (après la fin de la V1). Les voitures de 1957 (boîtes à gants, coffres
    /// fermés : clé au tableau du gardien, ou pied de biche acheté à la boutique), les zones de néons qui s'éteignent
    /// (disjoncteur général), les Passagers, le Gardien et l'Équipier.
    /// </summary>
    public partial class GameManager
    {
        public const int ParkingLevel = 6;
        /// <summary>Level 5 : le Jardin d'hiver (3 Graines de Lune, puis la fuite).</summary>
        public const int GardenLevel = 5;
        [Tooltip("Règles du Jardin d'hiver (Etage5Game), apparues au début du Level 5.")]
        public NetworkObject gardenRulesPrefab;

        [Header("Level 6 : le parking souterrain")]
        public NetworkObject passengerPrefab;
        public NetworkObject watchmanPrefab;
        public NetworkObject crewmatePrefab;
        [Tooltip("Première zone de néons qui tombe (s après le début).")]
        public Vector2 firstNeonCut = new(35f, 50f);
        [Tooltip("Temps entre deux zones qui tombent.")]
        public Vector2 neonCutInterval = new(70f, 110f);
        [Tooltip("Au plus ce nombre de zones éteintes en même temps.")]
        public int maxDarkZones = 3;

        /// <summary>Zones de néons éteintes (un bit par zone).</summary>
        public readonly NetworkVariable<int> DarkZones = new();
        /// <summary>Clés de voiture prises au tableau du gardien (un bit par voiture).</summary>
        public readonly NetworkVariable<ulong> CarKeysTaken = new();

        bool _cameFromGarden;
        float _neonTimer = -1f;

        /// <summary>La porte de sortie de la boutique descend au parking (fin de la V1 vue).</summary>
        bool GoesToParking()
        {
            if (!ServerRoomUnlocked.Value || !LevelLayout.Exists(ParkingLevel)) return false;
            // Au-delà du parking (Level 7 et plus), ou parking réussi avec un étage suivant : ascenseur normal.
            if (Level.Value > ParkingLevel) return false;
            if (Level.Value == ParkingLevel && MapComplete && LevelLayout.Exists(ParkingLevel + 1)) return false;
            if (Level.Value >= 5) return true;
            return Level.Value == 4 && (MapComplete || _cameFromGarden);
        }

        void ResetParking(LevelLayout layout)
        {
            DarkZones.Value = 0;
            CarKeysTaken.Value = 0;
            bool neons = layout.neonZones != null && layout.neonZones.Length > 0;
            _neonTimer = neons ? Random.Range(firstNeonCut.x, firstNeonCut.y) : -1f;
        }

        /// <summary>De temps en temps, une zone de néons tombe (jamais plus de « maxDarkZones » à la fois).</summary>
        void UpdateParking(LevelLayout layout)
        {
            if (_neonTimer < 0f || layout.neonZones == null || layout.neonZones.Length == 0) return;
            _neonTimer -= Time.deltaTime;
            if (_neonTimer > 0f) return;
            _neonTimer = Random.Range(neonCutInterval.x, neonCutInterval.y);
            int dark = DarkZones.Value;
            int count = 0;
            for (int i = 0; i < 31; i++) if ((dark & (1 << i)) != 0) count++;
            if (count >= maxDarkZones) return;
            // On préfère éteindre une zone où se trouve un joueur : c'est là que ça fait peur.
            var lit = layout.neonZones.Where(z => z != null && (dark & (1 << z.index)) == 0).ToList();
            if (lit.Count == 0) return;
            var occupied = lit.Where(z => PlayerNetwork.All.Values.Any(p => !p.IsDead && z.bounds.Contains(p.transform.position))).ToList();
            var pick = occupied.Count > 0 && Random.value < 0.6f ? occupied[Random.Range(0, occupied.Count)] : lit[Random.Range(0, lit.Count)];
            DarkZones.Value = dark | (1 << pick.index);
        }

        /// <summary>Le disjoncteur général (local technique, niveau -2) rallume toutes les zones.</summary>
        void RelightNeons(PlayerNetwork player)
        {
            DarkZones.Value = 0;
            _neonTimer = Random.Range(neonCutInterval.x, neonCutInterval.y);
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.6f, player.OwnerClientId, NoiseKind.Chute));
            Announce($"{player.DisplayName} a relevé le disjoncteur général : les néons se rallument.");
        }

        [Rpc(SendTo.Server)]
        public void TakeCarKeyRpc(int carIndex, RpcParams rpcParams = default)
        {
            var layout = LevelLayout.Instance;
            if (Phase.Value != GamePhase.Exploration || layout.cars == null || carIndex < 0 || carIndex >= layout.cars.Length || carIndex > 63) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            var car = layout.cars[carIndex];
            if (car == null || !car.keyOnBoard || (CarKeysTaken.Value & (1UL << carIndex)) != 0) return;
            CarKeysTaken.Value |= 1UL << carIndex;
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.12f, player.OwnerClientId, NoiseKind.Chute));
            player.NotifyRpc($"Clé de la {car.plate} : son coffre peut être ouvert.");
        }

        /// <summary>
        /// Un rangement de voiture vient d'être ouvert (serveur) : le Passager assis dedans se réveille.
        /// Coffre forcé au pied de biche : en silence (le bruit normal d'ouverture seulement).
        /// </summary>
        void OnCarOpened(LootContainer container, PlayerNetwork player)
        {
            Monsters.PassengerMonster.WakeInCar(container.car.index);
        }

        /// <summary>La portière conducteur s'ouvre (un Passager sort ou rentre), chez tout le monde.</summary>
        [Rpc(SendTo.Everyone)]
        public void CarDoorRpc(int carIndex, float seconds) => ParkedCar.Get(carIndex)?.OpenDoorFor(seconds);

        void SpawnParkingMonsters(LevelLayout layout)
        {
            if (layout.cars != null && passengerPrefab != null && layout.passengerCount > 0)
            {
                var seats = layout.cars.Where(c => c != null && c.seat != null).OrderBy(_ => Random.value).Take(layout.passengerCount);
                foreach (var car in seats)
                {
                    // Assis dans la voiture : pas de NavMesh ici, il n'en a besoin qu'une fois sorti.
                    var obj = Instantiate(passengerPrefab, car.seat.position, car.seat.rotation);
                    obj.GetComponent<Monsters.PassengerMonster>().CarIndex.Value = car.index;
                    obj.Spawn(true);
                    _floorObjects.Add(obj);
                }
            }
            if (layout.watchmanSpawn != null && watchmanPrefab != null)
                SpawnMonster(watchmanPrefab, layout.watchmanSpawn.position, layout.watchmanSpawn.rotation);
            if (layout.crewmateSpawn != null && crewmatePrefab != null)
                SpawnMonster(crewmatePrefab, layout.crewmateSpawn.position, layout.crewmateSpawn.rotation);
        }

        /// <summary>Un Passager est-il assis dans cette voiture (pour l'éditeur et les tests) ?</summary>
        public static IEnumerable<int> OccupiedCars() =>
            Monsters.PassengerMonster.All.Where(p => p != null).Select(p => p.CarIndex.Value);
    }
}
