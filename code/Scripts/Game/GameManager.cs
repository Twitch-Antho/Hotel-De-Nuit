using System;
using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace HotelDeNuit.Game
{
    public enum GamePhase : byte { Attente, Lobby, Exploration, Boutique }

    /// <summary>
    /// Boucle de jeu (côté serveur) :
    /// Attente (salle d'attente, l'hôte appuie sur Start) → Lobby (au spawn) → Exploration (fouille de l'hôtel) → retour au spawn → Boutique → Lobby...
    /// Gère l'argent commun, les bouts de carte (cachés dans des coffres, à ramener au spawn),
    /// les missions de l'étage, l'apparition du butin et des monstres.
    /// </summary>
    public partial class GameManager : NetworkBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>Messages affichés à tout le monde (HUD).</summary>
        public static event Action<string> MessageReceived;

        /// <summary>Le levier de départ vient d'être tiré (animation, son, fondu au noir chez tout le monde).</summary>
        public static event Action DepartureStarted;

        /// <summary>Durée de la séquence de départ avant l'arrivée à la boutique.</summary>
        public const float DepartureDuration = 2.4f;

        bool _departing;

        [Header("Prefabs réseau")]
        public NetworkObject lootPrefab;
        public NetworkObject cartPrefab;
        public NetworkObject spiderPrefab;
        [UnityEngine.Serialization.FormerlySerializedAs("pianoMonsterPrefab")]
        public NetworkObject pianistPrefab;
        public NetworkObject chefPrefab;
        public NetworkObject butlerPrefab;
        public NetworkObject knightPrefab;
        public NetworkObject maidPrefab;

        [Header("Règles (à équilibrer)")]
        [Tooltip("Bouts de carte par étage si le plan de l'étage n'en précise pas.")]
        public int mapPiecesPerLevel = 3;
        public int lootCount = 16;
        public int pianoRoomLootCount = 3;
        public int pianoRoomMinValue = 23;
        [Tooltip("Chance qu'un coffre sans bout de carte contienne du butin.")]
        [Range(0f, 1f)] public float containerLootChance = 0.6f;
        [Tooltip("Chance que ce butin soit un objet maudit.")]
        [Range(0f, 1f)] public float containerCursedChance = 0.2f;
        public int missionsPerFloor = 3;
        [Tooltip("Délai avant la fin de la partie quand toute l'équipe est morte.")]
        public float allDeadDelay = 4f;
        [Tooltip("L'araignée apparaît ce nombre de secondes après le début de la fouille.")]
        public float spiderDelay = 180f;
        [Tooltip("Après son tour de l'hôtel, l'araignée repart puis revient ce nombre de secondes plus tard (en boucle).")]
        public float spiderReturnDelay = 120f;

        [Header("Level 2 : courant et portes verrouillées")]
        [Tooltip("Temps (s) entre le début (ou le retour du courant) et la prochaine coupure.")]
        public Vector2 powerCutDelay = new(70f, 130f);
        public int fusesPerFloor = 5;

        public readonly NetworkVariable<GamePhase> Phase = new(GamePhase.Attente);
        public readonly NetworkVariable<int> Money = new();
        public readonly NetworkVariable<int> Level = new(1);
        /// <summary>Bouts de carte ramenés au spawn pour cet étage (affiché « 1/3 » dans le carré jaune).</summary>
        public readonly NetworkVariable<int> MapPieces = new();
        public readonly NetworkList<Mission> Missions = new();
        public readonly NetworkList<int> OpenedContainers = new();
        public readonly NetworkList<int> OpenDoors = new();
        /// <summary>Portes de chambre entrouvertes par un garde qui vérifie la chambre (Level 4).</summary>
        public readonly NetworkList<int> AjarDoors = new();

        /// <summary>Serveur : un garde entrouvre (ou referme) une porte pour éclairer le lit.</summary>
        public void SetDoorAjar(int index, bool ajar)
        {
            if (!IsServer) return;
            if (ajar && !AjarDoors.Contains(index)) AjarDoors.Add(index);
            else if (!ajar && AjarDoors.Contains(index)) AjarDoors.Remove(index);
        }
        /// <summary>Portes verrouillées déjà ouvertes avec une clé (cet étage).</summary>
        public readonly NetworkList<int> UnlockedDoors = new();
        /// <summary>Courant électrique (Level 2) : coupé = lumières éteintes, le Maître d'hôtel bouge.</summary>
        public readonly NetworkVariable<bool> PowerOn = new(true);
        /// <summary>La porte de sortie de l'étage (Level 2) est ouverte.</summary>
        public readonly NetworkVariable<bool> ExitDoorOpen = new();
        /// <summary>Level 3 : les statues de chevalier se sont réveillées.</summary>
        public readonly NetworkVariable<bool> KnightsAwake = new();
        /// <summary>Level 3 : la lingerie est fermée à clé (un joueur y est enfermé).</summary>
        public readonly NetworkVariable<bool> LaundryLocked = new();
        public readonly NetworkVariable<bool> LaundryDoorOpen = new();
        /// <summary>Boutique : porte du bureau des archives (le contrat de démolition, le carnet des monstres).</summary>
        public readonly NetworkVariable<bool> BackOfficeOpen = new();

        [Rpc(SendTo.Server)]
        public void ToggleBackOfficeRpc() => BackOfficeOpen.Value = !BackOfficeOpen.Value;

        // ------------------------------------------------------------------
        // Fin de la V1 : la salle serveur de la boutique (après une fuite réussie du Level 5)
        // ------------------------------------------------------------------

        /// <summary>Clé (PlayerPrefs de l'hôte) : l'équipe a fui le Jardin d'hiver au moins une fois.</summary>
        public const string EndingKey = "HDN_FinV1";
        /// <summary>Le tiroir (0 à 3) qui cache le disque.</summary>
        public const int DiskDrawer = 2;

        /// <summary>La porte blindée a remplacé la vieille porte de la réserve.</summary>
        public readonly NetworkVariable<bool> ServerRoomUnlocked = new();
        public readonly NetworkVariable<bool> ServerRoomDoorOpen = new();
        /// <summary>Tiroirs ouverts (un bit par tiroir).</summary>
        public readonly NetworkVariable<byte> ServerDrawersOpen = new();
        public readonly NetworkVariable<bool> DiskInserted = new();
        /// <summary>Fin du Level 10 : un deuxième disque est apparu dans le premier tiroir (disque n° 2).</summary>
        public readonly NetworkVariable<bool> SequelDiskUnlocked = new();
        public readonly NetworkVariable<bool> Disk2Inserted = new();
        /// <summary>Le disque de la lecture en cours (1 : CAM 03, 2 : le fourgon, 3 : la mine Sainte-Barbe).</summary>
        public readonly NetworkVariable<byte> FootageDisk = new(1);
        public const int Disk2Drawer = 0;
        /// <summary>Heure serveur du début de l'enregistrement (négatif : rien ne joue).</summary>
        public readonly NetworkVariable<float> FootageStart = new(-1f);

        /// <summary>Appelé par le Level 5 quand l'équipe a fui : la salle serveur s'ouvrira à la boutique.</summary>
        public static void MarkEndingReached()
        {
            EndingReachedThisRun = true;
            PlayerPrefs.SetInt(EndingKey, 1); // garde la trace (succès, statistiques) ; n'ouvre plus la salle à lui seul
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Le Level 5 a été fini PENDANT CETTE PARTIE : seule condition d'ouverture de la salle serveur.
        /// (Avant, la fin vue une seule fois ouvrait la salle pour toujours, même dans une nouvelle partie au Level 1.)
        /// Remis à faux au lancement de chaque partie depuis le camion.
        /// </summary>
        public static bool EndingReachedThisRun;

        public bool FootagePlaying => FootageStart.Value >= 0f && NetworkManager != null &&
                                      NetworkManager.ServerTime.TimeAsFloat - FootageStart.Value < World.SecurityFootage.DurationOf(FootageDisk.Value);

        [Rpc(SendTo.Server)]
        public void ToggleServerRoomDoorRpc()
        {
            if (ServerRoomUnlocked.Value) ServerRoomDoorOpen.Value = !ServerRoomDoorOpen.Value;
        }

        [Rpc(SendTo.Server)]
        public void OpenServerDrawerRpc(int index)
        {
            if (ServerRoomUnlocked.Value && index >= 0 && index < 8) ServerDrawersOpen.Value |= (byte)(1 << index);
        }

        [Rpc(SendTo.Server)]
        public void InsertDiskRpc(int disk = 1)
        {
            if (FootagePlaying) return;
            if (disk == 2)
            {
                if (!SequelDiskUnlocked.Value || (ServerDrawersOpen.Value & (1 << Disk2Drawer)) == 0) return;
                Disk2Inserted.Value = true;
                DiskInserted.Value = MineDiskInserted.Value = false; // un seul disque à la fois dans le lecteur
            }
            else if (disk == 3)
            {
                // Le disque de la mine, rapporté du Level 8 : posé sur le bureau, à côté du lecteur.
                if (!MineDiskUnlocked.Value) return;
                MineDiskInserted.Value = true;
                DiskInserted.Value = Disk2Inserted.Value = false;
            }
            else if ((ServerDrawersOpen.Value & (1 << DiskDrawer)) != 0)
            {
                DiskInserted.Value = true;
                Disk2Inserted.Value = MineDiskInserted.Value = false;
            }
        }

        [Rpc(SendTo.Server)]
        public void PlayFootageRpc()
        {
            if ((!DiskInserted.Value && !Disk2Inserted.Value && !MineDiskInserted.Value) || FootagePlaying) return;
            FootageDisk.Value = (byte)(MineDiskInserted.Value ? 3 : Disk2Inserted.Value ? 2 : 1);
            FootageStart.Value = NetworkManager.ServerTime.TimeAsFloat;
        }

        // ------------------------------------------------------------------
        // Améliorations de l'équipe (boutique, après l'étage 3)
        // ------------------------------------------------------------------

        public readonly NetworkVariable<int> StaminaUpgrades = new();
        public readonly NetworkVariable<int> HealthDrinks = new();
        /// <summary>« Plan agrandi » : les chambres condamnées s'ouvrent dans les étages.</summary>
        public readonly NetworkVariable<bool> ExtraRooms = new();

        /// <summary>Les améliorations se débloquent quand l'équipe a réussi l'étage 3 (carte complète).</summary>
        public bool UpgradesUnlocked => Level.Value > Upgrades.UnlockFloor || (Level.Value == Upgrades.UnlockFloor && MapComplete);

        public int UpgradeLevel(UpgradeType u) => u switch
        {
            UpgradeType.Endurance => StaminaUpgrades.Value,
            UpgradeType.Vie => HealthDrinks.Value,
            _ => ExtraRooms.Value ? 1 : 0,
        };

        [Rpc(SendTo.Server)]
        public void BuyUpgradeRpc(UpgradeType upgrade, RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Boutique || !UpgradesUnlocked) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player)) return;
            int level = UpgradeLevel(upgrade);
            if (level >= Upgrades.MaxLevel(upgrade)) return;
            int price = Upgrades.Price(upgrade, level);
            if (Money.Value < price)
            {
                player.NotifyRpc("Pas assez d'argent dans la caisse commune.");
                return;
            }
            Money.Value -= price;
            switch (upgrade)
            {
                case UpgradeType.Endurance:
                    StaminaUpgrades.Value++;
                    break;
                case UpgradeType.Vie:
                    HealthDrinks.Value++;
                    foreach (var p in PlayerNetwork.All.Values)
                        if (!p.IsDead) p.Health.Value = Mathf.Min(p.MaxHealth, p.Health.Value + Upgrades.HealthPerDrink);
                    break;
                case UpgradeType.Plan:
                    ExtraRooms.Value = true;
                    break;
            }
            Announce($"{player.DisplayName} a acheté : {Upgrades.Name(upgrade)} (-{price} $).");
        }

        // ------------------------------------------------------------------
        // Level 4 : étage habité (humains, gardes, caméras, générateur)
        // ------------------------------------------------------------------

        [Header("Level 4 : étage habité")]
        public NetworkObject humanPrefab;
        public NetworkObject guardPrefab;
        public NetworkObject waiterPrefab;
        [Tooltip("Durée maximale de l'alarme générale (sirène, gyrophares, bords rouges) : elle n'est pas prolongée.")]
        public float alarmDuration = 5f;

        /// <summary>Caméras du couloir en marche (le générateur les alimente).</summary>
        public readonly NetworkVariable<bool> CamerasOn = new(true);
        /// <summary>Alarme générale : un humain a vu un joueur, les gardes le cherchent partout.</summary>
        public readonly NetworkVariable<bool> Alarm = new();

        /// <summary>Joueur recherché pendant l'alarme (serveur).</summary>
        public PlayerNetwork AlarmTarget { get; private set; }
        float _alarmTimer;

        [Tooltip("Un joueur reste « suspect » ce nombre de secondes après être sorti d'une chambre de client.")]
        public float suspectDuration = 8f;
        readonly Dictionary<ulong, float> _lastInBedroom = new();

        /// <summary>
        /// Les gardes n'attaquent que les joueurs suspects : ceux qui sont dans une chambre de client
        /// ou qui en sont sortis depuis peu. Se promener dans le couloir ne suffit pas.
        /// </summary>
        public bool IsSuspect(PlayerNetwork player)
        {
            if (player == null || player.IsDead) return false;
            var layout = LevelLayout.Instance;
            // Le spawn est une zone sûre : jamais d'attaque là-bas.
            if (layout != null && layout.IsInSpawnZone(player.transform.position)) return false;
            return _lastInBedroom.TryGetValue(player.OwnerClientId, out var t) && Time.time - t < suspectDuration;
        }

        /// <summary>Le joueur est en ce moment dans une chambre de client (401 à 408) ; « room » = son numéro de pièce.</summary>
        public bool IsInBedroom(PlayerNetwork player, out int room)
        {
            room = -1;
            var layout = LevelLayout.Instance;
            if (player == null || layout == null || layout.rooms == null) return false;
            room = layout.RoomAt(player.transform.position);
            return room >= 0 && layout.rooms[room].name.Length == 3 && layout.rooms[room].name.StartsWith("4");
        }

        public void MarkSuspect(PlayerNetwork player)
        {
            if (IsServer && player != null) _lastInBedroom[player.OwnerClientId] = Time.time;
        }

        void UpdateSuspects(LevelLayout layout)
        {
            if (layout.humanBedsides == null || layout.rooms == null) return;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead) continue;
                int room = layout.RoomAt(p.transform.position);
                // Les chambres de clients s'appellent 401 à 408.
                if (room >= 0 && layout.rooms[room].name.Length == 3 && layout.rooms[room].name.StartsWith("4"))
                    _lastInBedroom[p.OwnerClientId] = Time.time;
            }
        }

        /// <summary>Un humain a vu un joueur : sirène, et les gardes le traquent où qu'il soit.</summary>
        public void RaiseAlarm(PlayerNetwork seen)
        {
            // Le générateur coupé, plus d'alarme du tout (la sirène et les caméras en dépendent).
            if (!IsServer || seen == null || seen.IsDead || !CamerasOn.Value) return;
            AlarmTarget = seen;
            // Une alarme déjà en cours n'est pas relancée : elle dure « alarmDuration » au plus.
            if (!Alarm.Value) _alarmTimer = alarmDuration;
            Alarm.Value = true;
        }

        /// <summary>
        /// Un garde voit encore le joueur recherché. L'alarme n'est plus prolongée (5 s au plus) :
        /// c'est le garde qui le poursuit tant qu'il le voit.
        /// </summary>
        public void RefreshAlarm(PlayerNetwork seen) { }

        void UpdateAlarm()
        {
            if (!Alarm.Value) return;
            _alarmTimer -= Time.deltaTime;
            if (_alarmTimer > 0f && AlarmTarget != null && !AlarmTarget.IsDead) return;
            Alarm.Value = false;
            AlarmTarget = null;
        }

        /// <summary>Une caméra a filmé un joueur : le garde le plus proche va voir sur place.</summary>
        public void ReportCameraSighting(PlayerNetwork seen)
        {
            // L'alarme ne sonne que si la caméra filme un joueur DANS une chambre (par la porte ouverte).
            if (!IsServer || !CamerasOn.Value || seen == null || !IsInBedroom(seen, out _)) return;
            MarkSuspect(seen);
            RaiseAlarm(seen);
        }

        /// <summary>
        /// Le client d'une chambre y a trouvé un intrus : il est allé prévenir la sécurité. Les gardes fouillent
        /// cette chambre-là, et seulement elle : le joueur peut filer ou se cacher dedans.
        /// </summary>
        public void ReportIntruderInRoom(Vector3 roomCenter)
        {
            if (!IsServer) return;
            Monsters.GuardMonster.SendAllToSearch(roomCenter);
        }

        [Rpc(SendTo.Server)]
        public void CutGeneratorRpc(RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Exploration || !CamerasOn.Value) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            CamerasOn.Value = false;
            // Un garde va le remettre en route (20 à 25 s une fois sur place).
            Monsters.GuardMonster.AssignRepair();
            // Plus de courant pour la sirène : l'alarme s'arrête.
            Alarm.Value = false;
            AlarmTarget = null;
            // Le générateur s'arrête dans un grand fracas : ça s'entend.
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.7f, player.OwnerClientId, NoiseKind.Chute));
        }

        /// <summary>Un garde a fini de remettre le générateur en route : les caméras se rallument.</summary>
        public void RestoreGenerator()
        {
            if (IsServer && Phase.Value == GamePhase.Exploration) CamerasOn.Value = true;
        }

        // Portes des chambres : les clients et les gardes les ouvrent en passant, puis les referment derrière eux.
        readonly HashSet<int> _npcOpenedDoors = new();
        readonly Dictionary<int, float> _npcDoorTimers = new();
        readonly List<Vector3> _npcPositions = new();

        void UpdateNpcDoors(LevelLayout layout)
        {
            if (layout.humanBedsides == null || layout.doors == null || layout.doors.Length == 0) return;
            _npcPositions.Clear();
            foreach (var h in Monsters.HumanNPC.All) if (h != null) _npcPositions.Add(h.transform.position);
            foreach (var g in Monsters.GuardMonster.All) if (g != null) _npcPositions.Add(g.transform.position);
            for (int i = 0; i < layout.doors.Length; i++)
            {
                var door = layout.doors[i];
                if (door == null) continue;
                bool npcNear = false;
                foreach (var pos in _npcPositions)
                {
                    var d = pos - door.Center;
                    d.y = 0f;
                    if (d.sqrMagnitude < 1.5f * 1.5f) { npcNear = true; break; }
                }
                if (npcNear)
                {
                    if (!OpenDoors.Contains(i))
                    {
                        OpenDoors.Add(i);
                        _npcOpenedDoors.Add(i);
                    }
                    if (_npcOpenedDoors.Contains(i)) _npcDoorTimers[i] = 2.5f;
                    continue;
                }
                // Une porte qu'un personnage a ouverte se referme quand il est passé (sauf si un joueur est dans le passage).
                if (!_npcOpenedDoors.Contains(i) || !OpenDoors.Contains(i)) { _npcOpenedDoors.Remove(i); continue; }
                _npcDoorTimers[i] = _npcDoorTimers.TryGetValue(i, out var timer) ? timer - Time.deltaTime : 0f;
                if (_npcDoorTimers[i] > 0f) continue;
                bool playerInWay = PlayerNetwork.All.Values.Any(p => !p.IsDead && (p.transform.position - door.Center).sqrMagnitude < 1.2f * 1.2f);
                if (playerInWay) continue;
                OpenDoors.Remove(i);
                _npcOpenedDoors.Remove(i);
            }
        }

        /// <summary>Un garde attrape un joueur : assommé, il se réveille au spawn, les mains vides.</summary>
        public void KnockOutPlayer(PlayerNetwork player)
        {
            if (!IsServer || player == null || player.IsDead) return;
            var layout = LevelLayout.Instance;
            var spawn = layout.playerSpawnPoints[Random.Range(0, layout.playerSpawnPoints.Length)];
            player.KnockOut(spawn.position, spawn.rotation);
            _lastInBedroom.Remove(player.OwnerClientId); // il n'est plus recherché
            if (AlarmTarget == player)
            {
                Alarm.Value = false;
                AlarmTarget = null;
            }
            Announce($"{player.DisplayName} a été assommé par la sécurité.");
        }

        /// <summary>Bouts de carte trouvés à cet étage : déjà rapportés + ceux que les joueurs vivants ont sur eux.</summary>
        public int MapPiecesFound => MapPieces.Value + PlayerNetwork.All.Values.Where(p => !p.IsDead).Sum(p => p.Inventory.MapPieces.Value);

        /// <summary>Zone où l'on termine l'étage : le spawn (levier) ou la porte de sortie (Level 2).</summary>
        static bool InFinishZone(LevelLayout layout, Vector3 position) =>
            layout.hasExitDoor ? layout.exitZone.Contains(position) : layout.IsInDepartureZone(position);

        readonly List<NetworkObject> _floorObjects = new();
        readonly Dictionary<int, int> _containerContents = new(); // coffre → objet caché
        float _allDeadTimer;
        float _spiderTimer = -1f;
        float _powerTimer = -1f;

        /// <summary>Bouts de carte à trouver à l'étage en cours (5 au Level 3).</summary>
        public int MapPiecesRequired
        {
            get
            {
                var layout = LevelLayout.Instance;
                return layout != null && layout.mapPiecesRequired > 0 ? layout.mapPiecesRequired : mapPiecesPerLevel;
            }
        }

        public bool MapComplete => MapPieces.Value >= MapPiecesRequired;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            MessageReceived = null;
            DepartureStarted = null;
            EndingReachedThisRun = false;
            TransitionStarted = null;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (!IsServer) return;
            ServerRoomUnlocked.Value = EndingReachedThisRun;

            var layout = LevelLayout.Instance;
            var cart = Instantiate(cartPrefab, layout.cartSpawn.position, layout.cartSpawn.rotation);
            cart.Spawn(true);
            Announce("Bienvenue à l'Hôtel de Nuit. En attente des joueurs : l'hôte lance la partie avec Start.");
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (IsServer && IsSpawned) UpdateSave();
            if (IsServer && IsSpawned && Phase.Value == GamePhase.Attente) UpdateDuel();
            if (!IsServer || Phase.Value != GamePhase.Exploration) return;

            if (_spiderTimer > 0f)
            {
                _spiderTimer -= Time.deltaTime;
                if (_spiderTimer <= 0f) SpawnSpider(LevelLayout.Instance);
            }

            DepositMapPiecesAtSpawn();
            UpdateAlarm();
            UpdateSuspects(LevelLayout.Instance);
            UpdateNpcDoors(LevelLayout.Instance);
            UpdateFifth(LevelLayout.Instance);

            // Level 3 : au 4e bout de carte trouvé, les statues de chevalier se réveillent.
            var current = LevelLayout.Instance;
            if (!KnightsAwake.Value && current.knightAwakenPieces > 0 && MapPiecesFound >= current.knightAwakenPieces)
            {
                KnightsAwake.Value = true;
                // La fin est proche : toutes les lumières se rallument pour de bon (plus de coupure, plus de grésillement).
                PowerOn.Value = true;
                _powerTimer = -1f;
            }

            // Levels 8 (HintSpecialPieces) et 9 : le dernier morceau n'est pas dans un coffre, rien ne le disait.
            if (!_lastPieceHint && MapPiecesFound == MapPiecesRequired - 1)
            {

                if (current.levelNumber == CinemaLevel && !VhsTaken.Value) { _lastPieceHint = true; Announce("Il manque un bout de carte. Il est dans la boîte de bobine n° 5, à la chambre forte."); }
            }

            HintSpecialPieces(current);

            UpdateParking(current);
            UpdateMineWing(current);
            UpdateDirection(current);
            UpdateCostumerie(current);
            UpdateCinema(current);
            UpdateTheatre(current);

            // Coupures de courant (plans qui en ont).
            if (_powerTimer > 0f && PowerOn.Value)
            {
                _powerTimer -= Time.deltaTime;
                if (_powerTimer <= 0f) PowerOn.Value = false;
            }

            // Toute l'équipe est morte : le chariot est perdu.
            bool anyAlive = PlayerNetwork.All.Values.Any(p => !p.IsDead);
            if (PlayerNetwork.All.Count > 0 && !anyAlive)
            {
                _allDeadTimer += Time.deltaTime;
                if (_allDeadTimer >= allDeadDelay)
                {
                    _allDeadTimer = 0f;
                    for (int i = 0; i < Missions.Count; i++)
                        if (Missions[i].status == MissionStatus.EnCours) SetMissionStatus(i, MissionStatus.Ratee);
                    EndFloor(0, "Toute l'équipe est morte... Le chariot et son contenu sont perdus.");
                }
            }
            else _allDeadTimer = 0f;
        }

        bool _lastPieceHint;

        /// <summary>Un joueur vivant qui revient au spawn avec des bouts de carte les ajoute à la carte de l'équipe.</summary>
        void DepositMapPiecesAtSpawn()
        {
            var layout = LevelLayout.Instance;
            foreach (var p in PlayerNetwork.All.Values)
            {
                int pieces = p.Inventory.MapPieces.Value;
                if (pieces <= 0 || p.IsDead || !(layout.IsInSpawnZone(p.transform.position) || (layout.hasExitDoor && layout.exitZone.Contains(p.transform.position)))) continue;
                p.Inventory.MapPieces.Value = 0;
                MapPieces.Value = Mathf.Min(MapPiecesRequired, MapPieces.Value + pieces);
                Announce(MapComplete
                    ? $"{p.DisplayName} a rapporté le dernier bout de carte : carte {MapPieces.Value}/{MapPiecesRequired} complète ! L'étage suivant sera débloqué."
                    : $"{p.DisplayName} a rapporté un bout de carte : {MapPieces.Value}/{MapPiecesRequired}");
            }
        }

        // ------------------------------------------------------------------
        // Demandes des joueurs
        // ------------------------------------------------------------------

        /// <summary>Bouton Start de la salle d'attente (hôte uniquement) : lance directement la fouille.</summary>
        [Rpc(SendTo.Server)]
        public void RequestStartGameRpc(RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Attente || rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId) return;
            if (!AllReady || _truckLeaving) return;
            foreach (var p in PlayerNetwork.All.Values) if (p.IsSpawned) p.EndDuel(); // fin des duels : tout le monde se rassoit avant le départ
            SetDuelPhase(DuelWaiting);
            int start = !LevelChoice ? 1 : StartLevel.Value >= ParkingLevel ? Mathf.Min(StartLevel.Value, LastLevel) : Mathf.Clamp(StartLevel.Value, 1, LevelLayout.Exists(GardenLevel) ? GardenLevel : 4);
            // Nouvelle partie : la salle serveur se referme. Départ direct au parking ou plus loin (test) : on fait comme si le Level 5 était fini.
            EndingReachedThisRun = start >= ParkingLevel;
            ServerRoomUnlocked.Value = EndingReachedThisRun;
            SequelDiskUnlocked.Value = false; // le disque n° 2 ne vient qu'après la capture du fantôme (Level 10)
            Disk2Inserted.Value = false;
            NewGameMineWing();
            BeginSave();
            StartCoroutine(TruckDeparture(start));
        }
        bool _truckLeaving;
        public bool TruckLeaving => _truckLeaving;

        /// <summary>
        /// Le camion freine, les portes arrière s'ouvrent, fondu au noir, puis tout le monde se retrouve
        /// devant l'hôtel (ou à l'étage choisi).
        /// </summary>
        System.Collections.IEnumerator TruckDeparture(int start)
        {
            _truckLeaving = true;
            if (World.MovingTruck.Instance != null)
            {
                // Entière la première fois, courte ensuite ; on s'arrête avant la fin si tout le monde (ou l'hôte) la passe.
                bool brief = _truckSeen;
                _truckSeen = true;
                _truckSkips.Clear();
                TruckDepartureRpc(brief);
                for (float left = World.MovingTruck.DurationFor(brief); left > 0f && !TruckSkipped(); left -= Time.deltaTime) yield return null;
            }
            _truckLeaving = false;
            if (Phase.Value != GamePhase.Attente) yield break;
            if (_resume != null)
            {
                ResumeGame();
                yield break;
            }
            if (start > 1)
            {
                DebugGoToLevelRpc(start);
                yield break;
            }
            StartFloor();
            TeleportAll(LevelLayout.Instance.playerSpawnPoints);
        }

        [Rpc(SendTo.Everyone)]
        void TruckDepartureRpc(bool brief)
        {
            if (World.MovingTruck.Instance != null) World.MovingTruck.Instance.BeginDeparture(brief);
        }

        bool _truckSeen;
        readonly HashSet<ulong> _truckSkips = new();

        bool TruckSkipped() => _truckSkips.Count > 0 && (_truckSkips.Contains(NetworkManager.ServerClientId) || PlayerNetwork.All.Keys.All(_truckSkips.Contains));

        /// <summary>Un joueur a maintenu Espace pendant la cinématique d'arrivée.</summary>
        [Rpc(SendTo.Server)]
        public void SkipTruckRpc(RpcParams rpcParams = default)
        {
            if (_truckLeaving) _truckSkips.Add(rpcParams.Receive.SenderClientId);
        }

        // ------------------------------------------------------------------
        // Réglages de la partie (lobby, choisis par l'hôte)
        // ------------------------------------------------------------------

        public enum Visibility : byte { Amis, Code, Publique }

        /// <summary>Dégâts entre joueurs (coups de poing, bâton, épée).</summary>
        public readonly NetworkVariable<bool> FriendlyFire = new(true);
        public readonly NetworkVariable<byte> MaxPlayers = new(4);
        /// <summary>Étage de départ (1-4) ; 5 = le Jardin d'hiver, scène de test à part, en solo.</summary>
        public readonly NetworkVariable<byte> StartLevel = new(1);

        /// <summary>
        /// Choix de l'étage de départ dans le lobby. VRAI pendant le développement (pour tester chaque étage) ;
        /// à passer à FAUX pour la sortie Steam : la partie commence alors toujours au Level 1.
        /// </summary>
        public const bool LevelChoice = true;
        public readonly NetworkVariable<Visibility> LobbyVisibility = new(Visibility.Code);

        /// <summary>Tous les joueurs connectés ont appuyé sur PRÊT.</summary>
        public static bool AllReady => PlayerNetwork.All.Count > 0 && PlayerNetwork.All.Values.All(p => p.Ready.Value);

        /// <summary>L'hôte change un réglage de la partie (seulement dans la salle d'attente).</summary>
        [Rpc(SendTo.Server)]
        public void SetSessionRpc(bool friendlyFire, byte maxPlayers, byte startLevel, Visibility visibility, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || Phase.Value != GamePhase.Attente || _truckLeaving) return;
            FriendlyFire.Value = friendlyFire;
            // On ne descend pas sous le nombre de joueurs déjà là.
            MaxPlayers.Value = (byte)Mathf.Clamp(maxPlayers, Mathf.Max(1, PlayerNetwork.All.Count), 4);
            // Version de développement : tous les étages au choix, parking compris. Version Steam : toujours le Level 1.
            if (_resume == null) StartLevel.Value = (byte)Mathf.Clamp(startLevel, 1, LevelChoice ? LastLevel : 1);
            LobbyVisibility.Value = visibility;
            HotelDeNuit.Network.SteamPlatform.SetVisibility(visibility);
            HotelDeNuit.Network.SteamPlatform.SetMaxPlayers(MaxPlayers.Value);
        }

        [Rpc(SendTo.Server)]
        public void RequestStartFloorRpc()
        {
            if (Phase.Value != GamePhase.Lobby) return;
            StartFloor();
        }

        /// <summary>Level 5 (scène à part) : la fouille démarre directement, sans camion ni salle d'attente.</summary>
        public void StartFloorNow() { if (IsServer && Phase.Value != GamePhase.Exploration) StartFloor(); }

        void StartFloor()
        {
            var layout = LevelLayout.Instance;
            OpenedContainers.Clear();
            OpenDoors.Clear(); // toutes les portes des chambres sont refermées
            AjarDoors.Clear();
            UnlockedDoors.Clear();
            PowerOn.Value = true;
            ExitDoorOpen.Value = false;
            KnightsAwake.Value = false;
            LaundryLocked.Value = false;
            LaundryDoorOpen.Value = false;
            CamerasOn.Value = true;
            Alarm.Value = false;
            AlarmTarget = null;
            _lastInBedroom.Clear();
            _powerTimer = layout.hasPowerCuts ? NextPowerCut(layout) : -1f;
            ResetParking(layout);
            ResetDirection(layout);
            ResetCostumerie(layout);
            ResetMineWing(layout);
            ResetCinema(layout);
            ResetTheatre(layout);
            ResetFifth();
            ChooseMissions();
            SpawnLoot(layout);
            SpawnMonsters(layout);
            Phase.Value = GamePhase.Exploration;
            Announce($"Étage {Level.Value}.");
        }

        /// <summary>
        /// Raccourci de test (hôte seulement, hors fouille) : envoie toute l'équipe directement à un étage.
        /// À retirer ou cacher avant la sortie du jeu.
        /// </summary>
        [Rpc(SendTo.Server)]
        public void DebugGoToLevelRpc(int level, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || Phase.Value == GamePhase.Exploration) return;
            Level.Value = Mathf.Max(1, level);
            MapPieces.Value = 0;
            Phase.Value = GamePhase.Lobby;
            var layout = LevelLayout.Instance;
            if (Cart.Instance != null) Cart.Instance.ResetTo(layout.cartSpawn.position, layout.cartSpawn.rotation);
            TeleportAll(layout.playerSpawnPoints);
            Announce($"[TEST] Direction le Level {Level.Value} : {layout.levelName}.");
            if (Level.Value >= 2) StartFloor(); // à partir du Level 2, la fouille démarre dès l'arrivée
        }

        /// <summary>
        /// Porte de sortie de l'étage (en haut de l'escalier du restaurant) : elle s'ouvre seulement si les
        /// 3 bouts de carte ont été trouvés et que tous les joueurs vivants sont près d'elle (avec le chariot si possible).
        /// </summary>
        [Rpc(SendTo.Server)]
        public void RequestExitDoorRpc(RpcParams rpcParams = default)
        {
            var layout = LevelLayout.Instance;
            if (Phase.Value != GamePhase.Exploration || _departing || !layout.hasExitDoor) return;
            PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var sender);
            if (MapPiecesFound < MapPiecesRequired)
            {
                if (sender != null) sender.NotifyRpc($"La porte est scellée : il faut les {MapPiecesRequired} bouts de carte ({MapPiecesFound}/{MapPiecesRequired}).");
                return;
            }
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).ToList();
            bool freightLift = layout.levelNumber == ParkingLevel;
            if (alive.Any(p => !layout.exitZone.Contains(p.transform.position)))
            {
                Announce(freightLift
                    ? "Tous les joueurs vivants doivent être dans le monte-charge (niveau -3) !"
                    : "Tous les joueurs vivants doivent être près de la porte de sortie (en haut de l'escalier) !");
                return;
            }

            // Les bouts de carte portés comptent pour l'équipe.
            foreach (var p in alive)
            {
                MapPieces.Value = Mathf.Min(MapPiecesRequired, MapPieces.Value + p.Inventory.MapPieces.Value);
                p.Inventory.MapPieces.Value = 0;
            }
            _departing = true;
            ExitDoorOpen.Value = true;
            TransitionRpc(freightLift ? "MONTE-CHARGE" : "SORTIE", freightLift
                ? "La grille se referme, le monte-charge remonte lentement vers la boutique..."
                : "La porte s'ouvre sur un escalier de service... vous quittez l'étage.", freightLift);
            StartCoroutine(DepartAfterDelay());
        }
        float NextPowerCut(LevelLayout layout) =>
            layout.powerCutInterval.y > 0f ? Random.Range(layout.powerCutInterval.x, layout.powerCutInterval.y) : Random.Range(powerCutDelay.x, powerCutDelay.y);

        /// <summary>Level 3 : lever le levier du disjoncteur rallume tout (pas besoin de fusible).</summary>
        [Rpc(SendTo.Server)]
        public void ResetBreakerRpc(RpcParams rpcParams = default)
        {
            var layout = LevelLayout.Instance;
            if (Phase.Value == GamePhase.Exploration && DarkZones.Value != 0
                && PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var electrician) && !electrician.IsDead)
            {
                RelightNeons(electrician);
                return;
            }
            if (PowerOn.Value || Phase.Value != GamePhase.Exploration || !layout.usesBreaker) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            PowerOn.Value = true;
            _powerTimer = NextPowerCut(layout);
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.6f, player.OwnerClientId, NoiseKind.Chute));
            Announce($"{player.DisplayName} a relevé le disjoncteur.");
        }

        // ------------------------------------------------------------------
        // Level 3 : la lingerie (prison de la Femme de Ménage)
        // ------------------------------------------------------------------

        /// <summary>La Femme de Ménage attrape un joueur : il est enfermé dans la lingerie.</summary>
        public void CaptureInLaundry(PlayerNetwork player)
        {
            var layout = LevelLayout.Instance;
            if (!IsServer || player == null || player.IsDead || layout.laundryPrisonPoint == null) return;
            var cart = Cart.Instance;
            if (cart != null && cart.PusherId.Value == player.OwnerClientId) cart.ForceRelease();
            player.TeleportRpc(layout.laundryPrisonPoint.position, layout.laundryPrisonPoint.rotation);
            LaundryDoorOpen.Value = false;
            LaundryLocked.Value = true;
            Announce($"{player.DisplayName} a disparu...");
        }

        /// <summary>La Femme de Ménage revient déposer du linge : la porte reste ouverte quelques secondes.</summary>
        public void MaidOpensLaundry(bool open)
        {
            if (!IsServer) return;
            LaundryDoorOpen.Value = open;
            if (open) LaundryLocked.Value = false;
            else LaundryLocked.Value = PlayerNetwork.All.Values.Any(p => !p.IsDead && LevelLayout.Instance.laundryBounds.Contains(p.transform.position));
        }

        [Rpc(SendTo.Server)]
        public void ToggleLaundryDoorRpc(RpcParams rpcParams = default)
        {
            var layout = LevelLayout.Instance;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (LaundryLocked.Value)
            {
                bool inside = layout.laundryBounds.Contains(player.transform.position);
                // Level 6 : le camion s'ouvre de l'extérieur, sans clé.
                if (!inside && layout.prisonOpensFromOutside)
                {
                    LaundryLocked.Value = false;
                    LaundryDoorOpen.Value = true;
                    NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.45f, player.OwnerClientId, NoiseKind.Chute));
                    Announce($"{player.DisplayName} a ouvert {layout.prisonName} !");
                    return;
                }
                if (inside || player.Inventory.LaundryKeys.Value <= 0)
                {
                    player.NotifyRpc(inside
                        ? "Fermée à clé."
                        : "Fermée à clé.");
                    return;
                }
                player.Inventory.LaundryKeys.Value--;
                LaundryLocked.Value = false;
                LaundryDoorOpen.Value = true;
                Announce($"{player.DisplayName} a ouvert la lingerie !");
                return;
            }
            LaundryDoorOpen.Value = !LaundryDoorOpen.Value;
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.3f, player.OwnerClientId, NoiseKind.Chute));
        }
        /// <summary>Tableau électrique : un fusible rallume tout.</summary>
        [Rpc(SendTo.Server)]
        public void RestorePowerRpc(RpcParams rpcParams = default)
        {
            if (PowerOn.Value || Phase.Value != GamePhase.Exploration) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (player.Inventory.Fuses.Value <= 0)
            {
                player.NotifyRpc("Il manque quelque chose...");
                return;
            }
            player.Inventory.Fuses.Value--;
            PowerOn.Value = true;
            ExitDoorOpen.Value = false;
            _powerTimer = NextPowerCut(LevelLayout.Instance);
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.5f, player.OwnerClientId, NoiseKind.Chute));
            Announce($"{player.DisplayName} a réarmé le tableau électrique : la lumière revient !");
        }

        [Rpc(SendTo.Server)]
        public void ToggleDoorRpc(int index, RpcParams rpcParams = default)
        {
            var doors = LevelLayout.Instance.doors;
            if (doors == null || index < 0 || index >= doors.Length) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (Vector3.Distance(player.transform.position, doors[index].transform.position) > 3.5f) return;

            // Porte verrouillée : il faut une clé (consommée), ensuite elle reste déverrouillée pour l'étage.
            if (doors[index].locked && !UnlockedDoors.Contains(index))
            {
                if (player.Inventory.Keys.Value <= 0)
                {
                    player.NotifyRpc("Porte verrouillée.");
                    return;
                }
                player.Inventory.Keys.Value--;
                UnlockedDoors.Add(index);
                Announce($"{player.DisplayName} a déverrouillé {doors[index].roomName}.");
            }

            if (OpenDoors.Contains(index)) OpenDoors.Remove(index);
            else OpenDoors.Add(index);
            NoiseSystem.Emit(new NoiseEvent(doors[index].transform.position, 0.3f, player.OwnerClientId, NoiseKind.Chute));
        }

        [Rpc(SendTo.Server)]
        public void OpenContainerRpc(int index, RpcParams rpcParams = default)
        {
            var layout = LevelLayout.Instance;
            if (Phase.Value != GamePhase.Exploration || OpenedContainers.Contains(index)) return;
            if (index < 0 || index >= layout.containers.Length) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            var container = layout.containers[index];
            if (Vector3.Distance(player.transform.position, container.transform.position) > 3.5f) return;
            // Coffre de voiture fermé : il faut la clé du tableau, ou un pied de biche.
            if (container.carTrunk && container.car != null && !container.car.HasKey && !player.Inventory.Has(ItemType.PiedDeBiche))
            {
                player.NotifyRpc(container.LockedText);
                return;
            }

            OpenedContainers.Add(index);
            NoiseSystem.Emit(new NoiseEvent(container.transform.position, 0.35f, player.OwnerClientId, NoiseKind.Chute));
            if (container.car != null) OnCarOpened(container, player);
            if (_containerContents.TryGetValue(index, out int lootId) && lootId >= 0)
                SpawnLootAt(container.itemPoint.position, lootId);
            else player.NotifyRpc("Vide...");
        }

        [Rpc(SendTo.Server)]
        public void RequestExtractionRpc()
        {
            if (Phase.Value != GamePhase.Exploration || _departing) return;
            var layout = LevelLayout.Instance;

            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).ToList();
            if (layout.hasExitDoor)
            {
                Announce(layout.levelNumber == ParkingLevel
                    ? $"Au parking, on sort par le monte-charge du niveau -3 (il faut les {MapPiecesRequired} bouts de carte)."
                    : "À cet étage, on sort par l'escalier du restaurant (il faut les 3 bouts de carte).");
                return;
            }
            if (alive.Any(p => !layout.IsInDepartureZone(p.transform.position)))
            {
                Announce(layout.hasDepartureZone
                    ? "Tous les joueurs vivants doivent être près du levier pour partir !"
                    : "Tous les joueurs vivants doivent être revenus au spawn pour partir !");
                return;
            }

            // Séquence de départ : le levier s'abaisse, la machinerie gronde, l'écran passe au noir...
            _departing = true;
            DepartureRpc();
            StartCoroutine(DepartAfterDelay());
        }

        [Rpc(SendTo.Everyone)]
        void DepartureRpc()
        {
            DepartureStarted?.Invoke();
            TransitionStarted?.Invoke("DÉPART", "La machinerie de l'hôtel vous emmène vers la boutique...", false);
        }

        System.Collections.IEnumerator DepartAfterDelay()
        {
            yield return new WaitForSeconds(DepartureDuration);
            _departing = false;
            if (Phase.Value == GamePhase.Exploration) CompleteExtraction();
        }


        /// <summary>
        /// Fin du Jardin d'hiver dans le jeu principal (appelé par Etage5Game) : vente comme à la fin d'une fouille,
        /// puis la boutique. Fuite réussie : la salle serveur s'ouvre et l'ascenseur descendra au parking.
        /// Sinon (équipe tombée, ou personne dans l'ascenseur) : les graines sont perdues, on refera le jardin.
        /// </summary>
        public void FinishGarden(bool fled, string message)
        {
            if (!IsServer || Phase.Value != GamePhase.Exploration) return;
            if (!fled) MapPieces.Value = 0;
            CompleteExtraction(message + " ");
            if (!fled) return;
            ServerRoomUnlocked.Value = true;
            _cameFromGarden = true;
            Announce("Talkie, une voix grave : « Beau travail. Au fond de la boutique, la vieille porte de la réserve a été changée. Allez voir ce que vos prédécesseurs ont laissé. »");
        }
        /// <summary>Vente du butin, bilan des missions, passage à la boutique.</summary>
        void CompleteExtraction(string prefix = "")
        {
            var layout = LevelLayout.Instance;
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).ToList();

            // Tout ce qui est vendu : le chariot (s'il est au spawn) + ce que les joueurs ont dans les mains.
            int sale = 0;
            var soldIds = new List<int>();
            string cartText;
            var cart = Cart.Instance;
            if (cart != null && InFinishZone(layout, cart.transform.position))
            {
                sale += cart.TotalValue;
                foreach (var id in cart.Contents) soldIds.Add(id);
                cartText = $"Chariot vendu : {cart.TotalValue} $.";
            }
            else cartText = cart != null && cart.Contents.Count > 0
                ? layout.hasDepartureZone ? "Le chariot n'était pas près du levier : son contenu est perdu." : "Le chariot n'a pas été ramené au spawn : son contenu est perdu."
                : "Chariot vide.";
            foreach (var p in alive)
            {
                if (!p.Inventory.IsCarrying) continue;
                sale += p.Inventory.CarriedValue.Value;
                soldIds.Add(p.Inventory.CarriedLoot.Value);
            }

            int bonus = EvaluateMissions(sale, soldIds);
            string bonusText = bonus > 0 ? $" Missions réussies : +{bonus} $." : "";
            EndFloor(sale + bonus, $"{prefix}Fouille terminée ! {cartText}{bonusText} Total : {sale + bonus} $. Carte : {MapPieces.Value}/{MapPiecesRequired}.");
        }

        /// <summary>Porte de sortie de la boutique : ascenseur vers l'étage suivant (carte complète) ou retour au même étage.</summary>
        [Rpc(SendTo.Server)]
        public void RequestLeaveShopRpc()
        {
            if (Phase.Value != GamePhase.Boutique || _departing) return;
            _departing = true;
            // Fin de la V1 vue : l'ascenseur de service descend au parking souterrain (Level 6).
            if (GoesToParking())
            {
                TransitionRpc("ASCENSEUR", "L'ascenseur de service descend... Parking, niveau -1.", true);
                StartCoroutine(LeaveShopAfterDelay(false, true));
                return;
            }
            // Après le parking : plus d'étage construit au-delà du dernier, on refait le même.
            bool newLevel = MapComplete && (Level.Value < ParkingLevel || LevelLayout.Exists(Level.Value + 1));
            TransitionRpc(newLevel ? "ASCENSEUR" : "RETOUR",
                newLevel ? "L'ascenseur de service vous emmène à l'étage suivant..." : $"Retour à l'étage {Level.Value}...", newLevel);
            StartCoroutine(LeaveShopAfterDelay(newLevel, false));
        }

        System.Collections.IEnumerator LeaveShopAfterDelay(bool newLevel, bool parking)
        {
            yield return new WaitForSeconds(DepartureDuration);
            _departing = false;

            string text;
            if (parking)
            {
                bool again = Level.Value == ParkingLevel;
                text = again && MapComplete
                    ? "Le parking n'a pas encore d'étage plus bas : retour au niveau -1 pour une nouvelle fouille."
                    : again ? $"Carte incomplète ({MapPieces.Value}/{MapPiecesRequired}) : retour au parking."
                    : "Parking souterrain, niveau -1. Les voitures de 1957 sont toujours là...";
                Level.Value = ParkingLevel;
                MapPieces.Value = again && !MapComplete ? MapPieces.Value : 0;
                _cameFromGarden = false;
            }
            else if (newLevel)
            {
                Level.Value++;
                // Pas de plan pour ce numéro (le Jardin d'hiver, Level 5, est une scène à part) : on passe au suivant.
                while (!LevelLayout.Exists(Level.Value) && LevelLayout.Exists(Level.Value + 1)) Level.Value++;
                MapPieces.Value = 0;
                text = $"Carte complète ! Bienvenue au Level {Level.Value} : {LevelLayout.Instance.levelName}.";
            }
            else if (MapComplete)
            {
                MapPieces.Value = 0;
                text = $"Il n'y a pas encore d'étage après {LevelLayout.Instance.levelName} : retour au Level {Level.Value} pour une nouvelle fouille.";
            }
            else text = $"Carte incomplète ({MapPieces.Value}/{MapPiecesRequired}) : il faut refaire une fouille de l'étage {Level.Value}.";

            Phase.Value = GamePhase.Lobby;
            var layout = LevelLayout.Instance;
            if (Cart.Instance != null) Cart.Instance.ResetTo(layout.cartSpawn.position, layout.cartSpawn.rotation);
            TeleportAll(layout.playerSpawnPoints);
            if (Level.Value >= 2)
            {
                // À partir du Level 2 : la fouille démarre dès la sortie de l'ascenseur.
                Announce(text);
                StartFloor();
            }
            else Announce(text + " Ouvrez la porte quand vous êtes prêts.");
        }

        /// <summary>Fondu au noir chez tout le monde (départ, ascenseur...).</summary>
        public static event Action<string, string, bool> TransitionStarted;

        [Rpc(SendTo.Everyone)]
        void TransitionRpc(string title, string subtitle, bool elevator) => TransitionStarted?.Invoke(title, subtitle, elevator);

        [Rpc(SendTo.Server)]
        public void BuyRpc(ShopOffer offer, RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Boutique) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player)) return;

            int price = ItemCatalog.Price(offer);
            if (!ItemCatalog.IsAvailable(offer, this)) return;
            var item = ItemCatalog.OfferItem(offer);
            if (ItemCatalog.OnePerPlayer(item) && player.Inventory.Has(item))
            {
                player.NotifyRpc($"Tu as déjà un {ItemCatalog.Name(item).ToLowerInvariant()}.");
                return;
            }
            if (Money.Value < price)
            {
                player.NotifyRpc("Pas assez d'argent dans la caisse commune.");
                return;
            }

            if (offer == ShopOffer.Piles)
            {
                if (!player.Inventory.Has(ItemType.LampeTorche))
                {
                    player.NotifyRpc("Il te faut d'abord une lampe torche.");
                    return;
                }
                player.RechargeFlashlightRpc();
            }
            else if (!player.Inventory.TryAdd(ItemCatalog.OfferItem(offer)))
            {
                player.NotifyRpc("Inventaire plein (4 emplacements).");
                return;
            }

            Money.Value -= price;
            Announce($"{player.DisplayName} a acheté : {ItemCatalog.OfferName(offer)} (-{price} $).");
        }

        // ------------------------------------------------------------------
        // Missions
        // ------------------------------------------------------------------

        void ChooseMissions()
        {
            Missions.Clear();
            var types = new List<MissionType>
            {
                MissionType.Quota, MissionType.ObjetMaudit, MissionType.Silence,
                MissionType.PersonneNeMeurt, MissionType.Materiaux, MissionType.Maudits,
            };
            if (LevelLayout.Instance.pianoSeat == null) types.Remove(MissionType.Silence); // pas de Pianiste Mystérieuse ici
            int level = Level.Value;
            for (int i = 0; i < missionsPerFloor && types.Count > 0; i++)
            {
                var type = types[Random.Range(0, types.Count)];
                types.Remove(type);
                if (type == MissionType.ObjetMaudit) types.Remove(MissionType.Maudits);
                if (type == MissionType.Maudits) types.Remove(MissionType.ObjetMaudit);

                var mission = new Mission { type = type, status = MissionStatus.EnCours };
                switch (type)
                {
                    case MissionType.Quota: mission.target = 100 + 40 * (level - 1); mission.reward = 60; break;
                    case MissionType.ObjetMaudit: mission.target = LootCatalog.RandomCursedId(); mission.reward = 80; break;
                    case MissionType.Silence: mission.reward = 70; break;
                    case MissionType.PersonneNeMeurt: mission.reward = 70; break;
                    case MissionType.Materiaux: mission.target = 3; mission.reward = 45; break;
                    case MissionType.Maudits: mission.target = 2; mission.reward = 90; break;
                }
                Missions.Add(mission);
            }
        }

        void SetMissionStatus(int index, MissionStatus status)
        {
            var m = Missions[index];
            m.status = status;
            Missions[index] = m;
        }

        void FailMission(MissionType type, string reason)
        {
            for (int i = 0; i < Missions.Count; i++)
            {
                if (Missions[i].type != type || Missions[i].status != MissionStatus.EnCours) continue;
                SetMissionStatus(i, MissionStatus.Ratee);
                Announce("Mission ratée : " + reason);
            }
        }

        /// <summary>La Pianiste Mystérieuse s'est levée pour chasser.</summary>
        public void OnPianistAwakened() => FailMission(MissionType.Silence, "la Pianiste Mystérieuse s'est réveillée.");

        public void OnPlayerDied() => FailMission(MissionType.PersonneNeMeurt, "un membre de l'équipe est mort.");

        int EvaluateMissions(int sale, List<int> soldIds)
        {
            int bonus = 0;
            for (int i = 0; i < Missions.Count; i++)
            {
                var m = Missions[i];
                if (m.status != MissionStatus.EnCours) continue;
                bool success = m.type switch
                {
                    MissionType.Quota => sale >= m.target,
                    MissionType.ObjetMaudit => soldIds.Contains(m.target),
                    MissionType.Materiaux => soldIds.Count(id => LootCatalog.Get(id).category == LootCategory.Materiau) >= m.target,
                    MissionType.Maudits => soldIds.Count(id => LootCatalog.Get(id).category == LootCategory.Maudit) >= m.target,
                    _ => true, // Silence et Personne ne meurt : réussies si rien ne les a fait rater
                };
                SetMissionStatus(i, success ? MissionStatus.Reussie : MissionStatus.Ratee);
                if (success) bonus += m.reward;
            }
            return bonus;
        }

        // ------------------------------------------------------------------
        // Serveur
        // ------------------------------------------------------------------

        /// <summary>
        /// Un coup a porté (serveur) : petit recul pour un monstre (sa NavMeshAgent), puis l'effet
        /// (flash rouge, gouttes, son) chez tout le monde.
        /// </summary>
        public void Hit(NetworkObject target, Vector3 attackerPosition, ItemType weapon)
        {
            if (!IsServer || target == null) return;
            var dir = target.transform.position - attackerPosition;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : target.transform.forward;
            if (target.GetComponent<PlayerNetwork>() == null && target.TryGetComponent<NavMeshAgent>(out var agent) && agent.enabled && agent.isOnNavMesh)
                agent.Move(dir * (weapon == ItemType.Epee ? 0.45f : 0.3f)); // léger recul
            var point = target.transform.position + Vector3.up * 1.25f - dir * 0.3f;
            HitEffectRpc(target, point, dir, weapon);
        }

        [Rpc(SendTo.Everyone)]
        void HitEffectRpc(NetworkObjectReference targetRef, Vector3 point, Vector3 direction, ItemType weapon)
        {
            if (targetRef.TryGet(out var target)) HitFeedback.Play(target.gameObject, point, direction, weapon);
        }

        public void Announce(string text)
        {
            if (IsServer) MessageRpc(text);
        }

        [Rpc(SendTo.Everyone)]
        void MessageRpc(string text) => MessageReceived?.Invoke(text);

        /// <summary>Fait apparaître un objet. value &lt; 0 = valeur neuve du catalogue.</summary>
        public LootItem SpawnLootAt(Vector3 position, int lootId, int value = -1)
        {
            var obj = Instantiate(lootPrefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var loot = obj.GetComponent<LootItem>();
            loot.Init(lootId, value >= 0 ? value : LootCatalog.Get(lootId).value);
            obj.Spawn(true);
            _floorObjects.Add(obj);
            return loot;
        }

        void SpawnLoot(LevelLayout layout)
        {
            var points = Shuffled(layout.lootPoints);
            foreach (var point in points.Take(lootCount))
                SpawnLootAt(point.position, LootCatalog.RandomId());

            // Étages avec coupures de courant : des fusibles traînent au sol (d'autres sont dans les coffres).
            if (layout.hasPowerCuts)
            {
                var fusePoints = layout.fusePoints != null && layout.fusePoints.Length > 0 ? Shuffled(layout.fusePoints) : points.Skip(lootCount).ToList();
                foreach (var point in fusePoints.Take(Mathf.Max(0, fusesPerFloor - 2)))
                    SpawnLootAt(point.position, LootCatalog.FuseId);
            }

            // La salle du piano : du butin précieux pour donner envie d'y aller.
            foreach (var point in Shuffled(layout.pianoRoomLootPoints).Take(pianoRoomLootCount))
                SpawnLootAt(point.position, LootCatalog.RandomValuableId(pianoRoomMinValue));

            FillContainers(layout);

            // Level 3 : la clé de la lingerie, quelque part dans la pièce où travaille la Femme de Ménage.
            if (layout.laundryKeyPoints != null && layout.laundryKeyPoints.Length > 0)
                SpawnLootAt(layout.laundryKeyPoints[Random.Range(0, layout.laundryKeyPoints.Length)].position, LootCatalog.LaundryKeyId);

            // Level 2 : une seule lampe torche cachée dans la cuisine (pour qui a perdu la sienne).
            if (layout.flashlightPoints != null && layout.flashlightPoints.Length > 0)
                SpawnLootAt(layout.flashlightPoints[Random.Range(0, layout.flashlightPoints.Length)].position, LootCatalog.FlashlightId);
        }

        /// <summary>
        /// Remplit les coffres : bouts de carte manquants (un toujours dans la salle du piano),
        /// l'objet maudit demandé par une mission, puis du butin au hasard.
        /// </summary>
        void FillContainers(LevelLayout layout)
        {
            _containerContents.Clear();
            _lastPieceHint = false;
            var containers = layout.containers ?? Array.Empty<LootContainer>();
            // Level 6 : les coffres de voiture sans clé au tableau passent en dernier. Ils ne reçoivent que du butin,
            // jamais un bout de carte ni un objet de mission (il faudrait un pied de biche pour finir l'étage).
            var free = Enumerable.Range(0, containers.Length).OrderBy(_ => Random.value)
                .OrderBy(i => containers[i] != null && containers[i].NeedsCrowbar ? 1 : 0).ToList();
            // Coffres des chambres bonus : à part (jamais de clé, fusible ni bout de carte), remplis à la fin.
            var bonus = free.Where(i => containers[i] != null && containers[i].bonusRoom).ToList();
            free.RemoveAll(bonus.Contains);

            // D'abord les clés (une par porte verrouillée), jamais derrière une porte verrouillée.
            int keys = layout.doors == null ? 0 : layout.doors.Count(d => d != null && d.locked);
            foreach (var i in free.Where(i => !containers[i].behindLockedDoor).Take(keys).ToList())
            {
                _containerContents[i] = LootCatalog.KeyId;
                free.Remove(i);
            }
            if (layout.hasPowerCuts)
                foreach (var i in free.Where(i => !containers[i].behindLockedDoor).Take(2).ToList())
                {
                    _containerContents[i] = LootCatalog.FuseId;
                    free.Remove(i);
                }

            // Level 5 : le but, ce sont les 3 Graines de Lune (déjà posées dans le jardin), pas de bout de carte.
            int missing = layout.levelNumber == 5 ? 0 : MapPiecesRequired - MapPieces.Value;
            // Levels 8 et 9 : un morceau est la récompense de la mécanique de l'étage (clé du balcon, boîte n° 5).
            if (layout.levelNumber == CinemaLevel && !VhsTaken.Value) missing--;
            missing -= MissingSpecialPieces(layout); // Level 8 : clé du balcon et cabinet secret
            if (missing > 0)
            {
                int piano = -1;
                foreach (var i in free)
                    if (containers[i].inPianoRoom) { piano = i; break; }
                if (piano >= 0)
                {
                    _containerContents[piano] = LootCatalog.MapPieceId;
                    free.Remove(piano);
                    missing--;
                }
                foreach (var i in free.Where(i => !containers[i].inPianoRoom).Take(missing).ToList())
                {
                    _containerContents[i] = LootCatalog.MapPieceId;
                    free.Remove(i);
                }
            }

            foreach (var m in Missions)
            {
                if (m.type == MissionType.ObjetMaudit && free.Count > 0)
                {
                    _containerContents[free[0]] = m.target;
                    free.RemoveAt(0);
                }
                if (m.type == MissionType.Maudits)
                    for (int k = 0; k < m.target + 1 && free.Count > 0; k++)
                    {
                        _containerContents[free[0]] = LootCatalog.RandomCursedId();
                        free.RemoveAt(0);
                    }
            }

            foreach (var i in free)
            {
                if (Random.value > containerLootChance) continue;
                _containerContents[i] = Random.value < containerCursedChance ? LootCatalog.RandomCursedId() : LootCatalog.RandomId();
            }

            // Chambres bonus (« Plan agrandi ») : chaque coffre contient un objet à revendre.
            if (ExtraRooms.Value)
                foreach (var i in bonus) _containerContents[i] = LootCatalog.RandomId();
        }

        void SpawnMonsters(LevelLayout layout)
        {
            // Pianiste Mystérieuse (Level 1 et Level 3), araignée plus tard (Level 1).
            if (layout.pianoSeat != null) SpawnMonster(pianistPrefab, layout.pianoSeat.position, layout.pianoSeat.rotation);
            if (layout.hasSpider) _spiderTimer = spiderDelay;
            // Level 3 : les statues (endormies au début) et la Femme de Ménage.
            if (layout.knightSpawnPoints != null && knightPrefab != null)
                foreach (var point in layout.knightSpawnPoints) SpawnMonster(knightPrefab, point.position, point.rotation);
            if (layout.maidSpawn != null && maidPrefab != null) SpawnMonster(maidPrefab, layout.maidSpawn.position, layout.maidSpawn.rotation);
            // Level 2 : le Chef dans les cuisines, le Maître d'hôtel au restaurant.
            if (layout.chefSpawn != null) SpawnMonster(chefPrefab, layout.chefSpawn.position, layout.chefSpawn.rotation);
            if (layout.butlerSpawn != null) SpawnMonster(butlerPrefab, layout.butlerSpawn.position, layout.butlerSpawn.rotation);
            // Level 4 : un humain par chambre, deux gardes à la sécurité, deux serveurs à la salle des repas.
            if (layout.humanBedsides != null && humanPrefab != null)
                for (int i = 0; i < layout.humanBedsides.Length; i++)
                {
                    var bed = layout.humanBedsides[i];
                    var human = SpawnMonster(humanPrefab, bed.position, bed.rotation);
                    if (human != null) human.GetComponent<Monsters.HumanNPC>().Home.Value = i;
                }
            if (layout.guardSpawns != null && guardPrefab != null)
                for (int i = 0; i < layout.guardSpawns.Length; i++)
                {
                    var guard = SpawnMonster(guardPrefab, layout.guardSpawns[i].position, layout.guardSpawns[i].rotation);
                    if (guard != null) guard.GetComponent<Monsters.GuardMonster>().patrols = i == 0; // l'un fait des rondes, l'autre surveille les écrans
                }
            if (layout.waiterPass != null && waiterPrefab != null)
                for (int i = 0; i < 2; i++)
                    SpawnMonster(waiterPrefab, layout.waiterPass.position + layout.waiterPass.right * (i * 1.2f - 0.6f), layout.waiterPass.rotation);
            // Level 6 : les Passagers dans leurs voitures, le Gardien, l'Équipier.
            SpawnParkingMonsters(layout);
            // Level 7 : la Standardiste, assise au standard.
            SpawnDirectionMonsters(layout);
            SpawnCostumeMonsters(layout);
            SpawnWingMonsters(layout);
            SpawnCinemaMonsters(layout);
            SpawnTheatreMonsters(layout);
            // Level 5 : les règles du Jardin d'hiver, qui font apparaître la Fleur-Gueule dans son nid.
            if (layout.levelNumber == GardenLevel && gardenRulesPrefab != null)
            {
                var rules = Instantiate(gardenRulesPrefab);
                rules.Spawn(true);
                _floorObjects.Add(rules);
                var fleur = Etage5.FleurGueuleMonster.Instance;
                if (fleur != null && fleur.NetworkObject != null) _floorObjects.Add(fleur.NetworkObject);
            }
        }

        /// <summary>L'araignée apparaît au point (tiré parmi les plus éloignés) loin des joueurs.</summary>
        void SpawnSpider(LevelLayout layout)
        {
            _spiderTimer = -1f;
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).Select(p => p.transform.position).ToList();
            var candidates = layout.spiderSpawnPoints
                .OrderByDescending(pt => alive.Count == 0 ? 0f : alive.Min(pos => Vector3.Distance(pos, pt.position)))
                .Take(3).ToList();
            var point = candidates[Random.Range(0, candidates.Count)].position;
            SpawnMonster(spiderPrefab, point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        }

        /// <summary>L'araignée a fini son tour et part par le salon du piano : elle reviendra plus tard.</summary>
        public void OnSpiderLeft(NetworkObject spider)
        {
            if (!IsServer || spider == null || !spider.IsSpawned) return;
            _floorObjects.Remove(spider);
            spider.Despawn(true);
            if (Phase.Value != GamePhase.Exploration) return;
            _spiderTimer = spiderReturnDelay;
        }

        NetworkObject SpawnMonster(NetworkObject prefab, Vector3 position, Quaternion rotation)
        {
            if (NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas)) position = hit.position;
            var monster = Instantiate(prefab, position, rotation);
            monster.Spawn(true);
            _floorObjects.Add(monster);
            return monster;
        }

        void EndFloor(int earned, string message)
        {
            var floor = LevelLayout.Instance;
            if (floor.shopSpawnPoints == null || floor.shopSpawnPoints.Length == 0)
            {
                // Étage sans boutique (Level 5, le Jardin d'hiver, scène à part) : retour au jeu principal, à la boutique.
                Network.NetworkBootstrap.ReturnToShop("Toute l'équipe est tombée dans le Jardin d'hiver...");
                return;
            }

            Money.Value += earned;
            _spiderTimer = -1f;

            foreach (var obj in _floorObjects)
                if (obj != null && obj.IsSpawned) obj.Despawn(true);
            _floorObjects.Clear();
            _containerContents.Clear();
            OpenedContainers.Clear();
            PowerOn.Value = true;
            ExitDoorOpen.Value = false;
            _powerTimer = -1f;

            var layout = LevelLayout.Instance;
            var cart = Cart.Instance;
            if (cart != null)
            {
                cart.Clear();
                cart.ResetTo(layout.cartSpawn.position, layout.cartSpawn.rotation);
            }

            foreach (var p in PlayerNetwork.All.Values)
            {
                p.Revive();
                p.Inventory.ResetForNewFloor();
            }
            TeleportAll(layout.shopSpawnPoints);

            Phase.Value = GamePhase.Boutique;
            Announce(message + " Bienvenue à la boutique : achetez, puis prenez la porte pour repartir.");
        }

        /// <summary>
        /// Retour du Level 5 (scène à part) : la nouvelle partie commence directement à la boutique.
        /// En sortant de la boutique, on repart au Level 4.
        /// </summary>
        public void ArriveAtShop(string message)
        {
            if (!IsServer) return;
            Level.Value = 4;
            MapPieces.Value = 0;
            Phase.Value = GamePhase.Boutique;
            foreach (var p in PlayerNetwork.All.Values)
            {
                p.Revive();
                p.Inventory.ResetForNewFloor();
            }
            TeleportAll(LevelLayout.Instance.shopSpawnPoints);
            Announce((string.IsNullOrEmpty(message) ? "" : message + " ") + "Bienvenue à la boutique : achetez, puis prenez la porte pour repartir.");
            ServerRoomUnlocked.Value = EndingReachedThisRun;
            _cameFromGarden = ServerRoomUnlocked.Value; // l'ascenseur de la boutique descendra au parking
            if (ServerRoomUnlocked.Value) // à chaque partie où le Level 5 vient d'être fini
            {
                Announce("Talkie, une voix grave : « Beau travail. Au fond de la boutique, la vieille porte de la réserve a été changée. Allez voir ce que vos prédécesseurs ont laissé. »");
            }
        }

        void TeleportAll(Transform[] points)
        {
            if (points == null || points.Length == 0) return; // étage sans points (ex. pas de boutique au Level 5)
            int i = 0;
            foreach (var p in PlayerNetwork.All.Values.OrderBy(p => p.OwnerClientId))
            {
                var point = points[i++ % points.Length];
                p.TeleportRpc(point.position, point.rotation);
            }
        }

        static List<Transform> Shuffled(Transform[] points)
        {
            var list = points == null ? new List<Transform>() : new List<Transform>(points);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }
}
