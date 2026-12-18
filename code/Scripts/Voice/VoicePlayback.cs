using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.Voice
{
    /// <summary>
    /// Fait entendre la voix d'un autre joueur :
    /// - en 3D autour de sa tête, portée courte (8 m), étouffée à travers les murs ;
    /// - par le talkie (partout, avec grésillement) si les deux joueurs en ont un ;
    /// - les morts ne sont entendus que par les autres morts.
    /// </summary>
    public class VoicePlayback : MonoBehaviour
    {
        [Header("Sources audio")]
        public AudioSource proximitySource;
        public AudioSource talkieSource;
        public AudioSource deadSource;
        public AudioLowPassFilter wallFilter;

        [Header("Chat de proximité")]
        public float proximityRange = 8f;
        public float muffledCutoff = 900f;
        [Range(0f, 1f)] public float muffledVolume = 0.55f;

        VoiceStream _proximity, _talkie, _dead;
        float _occlusionTimer;

        void Awake()
        {
            if (GameMixer.VoiceGroup != null)
                proximitySource.outputAudioMixerGroup = talkieSource.outputAudioMixerGroup = deadSource.outputAudioMixerGroup = GameMixer.VoiceGroup;
            proximitySource.spatialBlend = 1f;
            proximitySource.rolloffMode = AudioRolloffMode.Linear;
            proximitySource.minDistance = 1f;
            proximitySource.maxDistance = proximityRange;
            proximitySource.dopplerLevel = 0f;

            _proximity = new VoiceStream(proximitySource, "Voix");
            _talkie = new VoiceStream(talkieSource, "Talkie");
            _dead = new VoiceStream(deadSource, "VoixMorts");
        }

        /// <summary>Dernier paquet de voix reçu de ce joueur (pastille micro du lobby).</summary>
        public float LastVoiceTime { get; private set; } = -10f;
        public bool IsSpeaking => Time.time - LastVoiceTime < 0.3f;

        public void Receive(byte[] encoded, bool talkie, bool speakerDead)
        {
            LastVoiceTime = Time.time;
            var local = PlayerNetwork.Local;
            bool localDead = local != null && local.IsDead;

            if (speakerDead)
            {
                if (localDead) _dead.Push(encoded);
                return;
            }

            _proximity.Push(encoded);
            if (talkie && local != null && !localDead && local.Inventory.Has(ItemType.TalkieWalkie))
                _talkie.Push(encoded);
        }

        void Update()
        {
            _occlusionTimer -= Time.deltaTime;
            if (_occlusionTimer > 0f) return;
            _occlusionTimer = 0.2f;

            // Un mur entre nous et celui qui parle ? Sa voix est étouffée.
            var local = PlayerNetwork.Local;
            if (local == null) return;
            var listener = local.cameraRoot.position;
            var mouth = proximitySource.transform.position;
            bool blocked = false;
            if (Physics.Linecast(listener, mouth, out var hit, ~0, QueryTriggerInteraction.Ignore))
                blocked = !hit.collider.transform.IsChildOf(transform) && !hit.collider.transform.IsChildOf(local.transform);

            wallFilter.cutoffFrequency = blocked ? muffledCutoff : 22000f;
            // Volume des voix indépendant du volume du jeu : le volume du jeu baisse tout (AudioListener),
            // on compense donc dans les échantillons de voix.
            // (Avec l'AudioMixer, les voix passent par le groupe « Voix » réglé à part : pas de compensation.)
            float gain = GameMixer.Available ? 1f : Mathf.Min(8f, AudioPrefs.VoiceVolume / Mathf.Max(0.05f, AudioListener.volume));
            _proximity.Gain = _talkie.Gain = _dead.Gain = gain;
            proximitySource.volume = blocked ? muffledVolume : 1f;
            talkieSource.volume = 0.8f;
            deadSource.volume = 1f;
        }

        /// <summary>Tampon circulaire lu en continu par un AudioClip en streaming.</summary>
        sealed class VoiceStream
        {
            const int StartThreshold = VoiceRelay.SampleRate / 10; // 100 ms de réserve avant de jouer
            const int MaxBuffered = VoiceRelay.SampleRate / 2;      // au-delà, on rattrape le retard

            readonly float[] _buffer = new float[VoiceRelay.SampleRate * 2];
            readonly object _lock = new();
            int _read, _write, _count;
            bool _playing;
            public volatile float Gain = 1f;

            public VoiceStream(AudioSource source, string name)
            {
                source.clip = AudioClip.Create(name, VoiceRelay.SampleRate, 1, VoiceRelay.SampleRate, true, OnAudioRead);
                source.loop = true;
                source.Play();
            }

            public void Push(byte[] encoded)
            {
                lock (_lock)
                {
                    foreach (var b in encoded)
                    {
                        _buffer[_write] = MuLaw.Decode(b) / 32768f;
                        _write = (_write + 1) % _buffer.Length;
                        if (_count < _buffer.Length) _count++;
                        else _read = (_read + 1) % _buffer.Length;
                    }
                    if (_count > MaxBuffered)
                    {
                        int skip = _count - StartThreshold;
                        _read = (_read + skip) % _buffer.Length;
                        _count -= skip;
                    }
                }
            }

            void OnAudioRead(float[] data)
            {
                lock (_lock)
                {
                    if (!_playing && _count >= StartThreshold) _playing = true;
                    for (int i = 0; i < data.Length; i++)
                    {
                        if (_playing && _count > 0)
                        {
                            data[i] = Mathf.Clamp(_buffer[_read] * Gain, -1f, 1f);
                            _read = (_read + 1) % _buffer.Length;
                            _count--;
                        }
                        else
                        {
                            data[i] = 0f;
                            _playing = false;
                        }
                    }
                }
            }
        }
    }
}
