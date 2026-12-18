using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Ambiance de la Direction (Level 7), chez chaque joueur : des machines à écrire qui tapent toutes seules,
    /// une cartouche qui file dans les tubes pneumatiques, le tic-tac de l'horloge pointeuse.
    /// </summary>
    public class DirectionAmbience : MonoBehaviour
    {
        public AudioSource[] typewriters;
        public AudioSource[] tubes;
        public AudioSource clock;
        public Vector2 interval = new(9f, 22f);

        float _next;

        void Start()
        {
            _next = Random.Range(4f, 10f);
            if (clock == null) return;
            clock.clip = DirectionSounds.Clock();
            clock.loop = true;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || gm.Level.Value != GameManager.DirectionLevel)
            {
                if (clock != null && clock.isPlaying) clock.Stop();
                return;
            }
            if (clock != null && !clock.isPlaying) clock.Play();
            _next -= Time.deltaTime;
            if (_next > 0f) return;
            _next = Random.Range(interval.x, interval.y);
            bool tube = tubes != null && tubes.Length > 0 && Random.value < 0.35f;
            var pool = tube ? tubes : typewriters;
            if (pool == null || pool.Length == 0) return;
            var source = pool[Random.Range(0, pool.Length)];
            if (source == null) return;
            source.pitch = Random.Range(0.92f, 1.06f);
            source.PlayOneShot(tube ? DirectionSounds.Pneumatic() : DirectionSounds.Typewriter(), tube ? 0.5f : 0.4f);
        }
    }
}
