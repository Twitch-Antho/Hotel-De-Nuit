using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Le Cinquième Déménageur (serveur) : au plus une apparition par partie, 1 partie sur 3 dans les Levels 1 à 5,
    /// sinon 1 partie sur 6 dans les Levels 7 à 10. Il se place sous une lampe, hors du champ de vision de tous,
    /// et l'apparition ne compte que si quelqu'un l'a vraiment vu.
    /// </summary>
    public partial class GameManager
    {
        [Header("Le Cinquième Déménageur")]
        public FifthMover fifthPrefab;
        [Tooltip("Temps de fouille avant qu'il puisse apparaître.")]
        public Vector2 fifthDelay = new(60f, 170f);

        /// <summary>Étage où il apparaîtra dans cette partie (0 : jamais, ou déjà vu).</summary>
        public int FifthLevel { get; set; }
        /// <summary>Son exemplaire sur cet ordinateur (null : il n'est pas là).</summary>
        public FifthMover Fifth { get; private set; }

        const float FifthImitationDistance = 30f;
        float _fifthTimer, _fifthLit, _fifthAge, _fifthSeenAt, _fifthWaveAt;
        bool _fifthSeen, _fifthLeaving, _fifthWaving, _fifthBusy;
        HotelRoomDoor _fifthDoor;
        Light[] _fifthLights;
        Coroutine _fifthExit;
        int _fifthDoorOpened = -1;

        static int RollFifth() => Random.value < 1f / 3f ? Random.Range(1, 6) : Random.value < 1f / 6f ? Random.Range(7, 11) : 0;

        /// <summary>Début d'étage : il n'est plus là, et on prépare l'heure de sa venue.</summary>
        void ResetFifth()
        {
            if (_fifthExit != null) StopCoroutine(_fifthExit);
            _fifthExit = null;
            _fifthDoorOpened = -1;
            if (Fifth != null) FifthGoneRpc();
            _fifthTimer = Random.Range(fifthDelay.x, fifthDelay.y);
            _fifthLights = null;
        }

        /// <summary>Tests : il viendra à cet étage, dans « delay » secondes.</summary>
        public void DebugFifth(float delay) { FifthLevel = Level.Value; _fifthTimer = delay; }

        void UpdateFifth(LevelLayout layout)
        {
            if (Fifth != null) { DriveFifth(layout); return; }
            if (FifthLevel != Level.Value || Level.Value == ParkingLevel || fifthPrefab == null || _departing) return;
            _fifthTimer -= Time.deltaTime;
            if (_fifthTimer > 0f) return;
            _fifthTimer = 0.5f;

            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).ToList();
            if (alive.Count == 0) return;
            var watched = alive[Random.Range(0, alive.Count)];
            if (watched.IsHidden || layout.IsInSpawnZone(watched.transform.position)) return;
            if (!FindFifthSpot(layout, watched, alive, out var spot, out var door)) return;
            // La couleur d'un joueur qui est loin d'ici ; seul, on se voit soi-même.
            var model = alive.Count == 1 ? watched
                : alive.FirstOrDefault(p => p != watched && Vector3.Distance(p.transform.position, spot) > FifthImitationDistance);
            if (model == null) return;

            _fifthDoor = door;
            _fifthSeen = _fifthLeaving = _fifthWaving = _fifthBusy = false;
            _fifthLit = _fifthAge = 0f;
            var to = watched.transform.position - spot;
            to.y = 0f;
            FifthAppearRpc(spot, Quaternion.LookRotation(to), model.ColorIndex.Value, watched.OwnerClientId);
        }

        void DriveFifth(LevelLayout layout)
        {
            var body = Fifth.transform.position;
            _fifthAge += Time.deltaTime;
            float nearest = float.MaxValue;
            int watching = 0;
            bool lit = false;
            PlayerNetwork closest = null;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead) continue;
                float d = Vector3.Distance(p.transform.position, body);
                if (d < nearest) { nearest = d; closest = p; }
                float angle = AngleToFifth(p, body);
                if (angle > 45f || !Vision.CanSee(body + Vector3.up * 1.6f, Vector3.forward, p, 45f, 180f)) continue;
                watching++;
                if (p.FlashlightOn.Value && angle < 14f && d < 25f) lit = true;
            }

            if (!_fifthSeen)
            {
                if (watching > 0)
                {
                    _fifthSeen = true;
                    FifthLevel = 0; // une seule fois par partie
                    _fifthSeenAt = _fifthAge;
                    _fifthWaveAt = _fifthAge + Random.Range(2f, 4f);
                }
                else if (_fifthAge > 40f || nearest > 28f || nearest < 5f) { FifthGoneRpc(); _fifthTimer = 8f; return; }
                else return;
            }
            if (_fifthBusy) return; // il passe la porte

            if (lit) _fifthLit += Time.deltaTime;
            if (!_fifthLeaving)
            {
                // Éclairé, il fait signe tout de suite.
                if (!_fifthWaving && (_fifthAge > _fifthWaveAt || _fifthLit > 0.6f)) { _fifthWaving = true; FifthWaveRpc(); }
                if (nearest < 8f || _fifthLit > 2f || watching > 1 && _fifthAge - _fifthSeenAt > 1.5f || _fifthAge - _fifthSeenAt > 14f) LeaveFifth(closest);
                return;
            }
            // Pas de porte : il recule dans le noir et s'efface dès que personne ne le regarde.
            if (watching == 0 || nearest < 2.5f) { FifthGoneRpc(); return; }
            if (Fifth.Arrived && nearest < 7f) LeaveFifth(closest);
        }

        static float AngleToFifth(PlayerNetwork p, Vector3 body)
        {
            var eye = p.cameraRoot != null ? p.cameraRoot : p.transform;
            return Vector3.Angle(eye.forward, body + Vector3.up * 1.3f - eye.position);
        }

        void LeaveFifth(PlayerNetwork closest)
        {
            var from = Fifth.transform.position;
            _fifthLeaving = true;
            if (_fifthDoor != null && !OpenDoors.Contains(_fifthDoor.Index))
            {
                FifthDoorPoints(_fifthDoor, from.y, out var front, out var inside);
                _fifthBusy = true;
                FifthLeaveRpc(front, true, inside);
                _fifthExit = StartCoroutine(FifthThroughDoor(_fifthDoor.Index, FifthMover.TimeToDoor(from, front)));
                return;
            }
            _fifthDoor = null;
            // Le plus loin possible du joueur, en ligne droite.
            var away = closest != null ? from - closest.transform.position : -Fifth.transform.forward;
            away.y = 0f;
            away.Normalize();
            var goal = from;
            float best = 0f;
            for (int i = -4; i <= 4; i++)
            {
                var dir = Quaternion.Euler(0f, i * 22f, 0f) * away;
                NavMesh.Raycast(from, from + dir * 7f, out var hit, NavMesh.AllAreas);
                float reach = Vector3.Distance(from, hit.position) * (1f - Mathf.Abs(i) * 0.08f);
                if (float.IsInfinity(reach) || reach <= best) continue;
                best = reach;
                goal = hit.position;
            }
            FifthLeaveRpc(goal, false, goal);
        }

        IEnumerator FifthThroughDoor(int door, float delay)
        {
            yield return new WaitForSeconds(delay);
            // Un joueur l'a ouverte entre-temps : il passe quand même, et elle se referme derrière lui.
            if (!OpenDoors.Contains(door)) OpenDoors.Add(door);
            _fifthDoorOpened = door;
            yield return new WaitForSeconds(FifthMover.VanishTime + 0.1f);
            if (_fifthDoorOpened == door && OpenDoors.Contains(door)) OpenDoors.Remove(door);
            _fifthDoorOpened = -1;
            FifthGoneRpc();
            _fifthExit = null;
        }

        /// <summary>Devant la porte (côté couloir) et derrière elle (dans la pièce).</summary>
        static void FifthDoorPoints(HotelRoomDoor door, float y, out Vector3 front, out Vector3 inside)
        {
            var center = door.Center;
            var along = center - door.transform.position;
            along.y = 0f;
            // Le battant s'ouvre vers l'intérieur de la pièce.
            var inward = Quaternion.Euler(0f, Mathf.Sign(door.openEuler.y) * 90f, 0f) * along.normalized;
            front = new Vector3(center.x, y, center.z) - inward * 0.6f;
            inside = front + inward * 0.75f;
        }

        bool FindFifthSpot(LevelLayout layout, PlayerNetwork watched, List<PlayerNetwork> alive, out Vector3 spot, out HotelRoomDoor door)
        {
            spot = default;
            door = null;
            float best = 0f;
            var feet = watched.transform.position;
            _fifthLights ??= FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l => l.type != LightType.Directional && l.GetComponentInParent<PlayerNetwork>() == null).ToArray();
            NavMeshAgent[] monsters = null;
            for (int i = 0; i < 40; i++)
            {
                var p = feet + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(12f, 20f);
                if (!NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - feet.y) > 0.6f) continue;
                p = hit.position;
                if (layout.IsInSpawnZone(p) || layout.IsInPianoArea(p, 3f) || !Vision.CanSee(p + Vector3.up * 1.6f, Vector3.forward, watched, 22f, 180f)) continue;
                // Personne ne doit le voir se poser là.
                if (alive.Any(a => AngleToFifth(a, p) < 70f && Vision.CanSee(p + Vector3.up * 1.6f, Vector3.forward, a, 60f, 180f))) continue;
                if (alive.Any(a => Vector3.Distance(a.transform.position, p) < 11f)) continue;
                if (Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.6f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float light = 0f;
                foreach (var l in _fifthLights)
                {
                    if (l == null || !l.isActiveAndEnabled) continue;
                    float d = Vector3.Distance(l.transform.position, p + Vector3.up * 1.4f);
                    if (d < Mathf.Min(l.range * 0.8f, 6f)) light = Mathf.Max(light, l.intensity * (1f - d / l.range));
                }
                if (light < 0.2f) continue;
                monsters ??= FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
                if (monsters.Any(m => Vector3.Distance(m.transform.position, p) < 12f &&
                                      !Physics.Linecast(p + Vector3.up * 1.6f, m.transform.position + Vector3.up * 1.6f, out var wall, ~0, QueryTriggerInteraction.Ignore))) continue;
                var exit = FifthDoorNear(layout, p, feet);
                float score = Mathf.Min(light, 1.5f) + (exit != null ? 3f : 0f);
                if (score <= best) continue;
                best = score;
                spot = p;
                door = exit;
            }
            return best > 0f;
        }

        HotelRoomDoor FifthDoorNear(LevelLayout layout, Vector3 p, Vector3 player)
        {
            HotelRoomDoor found = null;
            float best = 6f;
            if (layout.doors == null) return null;
            foreach (var door in layout.doors)
            {
                if (door == null || !door.isActiveAndEnabled || OpenDoors.Contains(door.Index)) continue;
                FifthDoorPoints(door, p.y, out var front, out _);
                float d = Vector3.Distance(front, p);
                if (d > best || Vector3.Distance(front, player) < 9f || NavMesh.Raycast(p, front, out _, NavMesh.AllAreas)) continue;
                best = d;
                found = door;
            }
            return found;
        }

        // ---- Chez tout le monde ----

        [Rpc(SendTo.Everyone)]
        void FifthAppearRpc(Vector3 position, Quaternion rotation, byte color, ulong watched)
        {
            RemoveFifth();
            if (fifthPrefab == null) return;
            Fifth = Instantiate(fifthPrefab, position, rotation);
            Fifth.Appear(PlayerNetwork.SuitColors[color % PlayerNetwork.SuitColors.Length], watched);
        }

        [Rpc(SendTo.Everyone)]
        void FifthWaveRpc() { if (Fifth != null) Fifth.Wave(); }

        [Rpc(SendTo.Everyone)]
        void FifthLeaveRpc(Vector3 goal, bool hasDoor, Vector3 inside) { if (Fifth != null) Fifth.Leave(goal, hasDoor, inside); }

        [Rpc(SendTo.Everyone)]
        void FifthGoneRpc() => RemoveFifth();

        void RemoveFifth()
        {
            if (Fifth != null) Destroy(Fifth.gameObject);
            Fifth = null;
        }
    }
}
