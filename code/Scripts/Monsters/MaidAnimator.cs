using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Animations de la Femme de Ménage (modèle « MN D ») : repos / marche / course selon la vitesse réelle,
    /// regard qui fouille pendant le ménage, attaque quand elle attrape quelqu'un.
    /// Tourne sur tous les clients (vitesse calculée à partir du déplacement synchronisé, état depuis le réseau).
    /// </summary>
    public class MaidAnimator : MonoBehaviour
    {
        public Animator animator;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int SearchingId = Animator.StringToHash("Searching");
        static readonly int AttackId = Animator.StringToHash("Attack");

        MaidMonster _maid;
        Vector3 _lastPosition;
        float _speed;
        MaidState _lastState;
        RuntimeAnimatorController _checkedController;
        bool _hasSpeed, _hasSearching, _hasAttack;

        void Awake()
        {
            _maid = GetComponent<MaidMonster>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _lastPosition = transform.position;
        }

        /// <summary>
        /// Vérifie une fois par contrôleur que les paramètres existent : sans ça, Unity écrit un avertissement
        /// à chaque image (« Parameter 'Hash …' does not exist ») si l'Animator n'est pas encore prêt ou mal relié.
        /// </summary>
        bool Ready()
        {
            if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized) return false;
            var controller = animator.runtimeAnimatorController;
            if (controller == null) return false;
            if (controller != _checkedController)
            {
                _checkedController = controller;
                _hasSpeed = _hasSearching = _hasAttack = false;
                foreach (var p in animator.parameters)
                {
                    if (p.nameHash == SpeedId) _hasSpeed = true;
                    else if (p.nameHash == SearchingId) _hasSearching = true;
                    else if (p.nameHash == AttackId) _hasAttack = true;
                }
            }
            return true;
        }

        void Update()
        {
            var delta = transform.position - _lastPosition;
            delta.y = 0f;
            _lastPosition = transform.position;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (speed > 20f) speed = 0f; // téléportation
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-Time.deltaTime * 8f));
            if (!Ready()) return;
            if (_hasSpeed) animator.SetFloat(SpeedId, _speed);

            if (_maid == null || !_maid.IsSpawned) return;
            var state = _maid.State.Value;
            if (_hasSearching) animator.SetBool(SearchingId, state == MaidState.Menage || state == MaidState.DepotLinge);
            // Elle vient d'attraper quelqu'un : coup de griffe.
            if (_hasAttack && state == MaidState.Escorte && _lastState == MaidState.Poursuite) animator.SetTrigger(AttackId);
            _lastState = state;
        }
    }
}
