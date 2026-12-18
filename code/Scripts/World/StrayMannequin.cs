using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// L'allée des mannequins (Level 8) : un mannequin tout à fait ordinaire change de place... mais seulement quand ce
    /// joueur ne regarde ni l'ancienne place ni la nouvelle. Effet à l'écran de chacun, sans effet sur le jeu
    /// (il ne bloque personne).
    /// </summary>
    public class StrayMannequin : MonoBehaviour
    {
        public Transform[] places;
        [Tooltip("Secondes sans être vu avant de bouger.")]
        public float patience = 9f;
        float _unseen;
        int _place;

        void Update()
        {
            var me = PlayerNetwork.Local;
            if (places == null || places.Length < 2 || me == null || me.cameraRoot == null) return;
            if ((me.transform.position - transform.position).sqrMagnitude > 60f * 60f) return;
            _unseen = Sees(me.cameraRoot, transform.position) ? 0f : _unseen + Time.deltaTime;
            if (_unseen < patience) return;
            int next = (_place + 1 + Random.Range(0, places.Length - 1)) % places.Length;
            var to = places[next];
            if (to == null || Sees(me.cameraRoot, to.position)) return;
            foreach (var p in PlayerNetwork.All.Values) // pas sous le nez (ni dans le corps) de quelqu'un
                if ((p.transform.position - to.position).sqrMagnitude < 2.5f * 2.5f) return;
            _place = next;
            _unseen = 0f;
            transform.position = to.position;
            // Il s'est tourné vers l'endroit où se trouve le joueur.
            var look = me.transform.position - to.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        }

        static bool Sees(Transform eye, Vector3 at)
        {
            var to = at + Vector3.up * 1.3f - eye.position;
            return to.magnitude < 2f || (to.magnitude < 30f && Vector3.Angle(eye.forward, to) < 62f);
        }
    }
}
