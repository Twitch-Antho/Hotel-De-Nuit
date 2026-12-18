using System.Collections.Generic;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Level 9 : le Balcon et la Cabine de projection (d'après le plan de Claude Design, 09/12).
    /// - Ne jamais laisser le film s'arrêter. Une bobine dure 2 minutes ; 8 s avant la fin, deux ronds blancs
    ///   apparaissent en haut à droite de l'écran. Changer de bobine prend 10 s, près du projecteur, dans la cabine.
    /// - Les bobines neuves sont dans la chambre forte (4). La bobine qui vient de passer reste sur le bras arrière
    ///   du projecteur : il faut l'emporter vite à l'établi de rembobinage (elle redevient utilisable), sinon la
    ///   pellicule au nitrate chauffe près de la lampe et prend feu. Seul l'extincteur de la cabine l'éteint.
    /// - Film arrêté : l'écran devient blanc, la salle se rallume à moitié et les Spectateurs se lèvent et chassent
    ///   jusqu'à ce que le film reprenne. Film en marche : ils restent assis, mais chuchotent « chut » au moindre
    ///   bruit ; au troisième « chut », un Spectateur se lève et assoit le joueur de force dans un fauteuil vide.
    ///   Passer debout dans le faisceau du projecteur projette son ombre sur l'écran : ils se retournent tous.
    /// - Le Projectionniste (qu'on ne voit que dans le reflet de la vitre) retire la bobine si personne n'est resté
    ///   dans la cabine depuis 150 s (on l'entend d'abord marcher là-haut).
    /// - Dans la boîte de la bobine n° 5 : la cassette VHS du 13 novembre 1957.
    /// </summary>
    public partial class GameManager
    {
        public const int CinemaLevel = 9;

        [Header("Level 9 : le Balcon et la Cabine de projection")]
        public NetworkObject spectatorPrefab;
        public float reelDuration = 240f;
        [Tooltip("On peut changer la bobine quand il reste moins que ça.")]
        public float reelChangeWindow = 60f;
        public float reelChangeTime = 10f;
        public float rewindTime = 10f;
        [Tooltip("Une bobine usée laissée sur le bras arrière prend feu au bout de ce temps.")]
        public float nitrateIgnite = 40f;
        [Tooltip("Un feu qu'on n'éteint pas finit par brûler la bobine du projecteur : le film s'arrête.")]
        public float fireBurnOut = 30f;
        public float projectionistDelay = 150f;
        [Tooltip("Un joueur assis de force finit par se dégager seul au bout de ce temps.")]
        public float seatedReleaseTime = 20f;
        [Tooltip("Film arrêté : une vague de Spectateurs debout dure ce temps, puis ils se rassoient (en colère) jusqu'à la vague suivante.")]
        public float huntWaveDuration = 35f;
        public float huntWavePause = 45f;
        [Tooltip("Pas plus de Spectateurs debout à la fois (les plus proches des joueurs).")]
        public int maxHunters = 9;

        public readonly NetworkVariable<bool> FilmLoaded = new();
        public readonly NetworkVariable<float> FilmEnd = new();
        /// <summary>Joueur qui change la bobine (clientId + 1, 0 = personne) et fin du changement (heure serveur).</summary>
        public readonly NetworkVariable<ulong> ReelChanger = new();
        public readonly NetworkVariable<float> ChangeEnd = new();
        /// <summary>Bobines usées sur le bras arrière du projecteur, et depuis quand la plus ancienne y chauffe.</summary>
        public readonly NetworkVariable<byte> SpentReels = new();
        public readonly NetworkVariable<float> SpentAt = new();
        public readonly NetworkVariable<bool> ReelFire = new();
        public readonly NetworkVariable<float> FireAt = new();
        public readonly NetworkVariable<byte> VaultReels = new();
        /// <summary>Établi de rembobinage : 0 vide, 1 en cours, 2 bobine prête.</summary>
        public readonly NetworkVariable<byte> BenchState = new();
        public readonly NetworkVariable<float> BenchDone = new();
        /// <summary>Joueurs qui portent une bobine neuve / une bobine usée (un bit par client).</summary>
        public readonly NetworkVariable<ulong> FreshCarriers = new(), SpentCarriers = new();
        public readonly NetworkVariable<ulong> ExtinguisherHolder = new();
        public readonly NetworkVariable<bool> VhsTaken = new();
        /// <summary>Joueurs assis de force par les Spectateurs (un bit par client).</summary>
        public readonly NetworkVariable<ulong> SeatedPlayers = new();

        readonly Dictionary<ulong, int> _shush = new();
        readonly Dictionary<ulong, float> _shushCooldown = new(), _seatedAt = new();
        float _lastCabin, _cinemaTick, _fireTick;
        bool _wasRunning, _warnedReel, _warnedCabin;
        float _stopAt;
        int _waveHunters, _waveCounted = -1;

        /// <summary>Film arrêté : numéro de la vague de Spectateurs en cours (-1 = pas de vague, ils restent assis).</summary>
        public int HuntWave
        {
            get
            {
                if (FilmRunning || _stopAt <= 0f) return -1;
                float t = ServerNow - _stopAt;
                float cycle = huntWaveDuration + huntWavePause;
                return t % cycle < huntWaveDuration ? Mathf.FloorToInt(t / cycle) : -1;
            }
        }

        /// <summary>Un Spectateur demande à se lever pour cette vague : seulement les {maxHunters} premiers.</summary>
        public bool TakeHunterSlot(int wave)
        {
            if (wave != _waveCounted) { _waveCounted = wave; _waveHunters = 0; }
            if (_waveHunters >= maxHunters) return false;
            _waveHunters++;
            return true;
        }

        public bool FilmRunning => FilmLoaded.Value && ServerNow < FilmEnd.Value;
        public float FilmLeft => FilmLoaded.Value ? Mathf.Max(0f, FilmEnd.Value - ServerNow) : 0f;
        public bool CarriesReel(ulong id) => (FreshCarriers.Value & Bit(id)) != 0;
        public bool CarriesSpentReel(ulong id) => (SpentCarriers.Value & Bit(id)) != 0;
        public bool HoldsExtinguisher(ulong id) => ExtinguisherHolder.Value == id + 1;
        public bool HandsFull(ulong id) => CarriesReel(id) || CarriesSpentReel(id) || HoldsExtinguisher(id);
        public bool IsSeatedByAudience(ulong id) => (SeatedPlayers.Value & Bit(id)) != 0;

        void ResetCinema(LevelLayout layout)
        {
            bool cinema = layout.projector != null;
            FilmLoaded.Value = cinema;
            FilmEnd.Value = cinema ? ServerNow + reelDuration : 0f;
            ReelChanger.Value = 0;
            ChangeEnd.Value = 0f;
            SpentReels.Value = 0;
            SpentAt.Value = 0f;
            ReelFire.Value = false;
            FireAt.Value = 0f;
            VaultReels.Value = (byte)(cinema ? 4 : 0);
            BenchState.Value = 0;
            BenchDone.Value = 0f;
            FreshCarriers.Value = SpentCarriers.Value = 0;
            ExtinguisherHolder.Value = 0;
            VhsTaken.Value = false;
            SeatedPlayers.Value = 0;
            _shush.Clear();
            _shushCooldown.Clear();
            _seatedAt.Clear();
            _lastCabin = Time.time;
            _wasRunning = cinema;
            _warnedReel = _warnedCabin = false;
            _stopAt = 0f;
            _waveCounted = -1;
        }

        void UpdateCinema(LevelLayout layout)
        {
            if (layout.projector == null) return;
            float now = ServerNow;

            if (ReelChanger.Value != 0)
            {
                bool ok = PlayerNetwork.All.TryGetValue(ReelChanger.Value - 1, out var changer) && !changer.IsDead
                          && !IsSeatedByAudience(changer.OwnerClientId)
                          && (changer.transform.position - layout.projector.transform.position).sqrMagnitude < 3f * 3f;
                if (!ok)
                {
                    ReelChanger.Value = 0;
                    if (changer != null) changer.NotifyRpc("Changement de bobine interrompu : la bobine neuve est restée dans tes mains.");
                }
                else if (now >= ChangeEnd.Value) FinishReelChange(changer);
            }

            bool running = FilmRunning;
            if (running != _wasRunning)
            {
                _wasRunning = running;
                FilmStateRpc(running);
                if (!running) { _stopAt = now; Announce("Le film s'est arrêté ! L'écran est blanc, la salle se rallume... et les plus proches se lèvent. Cachez-vous, et rechargez une bobine."); }
                else Announce("Le film reprend. Les Spectateurs regagnent leur fauteuil.");
            }

            // La pellicule au nitrate chauffe sur le bras arrière.
            if (SpentReels.Value > 0 && !ReelFire.Value && now - SpentAt.Value > nitrateIgnite)
            {
                ReelFire.Value = true;
                FireAt.Value = now;
                Announce("La bobine usée a pris feu près de la lampe du projecteur ! L'extincteur est dans la cabine.");
            }
            if (ReelFire.Value)
            {
                _fireTick -= Time.deltaTime;
                if (_fireTick <= 0f)
                {
                    _fireTick = 1f;
                    var at = layout.projector.transform.position;
                    NoiseSystem.Emit(new NoiseEvent(at, 0.55f, NetworkManager.ServerClientId, NoiseKind.Chute));
                    foreach (var p in PlayerNetwork.All.Values)
                        if (!p.IsDead && (p.transform.position - at).sqrMagnitude < 2.2f * 2.2f) p.TakeDamage(6, "une bobine en feu", at);
                }
                if (now - FireAt.Value > fireBurnOut)
                {
                    ReelFire.Value = false;
                    SpentReels.Value = 0;
                    FilmLoaded.Value = false;
                    Announce("Le feu a dévoré la bobine du projecteur. Le film est coupé : rechargez une bobine !");
                }
            }

            if (BenchState.Value == 1 && now >= BenchDone.Value) BenchState.Value = 2;

            // Le Projectionniste : personne dans la cabine depuis 60 s, il retire la bobine.
            bool inCabin = false;
            foreach (var p in PlayerNetwork.All.Values)
                if (!p.IsDead && layout.cabinBounds.Contains(p.transform.position + Vector3.up)) { inCabin = true; break; }
            if (running && !_warnedReel && FilmLeft < reelChangeWindow)
            {
                _warnedReel = true;
                Announce($"La bobine touche à sa fin ({Mathf.CeilToInt(FilmLeft)} s) : apportez une bobine neuve de la chambre forte au projecteur.");
            }
            if (FilmLeft > reelChangeWindow) _warnedReel = false;
            if (inCabin || !running) { _lastCabin = Time.time; _warnedCabin = false; }
            else if (!_warnedCabin && Time.time - _lastCabin > projectionistDelay - 30f)
            {
                _warnedCabin = true;
                Announce("Des pas, là-haut, dans la cabine vide... Quelqu'un devrait aller voir le projecteur.");
            }
            else if (Time.time - _lastCabin > projectionistDelay)
            {
                _lastCabin = Time.time;
                _warnedCabin = false;
                FilmLoaded.Value = false;
                AddSpentReel();
                ProjectionistRpc();
                Announce("Dans la cabine vide, quelqu'un a retiré la bobine du projecteur. Il ne fallait pas laisser la cabine seule.");
            }

            _cinemaTick -= Time.deltaTime;
            if (_cinemaTick > 0f) return;
            _cinemaTick = 0.25f;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead) continue;
                ulong id = p.OwnerClientId;
                if (IsSeatedByAudience(id))
                {
                    if (_seatedAt.TryGetValue(id, out var at) && Time.time - at > seatedReleaseTime)
                    {
                        Unseat(p, null);
                        p.NotifyRpc("Tu as fini par te dégager du fauteuil.");
                    }
                    continue;
                }
                // Debout dans le faisceau : son ombre passe sur l'écran.
                if (running && !p.IsHidden && InBeam(layout, p)) ShadowOnScreen(p);
            }
        }

        static bool InBeam(LevelLayout layout, PlayerNetwork p)
        {
            var head = p.transform.position + Vector3.up * (p.Crouched.Value ? 0.95f : 1.7f);
            var a = layout.beamStart;
            var b = layout.beamEnd;
            var ab = b - a;
            float t = Vector3.Dot(head - a, ab) / ab.sqrMagnitude;
            if (t < 0.03f || t > 1f) return false;
            float radius = Mathf.Lerp(0.2f, 4f, t);
            return (a + ab * t - head).sqrMagnitude < radius * radius;
        }

        void ShadowOnScreen(PlayerNetwork p)
        {
            if (_shushCooldown.TryGetValue(p.OwnerClientId, out var until) && Time.time < until) return;
            Monsters.SpectatorMonster.AllTurnTo(p.transform.position + Vector3.up * 1.5f);
            p.NotifyRpc("Ton ombre passe sur l'écran : tout le balcon se retourne vers toi.");
            Shush(p, true);
        }

        /// <summary>Un Spectateur assis a entendu ce joueur : « chut ». Au troisième, un Spectateur se lève.</summary>
        public void Shush(PlayerNetwork p, bool force = false)
        {
            if (!IsServer || p == null || p.IsDead || IsSeatedByAudience(p.OwnerClientId)) return;
            ulong id = p.OwnerClientId;
            if (!force && _shushCooldown.TryGetValue(id, out var until) && Time.time < until) return;
            // Les « chut » s'oublient : 30 s de silence et le compteur repart à zéro.
            if (_shushCooldown.TryGetValue(id, out var last) && Time.time - last > 30f) _shush[id] = 0;
            _shushCooldown[id] = Time.time + 4f;
            _shush.TryGetValue(id, out int n);
            n++;
            ShushRpc(p.transform.position + Vector3.up * 1.4f);
            if (n >= 3)
            {
                _shush[id] = 0;
                p.NotifyRpc("« Chut ! » (3/3) Un Spectateur se lève et vient vers toi...");
                Monsters.SpectatorMonster.SendUsher(p);
                return;
            }
            _shush[id] = n;
            p.NotifyRpc($"« Chut ! » ({n}/3)");
        }

        [Rpc(SendTo.Everyone)]
        void ShushRpc(Vector3 near) => AudioSource.PlayClipAtPoint(CinemaSounds.Shush(), near, 0.8f);

        [Rpc(SendTo.Everyone)]
        void FilmStateRpc(bool running) => CinemaVisuals.Instance?.FilmChanged(running);

        [Rpc(SendTo.Everyone)]
        void ProjectionistRpc() => CinemaVisuals.Instance?.ProjectionistActed();

        void AddSpentReel()
        {
            if (SpentReels.Value == 0) SpentAt.Value = ServerNow;
            SpentReels.Value = (byte)Mathf.Min(3, SpentReels.Value + 1);
        }

        // ------------------------------------------------------------------
        // Bobines
        // ------------------------------------------------------------------

        bool CinemaSender(RpcParams rpcParams, out PlayerNetwork player)
        {
            player = null;
            return Phase.Value == GamePhase.Exploration && LevelLayout.Instance != null && LevelLayout.Instance.projector != null
                   && PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out player) && !player.IsDead
                   && !IsSeatedByAudience(player.OwnerClientId);
        }

        [Rpc(SendTo.Server)]
        public void TakeVaultReelRpc(RpcParams rpcParams = default)
        {
            if (!CinemaSender(rpcParams, out var p) || HandsFull(p.OwnerClientId) || VaultReels.Value == 0) return;
            VaultReels.Value--;
            FreshCarriers.Value |= Bit(p.OwnerClientId);
            p.NotifyRpc($"Bobine neuve en main ({VaultReels.Value} restante(s) dans la chambre forte). File à la cabine !");
        }

        [Rpc(SendTo.Server)]
        public void StartReelChangeRpc(RpcParams rpcParams = default)
        {
            if (!CinemaSender(rpcParams, out var p) || !CarriesReel(p.OwnerClientId) || ReelChanger.Value != 0 || ReelFire.Value) return;
            if (FilmRunning && FilmLeft > reelChangeWindow)
            {
                p.NotifyRpc($"La bobine en cours a encore {Mathf.CeilToInt(FilmLeft)} s. Reviens quand il restera moins de {Mathf.CeilToInt(reelChangeWindow)} s (les ronds blancs à l'écran).");
                return;
            }
            ReelChanger.Value = p.OwnerClientId + 1;
            ChangeEnd.Value = ServerNow + reelChangeTime;
            ReelClatterRpc(LevelLayout.Instance.projector.transform.position);
            p.NotifyRpc("Tu enfiles la pellicule dans le couloir du projecteur... (10 s, reste près de lui)");
        }

        void FinishReelChange(PlayerNetwork p)
        {
            ReelChanger.Value = 0;
            FreshCarriers.Value &= ~Bit(p.OwnerClientId);
            if (FilmLoaded.Value) AddSpentReel();
            FilmLoaded.Value = true;
            FilmEnd.Value = ServerNow + reelDuration;
            p.NotifyRpc("Bobine en place : le film continue. Emporte vite la bobine usée à l'établi de rembobinage.");
        }

        [Rpc(SendTo.Everyone)]
        void ReelClatterRpc(Vector3 at) => AudioSource.PlayClipAtPoint(CinemaSounds.Clatter(), at, 0.8f);

        [Rpc(SendTo.Server)]
        public void TakeSpentReelRpc(RpcParams rpcParams = default)
        {
            if (!CinemaSender(rpcParams, out var p) || HandsFull(p.OwnerClientId) || SpentReels.Value == 0 || ReelFire.Value) return;
            SpentReels.Value--;
            SpentAt.Value = ServerNow; // la suivante (s'il y en a une) recommence à chauffer
            SpentCarriers.Value |= Bit(p.OwnerClientId);
            p.NotifyRpc("Bobine usée en main : elle est encore chaude. À l'établi de rembobinage !");
        }

        [Rpc(SendTo.Server)]
        public void UseRewindBenchRpc(RpcParams rpcParams = default)
        {
            if (!CinemaSender(rpcParams, out var p)) return;
            ulong id = p.OwnerClientId;
            if (BenchState.Value == 0 && CarriesSpentReel(id))
            {
                SpentCarriers.Value &= ~Bit(id);
                BenchState.Value = 1;
                BenchDone.Value = ServerNow + rewindTime;
                p.NotifyRpc("La manivelle tourne : la bobine sera prête dans 10 s.");
            }
            else if (BenchState.Value == 2 && !HandsFull(id))
            {
                BenchState.Value = 0;
                FreshCarriers.Value |= Bit(id);
                p.NotifyRpc("Bobine rembobinée en main : elle peut repasser dans le projecteur.");
            }
        }

        [Rpc(SendTo.Server)]
        public void ToggleExtinguisherRpc(RpcParams rpcParams = default)
        {
            if (!CinemaSender(rpcParams, out var p)) return;
            ulong id = p.OwnerClientId;
            if (HoldsExtinguisher(id)) { ExtinguisherHolder.Value = 0; return; }
            if (ExtinguisherHolder.Value != 0 || HandsFull(id)) return;
            ExtinguisherHolder.Value = id + 1;
            p.NotifyRpc("Extincteur en main (à eau, 1956). Reviens le poser sur son crochet quand tu as fini.");
        }

        [Rpc(SendTo.Server)]
        public void ExtinguishReelRpc(RpcParams rpcParams = default)
        {
            if (!CinemaSender(rpcParams, out var p) || !ReelFire.Value || !HoldsExtinguisher(p.OwnerClientId)) return;
            ReelFire.Value = false;
            SpentReels.Value = 0; // la bobine brûlée est perdue
            HissRpc(LevelLayout.Instance.projector.transform.position);
            Announce($"{p.DisplayName} a éteint la bobine en feu. Elle est perdue, mais le projecteur tourne encore.");
        }

        [Rpc(SendTo.Everyone)]
        void HissRpc(Vector3 at) => AudioSource.PlayClipAtPoint(CinemaSounds.Hiss(), at, 1f);

        [Rpc(SendTo.Server)]
        public void TakeVhsRpc(RpcParams rpcParams = default)
        {
            if (!CinemaSender(rpcParams, out var p) || VhsTaken.Value) return;
            VhsTaken.Value = true;
            p.Inventory.MapPieces.Value++;
            Announce($"{p.DisplayName} a ouvert la boîte n° 5 : une cassette VHS « 13/11/57 »... et un bout de carte.");
        }

        // ------------------------------------------------------------------
        // Assis de force
        // ------------------------------------------------------------------

        /// <summary>Un Spectateur assoit un joueur de force dans un fauteuil vide (serveur).</summary>
        public void SeatByForce(PlayerNetwork p)
        {
            var layout = LevelLayout.Instance;
            if (!IsServer || p == null || p.IsDead || IsSeatedByAudience(p.OwnerClientId) || layout == null || layout.forcedSeats == null) return;
            Transform seat = null;
            float best = float.MaxValue;
            foreach (var s in layout.forcedSeats)
            {
                if (s == null) continue;
                bool taken = false;
                foreach (var o in PlayerNetwork.All.Values)
                    if (IsSeatedByAudience(o.OwnerClientId) && (o.transform.position - s.position).sqrMagnitude < 0.5f) taken = true;
                if (taken) continue;
                float d = (s.position - p.transform.position).sqrMagnitude;
                if (d < best) { best = d; seat = s; }
            }
            if (seat == null) return;
            ulong id = p.OwnerClientId;
            // Ce qu'il portait tombe : une bobine neuve retourne en chambre forte, une usée est perdue.
            if (CarriesReel(id)) { FreshCarriers.Value &= ~Bit(id); VaultReels.Value++; }
            SpentCarriers.Value &= ~Bit(id);
            if (HoldsExtinguisher(id)) ExtinguisherHolder.Value = 0;
            if (ReelChanger.Value == id + 1) ReelChanger.Value = 0;
            SeatedPlayers.Value |= Bit(id);
            _seatedAt[id] = Time.time;
            p.TeleportRpc(seat.position, seat.rotation);
            Announce($"{p.DisplayName} a été assis de force au balcon. Un coéquipier peut le relever (E).");
        }

        void Unseat(PlayerNetwork p, PlayerNetwork by)
        {
            SeatedPlayers.Value &= ~Bit(p.OwnerClientId);
            _seatedAt.Remove(p.OwnerClientId);
            _shush[p.OwnerClientId] = 0;
            if (by != null) Announce($"{by.DisplayName} a relevé {p.DisplayName}. Accroupissez-vous !");
        }

        [Rpc(SendTo.Server)]
        public void RaiseSeatedRpc(ulong target, RpcParams rpcParams = default)
        {
            if (!CinemaSender(rpcParams, out var p) || target == p.OwnerClientId) return;
            if (!PlayerNetwork.All.TryGetValue(target, out var seated) || !IsSeatedByAudience(target)) return;
            if ((seated.transform.position - p.transform.position).sqrMagnitude > 3f * 3f) return;
            Unseat(seated, p);
        }

        void SpawnCinemaMonsters(LevelLayout layout)
        {
            if (spectatorPrefab == null || layout.spectatorSeats == null) return;
            for (int i = 0; i < layout.spectatorSeats.Length; i++)
            {
                var seat = layout.spectatorSeats[i];
                if (seat == null) continue;
                var no = Instantiate(spectatorPrefab, seat.position, seat.rotation);
                no.GetComponent<Monsters.SpectatorMonster>().Init(i, seat);
                no.Spawn(true);
                _floorObjects.Add(no);
            }
        }
    }
}
