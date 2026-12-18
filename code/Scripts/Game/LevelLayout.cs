using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using HotelDeNuit.World;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Plan d'un étage : points d'apparition (joueurs, butin, cartes, monstres),
    /// zones (spawn, salle du piano) et construction du NavMesh au lancement.
    /// Rempli automatiquement par le menu « Hotel de Nuit > Créer le Level 1 ».
    /// </summary>
    public class LevelLayout : MonoBehaviour
    {
        /// <summary>Une pièce de l'étage, pour la carte (nom + zone).</summary>
        [System.Serializable]
        public class RoomInfo
        {
            public string name;
            public Bounds bounds;
        }

        static readonly List<LevelLayout> Layouts = new();

        /// <summary>
        /// Plan de l'étage en cours : le plan dont le numéro est le plus grand sans dépasser l'étage actuel
        /// (Level 1 = l'hôtel, Level 2 et plus = les cuisines et le restaurant).
        /// </summary>
        public static LevelLayout Instance
        {
            get
            {
                int level = GameManager.Instance != null ? GameManager.Instance.Level.Value : 1;
                LevelLayout best = null;
                foreach (var layout in Layouts)
                {
                    if (layout == null) continue;
                    if (best == null || (layout.levelNumber <= level && (best.levelNumber > level || layout.levelNumber > best.levelNumber)))
                        best = layout;
                }
                return best;
            }
        }

        /// <summary>Le plan qui porte exactement ce numéro (null s'il n'y en a pas).</summary>
        public static LevelLayout Get(int levelNumber)
        {
            foreach (var layout in Layouts)
                if (layout != null && layout.levelNumber == levelNumber) return layout;
            return null;
        }

        /// <summary>Vrai si un plan porte ce numéro d'étage dans la scène (ex. le parking, Level 6).</summary>
        public static bool Exists(int levelNumber)
        {
            foreach (var layout in Layouts)
                if (layout != null && layout.levelNumber == levelNumber) return true;
            return false;
        }

        [Tooltip("Numéro du premier étage qui utilise ce plan.")]
        public int levelNumber = 1;
        [Tooltip("Nom affiché (ex. « Les cuisines »).")]
        public string levelName = "L'hôtel";

        [Tooltip("Bouts de carte à trouver à cet étage.")]
        public int mapPiecesRequired = 3;
        [Tooltip("L'araignée du plafond arrive pendant la fouille (Level 1).")]
        public bool hasSpider;

        [Header("Électricité (coupures de courant)")]
        public bool hasPowerCuts;
        [Tooltip("Temps entre deux coupures (0 = réglage du GameManager).")]
        public Vector2 powerCutInterval;
        [Tooltip("Vrai : on rallume en levant le levier du disjoncteur (pas besoin de fusible).")]
        public bool usesBreaker;
        [Tooltip("Les lumières clignotent toutes les 3 secondes (étage hanté).")]
        public bool flickerLights;
        [Tooltip("Lumières coupées pendant une panne (les bougies restent ailleurs).")]
        public Transform poweredLights;
        [Tooltip("Endroits visibles où les fusibles apparaissent au sol.")]
        public Transform[] fusePoints;

        [Header("Carte (en haut à gauche)")]
        public RoomInfo[] rooms;
        [Tooltip("Zone du monde affichée par la carte.")]
        public Bounds mapBounds = new(new Vector3(0f, 0f, 15.5f), new Vector3(42f, 10f, 81f));

        [Header("Cachettes")]
        public World.HidingSpot[] hidingSpots;

        [Header("Coffres (cachent les bouts de carte)")]
        public World.LootContainer[] containers;

        [Header("Portes des chambres")]
        public World.HotelRoomDoor[] doors;

        [Header("Joueurs")]
        public Transform[] playerSpawnPoints;
        public Transform[] shopSpawnPoints;
        public Transform cartSpawn;

        [Header("Butin")]
        public Transform[] lootPoints;
        public Transform[] pianoRoomLootPoints;
        public Transform[] mapPiecePoints;
        [Tooltip("Un bout de carte est toujours placé dans la salle du piano (passage tentant).")]
        public Transform pianoMapPiecePoint;

        [Header("Monstres")]
        public Transform[] spiderSpawnPoints;
        public Transform[] patrolPoints;
        public Transform pianoSeat;
        [Tooltip("Level 2 : où apparaissent le Chef et le Maître d'hôtel.")]
        public Transform chefSpawn;
        public Transform butlerSpawn;
        [Tooltip("Au début de l'étage, le Chef reste dans cette zone (le restaurant) pendant un moment.")]
        public Bounds chefStartArea;
        public Transform[] chefStartPoints;

        [Header("Level 3 : statues de chevalier")]
        [Tooltip("Statues qui se réveillent (les 3 statues-cachettes sont à part).")]
        public Transform[] knightSpawnPoints;
        [Tooltip("Les statues se réveillent quand ce nombre de bouts de carte est trouvé (0 = jamais).")]
        public int knightAwakenPieces;

        [Header("Level 3 : Femme de Ménage et lingerie")]
        public Transform maidSpawn;
        [Tooltip("Chambres qu'elle nettoie une par une (point au centre + zone).")]
        public Transform[] maidRoomPoints;
        public Bounds[] maidRoomBounds;
        public Bounds laundryBounds;
        [Tooltip("Où le joueur capturé est enfermé.")]
        public Transform laundryPrisonPoint;
        [Tooltip("Où elle dépose le linge (au fond de la lingerie, dos à la porte).")]
        public Transform laundryDropPoint;
        [Tooltip("Devant la porte de la lingerie, dans le couloir.")]
        public Transform laundryDoorPoint;
        [Tooltip("Où peut apparaître la clé de la lingerie (la pièce où elle travaille).")]
        public Transform[] laundryKeyPoints;

        [Header("Lampe torche cachée")]
        [Tooltip("Une seule lampe torche apparaît à l'un de ces endroits (Level 2 : la cuisine).")]
        public Transform[] flashlightPoints;

        [Header("Level 4 : étage habité")]
        [Tooltip("Pour chaque humain : où il se tient à côté de son lit (point de marche).")]
        public Transform[] humanBedsides;
        [Tooltip("Pour chaque humain : où il est couché (position et sens du corps).")]
        public Transform[] humanBedLies;
        [Tooltip("Places à table de la salle des repas (assis, tourné vers la table).")]
        public Transform[] diningSeats;
        [Tooltip("Autres occupations : salle de réunion, lingerie...")]
        public Transform[] activitySpots;
        [Tooltip("La passe des cuisines, d'où partent les serveurs.")]
        public Transform waiterPass;
        public Transform[] guardSpawns;
        [Tooltip("Poste de surveillance (devant les écrans).")]
        public Transform guardPost;
        [Tooltip("Ronde des gardes dans le couloir.")]
        public Transform[] guardPatrolPoints;
        [Tooltip("Devant le générateur (là où un garde vient le remettre en route).")]
        public Transform generatorPoint;

        [Header("Level 6 : le parking souterrain")]
        [Tooltip("Les voitures de 1957 (boîte à gants, coffre, siège du Passager).")]
        public World.ParkedCar[] cars;
        [Tooltip("Zones de néons (3 par niveau) : une zone éteinte, c'est le territoire du Gardien.")]
        public World.NeonZone[] neonZones;
        [Tooltip("Nombre de Passagers assis dans les voitures.")]
        public int passengerCount;
        public Transform watchmanSpawn;
        public Transform crewmateSpawn;
        [Tooltip("Ronde de l'Équipier et du Gardien (allées des 3 niveaux).")]
        public Transform[] parkingPatrolPoints;
        [Header("Level 7 : la Direction")]
        [Tooltip("Les téléphones de l'étage (un par pièce) ; leur index = leur ligne au standard.")]
        public World.OfficePhone[] phones;
        [Tooltip("La Standardiste, assise au standard.")]
        public Transform operatorSeat;
        [Tooltip("Points de fouille de la Standardiste (pièces de l'étage).")]
        public Transform[] directionSearchPoints;

        [Header("Level 8 : les Ateliers et la Costumerie")]
        public World.CostumeLift lift;
        public World.SewingMachine[] sewingMachines;
        [Tooltip("Les places libres parmi les mannequins où la Costumière peut se cacher.")]
        public Transform[] seamstressSpots;
        public Transform seamstressStart;
        [Tooltip("Le Machiniste (deuxième monstre des Ateliers) : il apparaît ici et fait la ronde des trois étages.")]
        public Transform stagehandStart;

        [Tooltip("L'aile cachée derrière la toile peinte (lampes de mineur, cabinet secret).")]
        public World.MineWing wing;

        [Header("Level 9 : le Balcon et la Cabine de projection")]
        public World.CinemaProp projector;
        [Tooltip("La cabine : si personne n'y est depuis 60 s, le Projectionniste retire la bobine.")]
        public Bounds cabinBounds;
        [Tooltip("Le faisceau : de l'objectif du projecteur au centre de l'écran.")]
        public Vector3 beamStart, beamEnd;
        public Transform[] spectatorSeats;
        [Tooltip("Fauteuils vides où les Spectateurs assoient de force.")]
        public Transform[] forcedSeats;
        [Tooltip("La prison (lingerie, camion...) s'ouvre de l'extérieur sans clé.")]
        public bool prisonOpensFromOutside;
        [Tooltip("Nom de la prison dans les messages (« la lingerie », « le camion »).")]
        public string prisonName = "la lingerie";
        [Tooltip("Texte de la porte de sortie (vide = texte du Level 2).")]
        public string exitHint;

        [Header("Level 10 : le Théâtre (la capture du fantôme)")]
        [Tooltip("Centre du piège sur la scène (sous la cage du dompteur).")]
        public Transform trapCenter;
        [Tooltip("Point d'annonce du Maître de Cérémonie (fond de scène, dans la poursuite) : il y apparaît.")]
        public Transform ceremonyStart;
        [Tooltip("Ses points d'annonce (fond de scène, fosse, loges...).")]
        public Transform[] ceremonyPoints;

        [Header("Sortie de l'étage (Level 2 : escalier et porte du restaurant)")]
        [Tooltip("Si vrai, on finit l'étage par la porte de sortie (3/3 bouts de carte) au lieu du levier du spawn.")]
        public bool hasExitDoor;
        [Tooltip("Tout le monde (et le chariot) doit être dans cette zone pour sortir.")]
        public Bounds exitZone;
        [Tooltip("Le levier de départ n'est pas à l'arrivée (Level 9 : au bout opposé du couloir) : on part depuis departureZone.")]
        public bool hasDepartureZone;
        public Bounds departureZone;

        [Header("Zones")]
        public Bounds spawnZone = new(new Vector3(0f, 1.5f, -16f), new Vector3(12f, 3.2f, 12f));
        public Bounds pianoRoom = new(new Vector3(0f, 1.6f, 45f), new Vector3(24f, 3.4f, 20f));

        [Header("NavMesh (chemins des monstres)")]
        public Bounds navMeshBounds = new(new Vector3(0f, 1.6f, 22.6f), new Vector3(26f, 5f, 65.6f));
        [Tooltip("Objets ignorés par le NavMesh (plafonds...).")]
        public Transform[] navMeshIgnore;

        NavMeshDataInstance _navMesh;

        void Awake()
        {
            if (!Layouts.Contains(this)) Layouts.Add(this);
            if (hidingSpots != null)
                for (int i = 0; i < hidingSpots.Length; i++)
                    if (hidingSpots[i] != null) hidingSpots[i].Index = i;
            if (containers != null)
                for (int i = 0; i < containers.Length; i++)
                    if (containers[i] != null) containers[i].Index = i;
            if (doors != null)
                for (int i = 0; i < doors.Length; i++)
                    if (doors[i] != null) doors[i].Index = i;
            BuildNavMesh();
        }

        void OnDestroy()
        {
            Layouts.Remove(this);
            _navMesh.Remove();
        }

        Light[] _poweredLights;
        Renderer[] _bulbs;
        float[] _baseIntensities;
        bool _lightsOn = true;

        AudioSource _powerCutMusic;

        /// <summary>Musique de fond (2D) pendant une coupure, pour les joueurs qui sont dans ce plan.</summary>
        void UpdatePowerCutMusic(bool powerOn)
        {
            var local = Player.PlayerNetwork.Local;
            bool here = local != null && Instance == this;
            float target = !powerOn && here ? 0.55f : 0f;
            if (_powerCutMusic == null)
            {
                if (target <= 0f) return;
                var clip = World.ProceduralAudio.PowerCutMusic();
                if (clip == null) return;
                _powerCutMusic = gameObject.AddComponent<AudioSource>();
                _powerCutMusic.clip = clip;
                _powerCutMusic.loop = true;
                _powerCutMusic.spatialBlend = 0f;
                _powerCutMusic.volume = 0f;
            }
            _powerCutMusic.volume = Mathf.MoveTowards(_powerCutMusic.volume, target, Time.deltaTime * (target > 0f ? 0.5f : 0.3f));
            if (_powerCutMusic.volume > 0.001f && !_powerCutMusic.isPlaying) _powerCutMusic.Play();
            else if (_powerCutMusic.volume <= 0.001f && _powerCutMusic.isPlaying) _powerCutMusic.Stop();
        }

        /// <summary>Coupure de courant : les lumières (et ampoules) de ce plan s'éteignent.</summary>
        void Update()
        {
            if (!hasPowerCuts || poweredLights == null) return;
            UpdatePowerCutMusic(GameManager.Instance == null || GameManager.Instance.PowerOn.Value);
            if (_poweredLights == null)
            {
                _poweredLights = poweredLights.GetComponentsInChildren<Light>(true);
                var bulbs = new List<Renderer>();
                foreach (var r in poweredLights.GetComponentsInChildren<Renderer>(true))
                    if (LampGlow.IsBulb(r)) bulbs.Add(r);
                _bulbs = bulbs.ToArray();
                _baseIntensities = new float[_poweredLights.Length];
                for (int i = 0; i < _poweredLights.Length; i++) _baseIntensities[i] = _poweredLights[i].intensity;
            }
            var gm = GameManager.Instance;
            bool on = gm == null || gm.PowerOn.Value;
            // Étage hanté : toutes les 3 secondes, les lampes grésillent une demi-seconde
            // (chacune à sa façon), et le reste du temps leur lumière ondule à peine.
            // Au 4e bout de carte (réveil des statues), les lumières cessent de grésiller : elles restent allumées.
            bool calm = gm != null && gm.KnightsAwake.Value;
            if (calm && flickerLights && _baseIntensities != null)
            {
                for (int i = 0; i < _poweredLights.Length; i++)
                    if (_poweredLights[i] != null) _poweredLights[i].intensity = _baseIntensities[i];
                // Un grésillement a pu laisser des ampoules éteintes : on remet tout d'aplomb.
                if (on) SetBulbs(true);
            }
            if (on && flickerLights && Instance == this && !calm)
            {
                float t = Time.time % 3f;
                bool stutter = t < 0.5f;
                for (int i = 0; i < _poweredLights.Length; i++)
                {
                    var l = _poweredLights[i];
                    if (l == null) continue;
                    float n = Mathf.PerlinNoise(Time.time * (stutter ? 22f : 2.5f), i * 0.73f);
                    float factor = stutter ? (n > 0.45f ? 0.05f + (1f - t * 2f) * 0.1f : 0.55f + n * 0.5f) : 0.88f + n * 0.12f;
                    l.intensity = _baseIntensities[i] * factor;
                    l.enabled = true;
                }
                bool bulbsLit = !stutter || Mathf.PerlinNoise(Time.time * 22f, 0.5f) <= 0.45f;
                SetBulbs(bulbsLit);
                _lightsOn = true;
                return;
            }
            if (on == _lightsOn) return;
            _lightsOn = on;
            foreach (var l in _poweredLights) if (l != null) l.enabled = on;
            SetBulbs(on);
        }

        bool _bulbsLit = true;

        void SetBulbs(bool lit)
        {
            if (lit == _bulbsLit) return;
            _bulbsLit = lit;
            foreach (var r in _bulbs) LampGlow.SetLit(r, lit);
        }

        /// <summary>Zone sûre, où l'on rapporte les bouts de carte : l'arrivée, ou la salle du levier quand elle est ailleurs.</summary>
        public bool IsInSpawnZone(Vector3 position) =>
            spawnZone.Contains(position) || (hasDepartureZone && departureZone.Contains(position));

        /// <summary>Là où l'équipe (et le chariot) doit être pour partir : autour du levier.</summary>
        public bool IsInDepartureZone(Vector3 position) => (hasDepartureZone ? departureZone : spawnZone).Contains(position);

        /// <summary>Numéro de la pièce où se trouve cette position (-1 si aucune).</summary>
        public int RoomAt(Vector3 position)
        {
            if (rooms == null) return -1;
            for (int i = 0; i < rooms.Length; i++)
                if (rooms[i].bounds.Contains(position)) return i;
            return -1;
        }

        public bool IsInPianoArea(Vector3 position, float margin)
        {
            var area = pianoRoom;
            area.Expand(margin * 2f);
            return area.Contains(position);
        }

        void BuildNavMesh()
        {
            var markups = new List<NavMeshBuildMarkup>();
            if (navMeshIgnore != null)
                foreach (var t in navMeshIgnore)
                    if (t != null) markups.Add(new NavMeshBuildMarkup { root = t, ignoreFromBuild = true });

            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(navMeshBounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.4f;
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, navMeshBounds, Vector3.zero, Quaternion.identity);
            if (data != null) _navMesh = NavMesh.AddNavMeshData(data);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.4f);
            Gizmos.DrawWireCube(spawnZone.center, spawnZone.size);
            Gizmos.color = new Color(1f, 0f, 0.6f, 0.4f);
            Gizmos.DrawWireCube(pianoRoom.center, pianoRoom.size);
        }
    }
}
