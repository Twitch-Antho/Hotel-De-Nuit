using System;
using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.Game
{
    public enum NoiseKind : byte { Pas, Saut, Voix, Talkie, Chute, Chariot, Arme }

    /// <summary>Un bruit : où, quelle force (0 à 1) et qui l'a fait.</summary>
    public struct NoiseEvent
    {
        public Vector3 position;
        public float loudness;
        public ulong sourceClientId;
        public NoiseKind kind;

        public NoiseEvent(Vector3 position, float loudness, ulong sourceClientId, NoiseKind kind)
        {
            this.position = position;
            this.loudness = loudness;
            this.sourceClientId = sourceClientId;
            this.kind = kind;
        }
    }

    /// <summary>Tout ce qui « écoute » (les monstres).</summary>
    public interface INoiseListener
    {
        void OnNoise(NoiseEvent noise);
    }

    /// <summary>
    /// Système de bruit : chaque son du jeu crée un événement, envoyé à tous les monstres.
    /// Ne fonctionne que sur le serveur (l'hôte), là où tournent les monstres.
    /// </summary>
    public static class NoiseSystem
    {
        static readonly List<INoiseListener> Listeners = new();

        public static event Action<NoiseEvent> NoiseEmitted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Listeners.Clear();
            NoiseEmitted = null;
        }

        public static void Register(INoiseListener listener)
        {
            if (!Listeners.Contains(listener)) Listeners.Add(listener);
        }

        public static void Unregister(INoiseListener listener) => Listeners.Remove(listener);

        public static void Emit(NoiseEvent noise)
        {
            NoiseEmitted?.Invoke(noise);
            // Copie : un monstre peut se désinscrire pendant la boucle.
            foreach (var listener in Listeners.ToArray())
                listener.OnNoise(noise);
        }
    }
}
