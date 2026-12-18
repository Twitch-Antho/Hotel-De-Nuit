using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le fond du camion de l'Équipier (Level 6) : une combinaison vide à la couleur de chaque joueur, et un crochet
    /// de trop. La première ouverture des portes ajoute une phrase à sa page du bestiaire.
    /// </summary>
    public class CrewTruckReveal : MonoBehaviour
    {
        /// <summary>Sur ce PC : les portes du camion ont déjà été ouvertes une fois.</summary>
        public const string SeenKey = "HDN_CamionEquipier";

        [Tooltip("Modèles cachés, copiés au début de l'étage.")]
        public GameObject hookModel, suitModel;
        public Transform talkie;
        public float spacing = 0.4f;

        static readonly Color Dust = new Color32(0x6A, 0x64, 0x58, 255);
        Transform _hung;
        string _shown;
        bool _opened;
        float _talkieAt = -1f;

        void Update()
        {
            var gm = GameManager.Instance;
            bool here = gm != null && gm.IsSpawned && gm.Phase.Value == GamePhase.Exploration && gm.Level.Value == GameManager.ParkingLevel;
            if (!here)
            {
                _opened = false;
                _shown = null;
                return;
            }
            if (!_opened) Hang();
            if (!_opened && gm.LaundryDoorOpen.Value)
            {
                _opened = true;
                _talkieAt = Time.time + 1.5f;
                ProceduralAudio.PlayMonster("Coup_Tension", transform.position, 0.8f, 3f, 22f);
                PlayerPrefs.SetInt(SeenKey, 1);
                PlayerPrefs.Save();
            }
            if (_talkieAt > 0f && Time.time >= _talkieAt)
            {
                _talkieAt = -1f;
                Crackle();
            }
        }

        /// <summary>Autant de crochets que de joueurs, plus un : celui de la combinaison qu'il porte.</summary>
        void Hang()
        {
            var crew = PlayerNetwork.All.Values.OrderBy(p => p.OwnerClientId).ToList();
            string key = string.Join(",", crew.Select(p => p.ColorIndex.Value));
            if (crew.Count == 0 || key == _shown) return;
            _shown = key;
            if (_hung != null) Destroy(_hung.gameObject);
            _hung = new GameObject("Combinaisons pendues").transform;
            _hung.SetParent(transform, false);
            int hooks = crew.Count + 1, empty = hooks / 2, next = 0;
            for (int i = 0; i < hooks; i++)
            {
                var at = new Vector3((i - (hooks - 1) * 0.5f) * spacing, 0f, 0f);
                Copy(hookModel, at, 0f);
                if (i == empty) continue;
                var suit = Copy(suitModel, at, Mathf.Sin(i * 2.4f) * 2.5f);
                var block = new MaterialPropertyBlock();
                var color = Color.Lerp(crew[next++].PlayerColor, Dust, 0.45f) * 0.75f;
                color.a = 1f;
                block.SetColor("_BaseColor", color);
                foreach (var r in suit.GetComponentsInChildren<Renderer>())
                    if (r.name.StartsWith("Tissu")) r.SetPropertyBlock(block);
            }
        }

        GameObject Copy(GameObject model, Vector3 at, float tilt)
        {
            var copy = Instantiate(model, _hung);
            copy.transform.localPosition = at;
            copy.transform.localRotation = Quaternion.Euler(0f, tilt * 3f, tilt);
            copy.SetActive(true);
            return copy;
        }

        /// <summary>Le talkie pendu là grésille une fois, 0,3 s, sans voix.</summary>
        void Crackle()
        {
            var clip = ProceduralAudio.MonsterClip("Equipier_Talkie");
            if (clip == null || talkie == null) return;
            var source = talkie.GetComponent<AudioSource>();
            if (source == null) source = talkie.gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = 14f;
            source.volume = 0.8f;
            source.Play();
            source.SetScheduledEndTime(AudioSettings.dspTime + 0.3);
        }
    }
}
