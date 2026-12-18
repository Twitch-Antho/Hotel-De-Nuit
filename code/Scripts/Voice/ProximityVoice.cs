using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HotelDeNuit.Voice
{
    /// <summary>
    /// Micro du joueur local : capture, détection de voix (ou appui pour parler avec V),
    /// talkie-walkie (maintenir T), envoi par le réseau.
    /// La voix sert aussi d'entrée au système de bruit : parler fort attire les monstres.
    /// </summary>
    public class ProximityVoice : NetworkBehaviour
    {
        public enum VoiceMode { DetectionVoix, AppuyerPourParler }

        /// <summary>Mode du micro (réglable dans les Paramètres ou avec P).</summary>
        public static VoiceMode Mode => AudioPrefs.PushToTalk ? VoiceMode.AppuyerPourParler : VoiceMode.DetectionVoix;

        [Header("Micro (gain et sensibilité : voir AudioPrefs / Paramètres)")]
        [Tooltip("Continue d'émettre un court instant après la fin d'une phrase.")]
        public float hangTime = 0.35f;

        [Header("Bruit pour les monstres")]
        public float noiseInterval = 0.25f;
        [Tooltip("Force du bruit = base + volume du micro × facteur (parler normalement ≈ 0.5, crier = 1).")]
        public float voiceNoiseBase = 0.35f;
        public float voiceNoiseFactor = 6f;
        public float talkieNoise = 0.5f;

        public bool MicAvailable { get; private set; }
        public bool IsTransmitting { get; private set; }
        public bool IsTalkie { get; private set; }
        public float Level { get; private set; }
        public string CurrentDevice => _device;

        const int FrameSamples = VoiceRelay.SampleRate / 25; // 40 ms
        const float FrameDuration = FrameSamples / (float)VoiceRelay.SampleRate;

        PlayerNetwork _player;
        string _device;
        AudioClip _micClip;
        int _micFrequency;
        int _lastPosition;
        double _resamplePosition;
        float _previousSample;
        readonly List<float> _pending = new();
        readonly float[] _frame = new float[FrameSamples];
        float _hang;
        float _noiseTimer;

        void Awake() => _player = GetComponent<PlayerNetwork>();

        public override void OnNetworkSpawn()
        {
            if (!IsOwner)
            {
                enabled = false;
                return;
            }
            StartMicrophone();
            AudioPrefs.Changed += OnAudioPrefsChanged;
        }

        public override void OnNetworkDespawn()
        {
            AudioPrefs.Changed -= OnAudioPrefsChanged;
            StopMicrophone();
        }

        void OnAudioPrefsChanged()
        {
            // Un autre micro a été choisi dans les Paramètres : on redémarre la capture.
            if (!IsOwner || AudioPrefs.MicDevice == _device || string.IsNullOrEmpty(AudioPrefs.MicDevice)) return;
            StopMicrophone();
            StartMicrophone();
        }

        void StartMicrophone()
        {
            var devices = Microphone.devices;
            if (devices.Length == 0)
            {
                MicAvailable = false;
                return;
            }
            _device = System.Array.IndexOf(devices, AudioPrefs.MicDevice) >= 0 ? AudioPrefs.MicDevice : devices[0];
            _pending.Clear();
            _resamplePosition = 0;
            Microphone.GetDeviceCaps(_device, out int min, out int max);
            _micFrequency = min == 0 && max == 0 ? VoiceRelay.SampleRate : Mathf.Clamp(VoiceRelay.SampleRate, min, max);
            _micClip = Microphone.Start(_device, true, 1, _micFrequency);
            _lastPosition = 0;
            MicAvailable = _micClip != null;
        }

        void StopMicrophone()
        {
            if (_micClip != null) Microphone.End(_device);
            _micClip = null;
            MicAvailable = false;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && KeyBindings.Pressed(GameAction.ModeMicro) && !_player.Controller.inputLocked)
            {
                AudioPrefs.PushToTalk = !AudioPrefs.PushToTalk;
                AudioPrefs.Save();
                PlayerNetworkNotify(Mode == VoiceMode.DetectionVoix ? "Micro : détection de voix" : "Micro : appuie sur V pour parler");
            }

            if (!MicAvailable)
            {
                IsTransmitting = IsTalkie = false;
                return;
            }

            ReadMicrophone();
            while (_pending.Count >= FrameSamples)
            {
                _pending.CopyTo(0, _frame, 0, FrameSamples);
                _pending.RemoveRange(0, FrameSamples);
                ProcessFrame(keyboard);
            }
        }

        static void PlayerNetworkNotify(string text)
        {
            if (PlayerNetwork.Local != null) PlayerNetwork.Local.NotifyRpc(text);
        }

        /// <summary>Lit les nouveaux échantillons du micro et les convertit en 16 kHz.</summary>
        void ReadMicrophone()
        {
            int position = Microphone.GetPosition(_device);
            int count = position - _lastPosition;
            if (count < 0) count += _micClip.samples;
            if (count == 0) return;

            var samples = new float[count];
            _micClip.GetData(samples, _lastPosition); // lit en boucle si on dépasse la fin
            _lastPosition = position;

            if (_micFrequency == VoiceRelay.SampleRate)
            {
                _pending.AddRange(samples);
                return;
            }

            // Rééchantillonnage linéaire simple.
            double step = _micFrequency / (double)VoiceRelay.SampleRate;
            while (_resamplePosition < count)
            {
                int i = (int)_resamplePosition;
                float frac = (float)(_resamplePosition - i);
                float a = i == 0 ? _previousSample : samples[i - 1];
                float b = samples[i];
                _pending.Add(Mathf.Lerp(a, b, frac));
                _resamplePosition += step;
            }
            _resamplePosition -= count;
            _previousSample = samples[count - 1];
        }

        void ProcessFrame(Keyboard keyboard)
        {
            float sum = 0f;
            for (int i = 0; i < FrameSamples; i++) sum += _frame[i] * _frame[i];
            Level = Mathf.Sqrt(sum / FrameSamples) * AudioPrefs.MicGain;

            bool dead = _player.IsDead;
            bool talkie = !dead && keyboard != null && KeyBindings.Held(GameAction.Talkie) && _player.Inventory.Has(ItemType.TalkieWalkie);

            bool speaking;
            if (Mode == VoiceMode.AppuyerPourParler) speaking = keyboard != null && KeyBindings.Held(GameAction.Parler);
            else
            {
                if (Level > AudioPrefs.VoiceThreshold) _hang = hangTime;
                else _hang -= FrameDuration;
                speaking = _hang > 0f;
            }

            IsTalkie = talkie;
            IsTransmitting = speaking || talkie;
            if (!IsTransmitting) return;

            var encoded = new byte[FrameSamples];
            for (int i = 0; i < FrameSamples; i++)
                encoded[i] = MuLaw.Encode((short)Mathf.Clamp(_frame[i] * AudioPrefs.MicGain * 32767f, -32768f, 32767f));

            var flags = VoiceRelay.VoiceFlags.Aucun;
            if (talkie) flags |= VoiceRelay.VoiceFlags.Talkie;
            if (dead) flags |= VoiceRelay.VoiceFlags.Mort;
            VoiceRelay.SendLocal(encoded, flags);

            // Parler fait du bruit : les monstres peuvent l'entendre (sauf si on chuchote).
            if (dead) return;
            _noiseTimer -= FrameDuration;
            if (_noiseTimer > 0f || Level < AudioPrefs.VoiceThreshold) return;
            _noiseTimer = noiseInterval;
            float loudness = Mathf.Clamp01(voiceNoiseBase + Level * voiceNoiseFactor);
            if (talkie) loudness = Mathf.Max(loudness, talkieNoise);
            _player.EmitNoise(loudness, talkie ? NoiseKind.Talkie : NoiseKind.Voix);
        }
    }
}
