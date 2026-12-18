using System.Linq;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Level 7 : la Direction du Minuit Palace (bureaux, standard téléphonique, archives, bureau du directeur).
    /// - Les téléphones de l'étage sonnent au hasard. Un téléphone qui sonne 4 fois attire la Standardiste.
    ///   Décrocher le fait taire, mais elle entend ta respiration et sait où tu es.
    /// - Au standard : débrancher la ligne d'une pièce (son téléphone ne sonne plus), ou faire sonner le poste
    ///   le plus éloigné de l'équipe pour l'envoyer là-bas.
    /// - Les 4 pages du registre du 13 novembre (archives) donnent le code du bureau du directeur, composé au cadran
    ///   de sa porte. Dans son coffre-fort : les plans du théâtre (1956) et un bout de carte.
    /// </summary>
    public partial class GameManager
    {
        public const int DirectionLevel = 7;
        /// <summary>Dernier étage construit (choix de l'étage de départ pendant le développement).</summary>
        public const int LastLevel = TheatreLevel;

        [Header("Level 7 : la Direction")]
        public NetworkObject operatorPrefab;
        [Tooltip("Temps entre deux téléphones qui se mettent à sonner.")]
        public Vector2 phoneRingInterval = new(14f, 26f);
        [Tooltip("Temps entre deux sonneries d'un même téléphone.")]
        public float ringPeriod = 3f;
        [Tooltip("Au bout de ce nombre de sonneries, la Standardiste vient voir qui ne répond pas.")]
        public int ringsBeforeSummon = 4;
        [Tooltip("Appel lancé depuis le standard : elle fouille autour du poste pendant ce temps.")]
        public float lureDuration = 20f;
        public float switchboardCallCooldown = 35f;
        [Tooltip("Lignes débranchables en même temps au standard (sinon on coupait tout et elle ne bougeait plus).")]
        public int maxCutLines = 3;
        [Tooltip("Entre deux sonneries, elle fait sa tournée dans les murs : temps entre deux tournées.")]
        public Vector2 tourInterval = new(35f, 55f);

        /// <summary>Téléphone qui sonne (index dans le plan), -1 = aucun.</summary>
        public readonly NetworkVariable<int> RingingPhone = new(-1);
        /// <summary>Nombre de sonneries du téléphone qui sonne (les clients jouent une sonnerie à chaque changement).</summary>
        public readonly NetworkVariable<byte> Rings = new();
        /// <summary>Lignes débranchées au standard (un bit par téléphone).</summary>
        public readonly NetworkVariable<int> CutLines = new();
        /// <summary>Pages du registre du 13 novembre trouvées (3 bits).</summary>
        public readonly NetworkVariable<int> RegisterPages = new();
        /// <summary>Chiffres du code entendus au téléphone (bit = position), en plus de ceux des pages.</summary>
        public readonly NetworkVariable<int> HeardDigits = new();
        /// <summary>Code à 4 chiffres du bureau du directeur (tiré à chaque fouille).</summary>
        public readonly NetworkVariable<int> DirectorCode = new(1957);
        public readonly NetworkVariable<bool> DirectorDoorOpen = new();
        /// <summary>Heure (serveur) où l'appel du standard sera de nouveau possible.</summary>
        public readonly NetworkVariable<float> SwitchboardReadyAt = new();

        float _ringTimer = -1f, _ringTick, _tourTimer;
        bool _lureRing;

        /// <summary>Chiffres connus du code : « 4 _ _ 1 ».</summary>
        public string KnownCode()
        {
            string code = DirectorCode.Value.ToString("0000");
            int pages = RegisterPages.Value | HeardDigits.Value;
            char D(int i) => code[i];
            // Une page par chiffre (4 pages, 4 chiffres) : c'est plus clair qu'une page qui en donnait deux.
            string S(int i) => (pages & (1 << i)) != 0 ? D(i).ToString() : "_";
            return $"{S(0)} {S(1)} {S(2)} {S(3)}";
        }

        static string OrdinalDigit(int i) => i switch { 0 => "premier", 1 => "deuxième", 2 => "troisième", _ => "dernier" };

        public bool AllRegisterPages => ((RegisterPages.Value | HeardDigits.Value) & 15) == 15;

        int CountCut()
        {
            int n = 0;
            for (int v = CutLines.Value; v != 0; v &= v - 1) n++;
            return n;
        }

        public bool LineCut(int phone) => phone >= 0 && phone < 31 && (CutLines.Value & (1 << phone)) != 0;

        void ResetDirection(LevelLayout layout)
        {
            RingingPhone.Value = -1;
            Rings.Value = 0;
            CutLines.Value = 0;
            RegisterPages.Value = 0;
            HeardDigits.Value = 0;
            DirectorDoorOpen.Value = false;
            SwitchboardReadyAt.Value = 0f;
            DirectorCode.Value = Random.Range(1000, 10000);
            _lureRing = false;
            _ringTimer = layout.phones != null && layout.phones.Length > 0 ? Random.Range(14f, 24f) : -1f;
            _tourTimer = Random.Range(tourInterval.x, tourInterval.y) + 20f;
        }

        /// <summary>Les téléphones sonnent au hasard ; au bout de 4 sonneries, la Standardiste vient voir.</summary>
        void UpdateDirection(LevelLayout layout)
        {
            var phones = layout.phones;
            if (_ringTimer < 0f || phones == null || phones.Length == 0) return;
            int ringing = RingingPhone.Value;
            UpdateTour(phones, ringing);
            if (ringing < 0)
            {
                _ringTimer -= Time.deltaTime;
                if (_ringTimer > 0f) return;
                int pick = PickPhoneToRing(phones);
                if (pick < 0) { _ringTimer = 5f; return; }
                StartRinging(pick, 0, false);
                return;
            }
            // Ligne débranchée pendant qu'il sonnait : il se tait.
            if (LineCut(ringing)) { StopRinging(); return; }
            _ringTick -= Time.deltaTime;
            if (_ringTick > 0f) return;
            _ringTick = ringPeriod;
            Rings.Value = (byte)Mathf.Min(255, Rings.Value + 1);
            if (Rings.Value < ringsBeforeSummon) return;
            // Personne n'a répondu : elle vient voir.
            bool lure = _lureRing;
            StopRinging();
            Monsters.SwitchboardOperatorMonster.Instance?.Summon(ringing, null, lure ? lureDuration : 0f);
        }

        /// <summary>
        /// Elle ne reste pas assise à attendre : de temps en temps, elle part dans les murs et ressort près d'un joueur
        /// (même si la ligne de la pièce est débranchée : ses fils, eux, passent partout).
        /// </summary>
        void UpdateTour(OfficePhone[] phones, int ringing)
        {
            var op = Monsters.SwitchboardOperatorMonster.Instance;
            if (op == null || ringing >= 0 || op.State.Value != Monsters.OperatorState.Standard) return;
            _tourTimer -= Time.deltaTime;
            if (_tourTimer > 0f) return;
            _tourTimer = Random.Range(tourInterval.x, tourInterval.y);
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).ToList();
            if (alive.Count == 0) return;
            var who = alive[Random.Range(0, alive.Count)].transform.position;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < phones.Length; i++)
            {
                if (phones[i] == null) continue;
                float d = (phones[i].transform.position - who).sqrMagnitude * Random.Range(1f, 1.6f);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best >= 0) op.Summon(best, null, 0f);
        }

        void StartRinging(int phone, int alreadyRang, bool lure)
        {
            RingingPhone.Value = phone;
            Rings.Value = (byte)alreadyRang;
            _ringTick = 0.2f;
            _lureRing = lure;
        }

        void StopRinging()
        {
            RingingPhone.Value = -1;
            _lureRing = false;
            _ringTimer = Random.Range(phoneRingInterval.x, phoneRingInterval.y);
        }

        /// <summary>Un téléphone branché ; de préférence près d'un joueur (c'est là que ça fait peur).</summary>
        int PickPhoneToRing(OfficePhone[] phones)
        {
            var connected = Enumerable.Range(0, phones.Length).Where(i => phones[i] != null && !LineCut(i)).ToList();
            if (connected.Count == 0) return -1;
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).ToList();
            var near = connected.Where(i => alive.Any(p => (p.transform.position - phones[i].transform.position).sqrMagnitude < 12f * 12f)).ToList();
            var from = near.Count > 0 && Random.value < 0.6f ? near : connected;
            return from[Random.Range(0, from.Count)];
        }

        /// <summary>Décrocher un téléphone qui sonne : il se tait, mais elle entend la respiration de celui qui a décroché.</summary>
        [Rpc(SendTo.Server)]
        public void AnswerPhoneRpc(int phone, RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Exploration || RingingPhone.Value != phone) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            StopRinging();
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.1f, player.OwnerClientId, NoiseKind.Chute));
            // Ce qu'on gagne à décrocher : une voix chuchote un chiffre du code du directeur qu'on n'a pas encore.
            int known = RegisterPages.Value | HeardDigits.Value;
            var missing = Enumerable.Range(0, 4).Where(i => (known & (1 << i)) == 0).ToList();
            if (missing.Count > 0 && !DirectorDoorOpen.Value)
            {
                int digit = missing[Random.Range(0, missing.Count)];
                HeardDigits.Value |= 1 << digit;
                char value = DirectorCode.Value.ToString("0000")[digit];
                Announce($"{player.DisplayName} a décroché. Une voix chuchote : « le {OrdinalDigit(digit)} chiffre, c'est {value} ». Code : {KnownCode()}");
                player.NotifyRpc("... puis une respiration, et un déclic. Elle sait où tu es.");
            }
            else player.NotifyRpc("Au bout du fil, une respiration... et un déclic. Elle sait où tu es.");
            Monsters.SwitchboardOperatorMonster.Instance?.Summon(phone, player, 0f);
        }

        /// <summary>Standard : débrancher (ou rebrancher) la ligne d'une pièce.</summary>
        [Rpc(SendTo.Server)]
        public void ToggleLineRpc(int phone, RpcParams rpcParams = default)
        {
            var phones = LevelLayout.Instance.phones;
            if (Phase.Value != GamePhase.Exploration || phones == null || phone < 0 || phone >= phones.Length || phone > 30) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (!LineCut(phone) && System.Math.Min(31, phones.Length) > 0 && CountCut() >= maxCutLines)
            {
                player.NotifyRpc($"Plus de fiche libre : {maxCutLines} lignes au plus débranchées en même temps.");
                return;
            }
            CutLines.Value ^= 1 << phone;
            if (RingingPhone.Value == phone && LineCut(phone)) StopRinging();
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.12f, player.OwnerClientId, NoiseKind.Chute));
            player.NotifyRpc(LineCut(phone)
                ? $"Ligne « {phones[phone].roomName} » débranchée : ce téléphone ne sonnera plus."
                : $"Ligne « {phones[phone].roomName} » rebranchée.");
        }

        /// <summary>Standard : faire sonner le poste le plus éloigné de l'équipe (elle y va fouiller 20 s).</summary>
        [Rpc(SendTo.Server)]
        public void SwitchboardCallRpc(RpcParams rpcParams = default)
        {
            var phones = LevelLayout.Instance.phones;
            if (Phase.Value != GamePhase.Exploration || phones == null || phones.Length == 0) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (NetworkManager.ServerTime.TimeAsFloat < SwitchboardReadyAt.Value) return;
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).Select(p => p.transform.position).ToList();
            int best = -1;
            float bestD = -1f;
            for (int i = 0; i < phones.Length; i++)
            {
                if (phones[i] == null || LineCut(i)) continue;
                float d = alive.Count == 0 ? 0f : alive.Min(p => (p - phones[i].transform.position).sqrMagnitude);
                if (d > bestD) { bestD = d; best = i; }
            }
            if (best < 0)
            {
                player.NotifyRpc("Toutes les lignes sont débranchées.");
                return;
            }
            SwitchboardReadyAt.Value = NetworkManager.ServerTime.TimeAsFloat + switchboardCallCooldown;
            // Deux sonneries, puis elle y va.
            StartRinging(best, Mathf.Max(0, ringsBeforeSummon - 2), true);
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.15f, player.OwnerClientId, NoiseKind.Chute));
            player.NotifyRpc($"Fiche branchée : le téléphone « {phones[best].roomName} » sonne, loin d'ici.");
        }

        /// <summary>Une page du registre du 13 novembre (archives) : une partie du code du bureau du directeur.</summary>
        [Rpc(SendTo.Server)]
        public void TakeRegisterPageRpc(int page, RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Exploration || page < 0 || page > 3 || (RegisterPages.Value & (1 << page)) != 0) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            RegisterPages.Value |= 1 << page;
            int count = 0;
            for (int i = 0; i < 4; i++) if ((RegisterPages.Value & (1 << i)) != 0) count++;
            Announce($"{player.DisplayName} a trouvé une page du registre du 13 novembre ({count}/4). Code du bureau du directeur : {KnownCode()}");
        }

        /// <summary>Le cadran à côté de la porte du directeur : avec les 4 pages, on compose le code.</summary>
        [Rpc(SendTo.Server)]
        public void DialDirectorCodeRpc(RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Exploration || DirectorDoorOpen.Value) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (!AllRegisterPages)
            {
                player.NotifyRpc($"Il manque des chiffres ({KnownCode()}) : les pages du registre sont aux archives.");
                return;
            }
            DirectorDoorOpen.Value = true;
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.3f, player.OwnerClientId, NoiseKind.Chute));
            Announce($"{player.DisplayName} a composé {DirectorCode.Value:0000} : la porte du bureau du directeur s'ouvre.");
        }

        /// <summary>Coup d'épée dans ses fils : la ligne de la pièce la plus proche est coupée.</summary>
        public void CutNearestLine(Vector3 position)
        {
            var phones = LevelLayout.Instance.phones;
            if (!IsServer || phones == null || phones.Length == 0) return;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < phones.Length && i < 31; i++)
            {
                if (phones[i] == null) continue;
                float d = (phones[i].transform.position - position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0 || LineCut(best)) return;
            CutLines.Value |= 1 << best;
            if (RingingPhone.Value == best) StopRinging();
            Announce($"Un fil tranché : la ligne « {phones[best].roomName} » est coupée.");
        }

        void SpawnDirectionMonsters(LevelLayout layout)
        {
            if (layout.operatorSeat != null && operatorPrefab != null)
                SpawnMonster(operatorPrefab, layout.operatorSeat.position, layout.operatorSeat.rotation);
        }
    }
}
