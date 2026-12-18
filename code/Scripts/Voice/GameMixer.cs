using UnityEngine;
using UnityEngine.Audio;

namespace HotelDeNuit.Voice
{
    /// <summary>
    /// AudioMixer du jeu (Resources/Audio/HotelDeNuit.mixer) : groupes Master / Voix / Jeu / Musique.
    /// Les sliders « Volume des voix » et « Volume du jeu » règlent les paramètres exposés VolVoix, VolJeu, VolMusique.
    /// Toute AudioSource sans groupe est rangée dans « Jeu » (vérifié chaque seconde) ; les voix se rangent
    /// elles-mêmes dans « Voix ». Sans le fichier .mixer, l'ancien réglage (AudioListener.volume) reste utilisé.
    /// </summary>
    public static class GameMixer
    {
        public const string ResourcePath = "Audio/HotelDeNuit";
        public const string VoiceParam = "VolVoix", GameParam = "VolJeu", MusicParam = "VolMusique";

        static AudioMixer _mixer;
        static AudioMixerGroup _voice, _game, _music;
        static bool _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _mixer = null;
            _voice = _game = _music = null;
        }

        public static bool Available { get { Load(); return _mixer != null; } }
        public static AudioMixerGroup VoiceGroup { get { Load(); return _voice; } }
        public static AudioMixerGroup GameGroup { get { Load(); return _game; } }
        public static AudioMixerGroup MusicGroup { get { Load(); return _music; } }

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _mixer = Resources.Load<AudioMixer>(ResourcePath);
            if (_mixer == null) return;
            _voice = Find("Voix");
            _game = Find("Jeu");
            _music = Find("Musique");
        }

        static AudioMixerGroup Find(string name)
        {
            var groups = _mixer.FindMatchingGroups(name);
            return groups != null && groups.Length > 0 ? groups[0] : null;
        }

        /// <summary>Volume linéaire (0 à 2) → décibels sur un paramètre exposé.</summary>
        public static void SetVolume(string parameter, float linear)
        {
            if (!Available) return;
            float db = linear <= 0.0001f ? -80f : Mathf.Clamp(20f * Mathf.Log10(linear), -80f, 12f);
            _mixer.SetFloat(parameter, db);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartRouting()
        {
            if (!Available) return;
            var go = new GameObject("Routage audio (mixer)");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Router>();
            AudioPrefs.Apply();
        }

        /// <summary>Range les AudioSources sans groupe : « Musique » si leur nom le dit, sinon « Jeu ».</summary>
        sealed class Router : MonoBehaviour
        {
            float _next;

            void Update()
            {
                if (Time.unscaledTime < _next) return;
                _next = Time.unscaledTime + 1f;
                foreach (var source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
                {
                    if (source.outputAudioMixerGroup != null) continue;
                    string n = source.gameObject.name;
                    bool music = n.Contains("Musique") || n.Contains("Music") || n.Contains("Piano");
                    source.outputAudioMixerGroup = music && _music != null ? _music : _game;
                }
            }
        }
    }
}
