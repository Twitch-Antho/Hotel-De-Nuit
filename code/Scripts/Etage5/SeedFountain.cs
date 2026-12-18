using HotelDeNuit.Player;
using HotelDeNuit.World;
using UnityEngine;

namespace HotelDeNuit.Etage5
{
    /// <summary>
    /// La fontaine de la serre : E pour planter les Graines de Lune qu'on porte dans la vasque haute.
    /// Tout ce que la fin du niveau change dans le décor est ici (chez chaque joueur) :
    /// graines plantées, Arbre de Lune qui pousse, serre illuminée, portes de l'ascenseur ouvertes,
    /// lumières de la galerie coupées pendant la fuite.
    /// </summary>
    public class SeedFountain : MonoBehaviour, IInteractable
    {
        [Tooltip("Graines visibles dans les 3 emplacements (affichées une à une).")]
        public GameObject[] plantedSeeds;
        [Tooltip("L'Arbre de Lune (grandit après la 3e graine).")]
        public Transform moonTree;
        public Light[] treeLights;
        [Tooltip("Portes de l'ascenseur : elles s'écartent quand l'ascenseur se déverrouille.")]
        public Transform[] elevatorDoors;
        public float elevatorOpenDistance = 1.2f;
        [Tooltip("Lumières de la galerie, coupées pendant la fuite.")]
        public Light[] galleryLights;
        public AudioSource audioSource;

        float _grow;
        Vector3[] _doorClosed;
        float[] _treeIntensity;
        int _lastPlanted;

        void Awake()
        {
            if (moonTree != null) moonTree.localScale = Vector3.zero;
            _doorClosed = new Vector3[elevatorDoors?.Length ?? 0];
            for (int i = 0; i < _doorClosed.Length; i++) _doorClosed[i] = elevatorDoors[i].localPosition;
            _treeIntensity = new float[treeLights?.Length ?? 0];
            for (int i = 0; i < _treeIntensity.Length; i++) { _treeIntensity[i] = treeLights[i].intensity; treeLights[i].intensity = 0f; }
            if (plantedSeeds != null) foreach (var s in plantedSeeds) if (s != null) s.SetActive(false);
        }

        void Update()
        {
            var game = Etage5Game.Instance;
            int planted = game != null ? game.PlantedCount : 0;
            if (plantedSeeds != null)
                for (int i = 0; i < plantedSeeds.Length; i++)
                    if (plantedSeeds[i] != null) plantedSeeds[i].SetActive(i < planted);
            if (planted > _lastPlanted && audioSource != null) audioSource.PlayOneShot(ProceduralAudio.Stinger(), planted == Etage5Game.SeedCount ? 1f : 0.4f);
            _lastPlanted = planted;

            // L'Arbre de Lune pousse en 6 secondes, sa lumière bleue envahit la serre.
            bool awake = planted >= Etage5Game.SeedCount;
            _grow = Mathf.MoveTowards(_grow, awake ? 1f : 0f, Time.deltaTime / 6f);
            float g = Mathf.SmoothStep(0f, 1f, _grow);
            if (moonTree != null) moonTree.localScale = Vector3.one * g;
            for (int i = 0; i < _treeIntensity.Length; i++) treeLights[i].intensity = _treeIntensity[i] * g * (0.85f + 0.15f * Mathf.Sin(Time.time * 2f + i));

            // L'ascenseur se déverrouille.
            float middle = 0f;
            foreach (var p in _doorClosed) middle += p.x / _doorClosed.Length;
            for (int i = 0; i < _doorClosed.Length; i++)
            {
                // Chaque porte glisse vers son côté (en x, dans le repère de son parent).
                var side = new Vector3(Mathf.Sign(_doorClosed[i].x - middle), 0f, 0f);
                var target = _doorClosed[i] + side * elevatorOpenDistance * (awake ? 1f : 0f);
                elevatorDoors[i].localPosition = Vector3.MoveTowards(elevatorDoors[i].localPosition, target, Time.deltaTime * 0.8f);
            }

            // La fuite : la galerie plonge dans le noir.
            bool flee = game != null && game.Fleeing;
            if (galleryLights != null)
                foreach (var l in galleryLights) if (l != null) l.enabled = !flee;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var game = Etage5Game.Instance;
            if (game == null || game.Outcome.Value != 0) return null;
            int carried = game.CarriedBy(player.OwnerClientId);
            if (carried > 0) return carried > 1 ? $"Planter les {carried} Graines de Lune" : "Planter la Graine de Lune";
            if (game.PlantedCount >= Etage5Game.SeedCount) return null;
            return $"La vasque attend les Graines de Lune ({game.PlantedCount}/{Etage5Game.SeedCount})";
        }

        public void Interact(PlayerNetwork player)
        {
            var game = Etage5Game.Instance;
            if (game != null && game.CarriedBy(player.OwnerClientId) > 0) game.PlantRpc();
        }
    }
}
