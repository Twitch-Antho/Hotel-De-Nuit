using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Le Cinquième Déménageur : l'Équipier vu dans les étages, sous l'apparence d'un joueur. Il regarde, fait signe,
    /// puis recule jusqu'à une porte et disparaît. Il n'attaque jamais.
    /// Pas d'objet réseau : le serveur (GameManager.Fifth) donne les ordres, chaque ordinateur anime son exemplaire.
    /// </summary>
    public class FifthMover : MonoBehaviour
    {
        public const float BackSpeed = 1.1f, TurnTime = 0.5f, VanishTime = 0.8f;

        public PosedRig rig;
        [Tooltip("Morceaux de la combinaison, à la couleur du joueur imité.")]
        public Renderer[] suit;

        enum Act { Attente, Recule, Porte }
        Act _act;
        bool _waving, _hasDoor;
        ulong _watched;
        Vector3 _goal, _inside, _doorStart;
        float _time;

        /// <summary>Arrivé au bout de son recul (le serveur choisit alors la suite).</summary>
        public bool Arrived => _act == Act.Recule && (transform.position - _goal).sqrMagnitude < 0.01f;

        public void Appear(Color color, ulong watched)
        {
            _watched = watched;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            foreach (var r in suit) if (r != null) r.SetPropertyBlock(block);
            // Le seul indice sonore : son souffle, presque inaudible.
            var breath = ProceduralAudio.MonsterLoop(transform, "Equipier_Souffle", 1.5f, 12f);
            if (breath == null) return;
            breath.volume = 0.15f;
            breath.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1200f;
        }

        public void Wave() => _waving = true;

        /// <summary>Il recule jusqu'à « goal » sans quitter le joueur des yeux ; « inside » : derrière la porte, s'il y en a une.</summary>
        public void Leave(Vector3 goal, bool hasDoor, Vector3 inside)
        {
            if (_act == Act.Porte) return;
            _act = Act.Recule;
            _waving = false;
            _goal = goal;
            _hasDoor = hasDoor;
            _inside = inside;
        }

        /// <summary>Temps pour aller de « from » à la porte : le serveur l'ouvre au même moment.</summary>
        public static float TimeToDoor(Vector3 from, Vector3 goal) => Vector3.Distance(from, goal) / BackSpeed + TurnTime;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) { Destroy(gameObject); return; } // l'équipe est partie
            float dt = Time.deltaTime;
            _time += dt;
            switch (_act)
            {
                case Act.Attente:
                    LookAtPlayer(dt);
                    break;
                case Act.Recule:
                    transform.position = Vector3.MoveTowards(transform.position, _goal, BackSpeed * dt);
                    if (!Arrived) { LookAtPlayer(dt); _time = 0f; break; }
                    if (!_hasDoor) { LookAtPlayer(dt); break; }
                    // Dos à la porte.
                    var back = _goal - _inside;
                    back.y = 0f;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(back), 180f / TurnTime * dt);
                    if (_time < TurnTime) break;
                    _act = Act.Porte;
                    _time = 0f;
                    _doorStart = transform.position;
                    if (rig != null) rig.Play("Disparait");
                    break;
                case Act.Porte:
                    // La fiche recule le bassin de 0,8 m ; le reste du chemin se fait ici.
                    transform.position = Vector3.Lerp(_doorStart, _inside, _time / VanishTime);
                    if (_time >= VanishTime) { gameObject.SetActive(false); return; }
                    break;
            }
            if (rig == null) return;
            rig.Overlay("Salut", _waving && _act == Act.Attente);
            rig.Drive("Recule", "Attente", _act == Act.Porte, 0.35f);
        }

        void LookAtPlayer(float dt)
        {
            if (!PlayerNetwork.All.TryGetValue(_watched, out var player) || player == null) return;
            var to = player.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.04f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 60f * dt);
        }
    }
}
