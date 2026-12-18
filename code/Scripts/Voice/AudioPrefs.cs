using System;
using UnityEngine;

namespace HotelDeNuit.Voice
{
    /// <summary>
    /// Réglages audio du joueur (sauvegardés sur son PC) : volumes de sortie,
    /// micro choisi, gain, sensibilité, mode « appuyer pour parler ».
    /// </summary>
    public static class AudioPrefs
    {
        public static float MasterVolume = 1f;
        public static float VoiceVolume = 1f;
        public static float MicGain = 1f;
        [Tooltip("Volume minimal pour que la détection de voix s'active.")]
        public static float VoiceThreshold = 0.015f;
        public static string MicDevice = "";
        public static bool PushToTalk;

        /// <summary>Appelé quand un réglage change (le micro redémarre si besoin).</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            Changed = null;
            MasterVolume = PlayerPrefs.GetFloat("hdn_volume_general", 1f);
            VoiceVolume = PlayerPrefs.GetFloat("hdn_volume_voix", 1f);
            MicGain = PlayerPrefs.GetFloat("hdn_micro_gain", 1f);
            VoiceThreshold = PlayerPrefs.GetFloat("hdn_micro_seuil", 0.015f);
            MicDevice = PlayerPrefs.GetString("hdn_micro", "");
            PushToTalk = PlayerPrefs.GetInt("hdn_appuyer_pour_parler", 0) == 1;
            Apply();
        }

        /// <summary>Applique les réglages tout de suite (sans sauvegarder).</summary>
        public static void Apply()
        {
            if (GameMixer.Available)
            {
                // Avec le mixer : « Volume du jeu » règle le jeu et la musique, « Volume des voix » les voix seulement.
                AudioListener.volume = 1f;
                GameMixer.SetVolume(GameMixer.GameParam, MasterVolume);
                GameMixer.SetVolume(GameMixer.MusicParam, MasterVolume);
                GameMixer.SetVolume(GameMixer.VoiceParam, VoiceVolume);
            }
            else AudioListener.volume = MasterVolume;
            Changed?.Invoke();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("hdn_volume_general", MasterVolume);
            PlayerPrefs.SetFloat("hdn_volume_voix", VoiceVolume);
            PlayerPrefs.SetFloat("hdn_micro_gain", MicGain);
            PlayerPrefs.SetFloat("hdn_micro_seuil", VoiceThreshold);
            PlayerPrefs.SetString("hdn_micro", MicDevice);
            PlayerPrefs.SetInt("hdn_appuyer_pour_parler", PushToTalk ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }
    }
}
