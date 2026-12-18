using System;
using System.Collections.Generic;
using HotelDeNuit.Player;
using Unity.Collections;
using Unity.Netcode;

namespace HotelDeNuit.Voice
{
    /// <summary>
    /// Transport de la voix par le réseau du jeu (messages Netcode, sans service externe) :
    /// chaque client envoie sa voix à l'hôte, qui la renvoie aux autres joueurs.
    /// C'est le récepteur qui décide comment l'entendre (3D proche, talkie, morts).
    /// Plus tard, on pourra remplacer ce transport par Vivox ou Steam Voice.
    /// </summary>
    public static class VoiceRelay
    {
        public const string MessageName = "HDN_Voix";
        public const int SampleRate = 16000;

        [Flags]
        public enum VoiceFlags : byte { Aucun = 0, Talkie = 1, Mort = 2 }

        static NetworkManager _nm;
        static readonly List<ulong> Targets = new();

        public static bool IsReady => _nm != null && _nm.IsListening;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _nm = null;

        public static void Register(NetworkManager nm)
        {
            _nm = nm;
            nm.CustomMessagingManager.RegisterNamedMessageHandler(MessageName, OnMessage);
        }

        public static void Unregister()
        {
            if (_nm != null && _nm.CustomMessagingManager != null)
                _nm.CustomMessagingManager.UnregisterNamedMessageHandler(MessageName);
            _nm = null;
        }

        /// <summary>Envoie un paquet de voix du joueur local (déjà compressé en µ-law).</summary>
        public static void SendLocal(byte[] encoded, VoiceFlags flags)
        {
            if (!IsReady) return;
            if (_nm.IsServer) Broadcast(_nm.LocalClientId, flags, encoded);
            else
            {
                using var writer = new FastBufferWriter(encoded.Length + 8, Allocator.Temp);
                writer.WriteValueSafe((byte)flags);
                writer.WriteValueSafe((ushort)encoded.Length);
                writer.WriteBytesSafe(encoded, encoded.Length);
                _nm.CustomMessagingManager.SendNamedMessage(MessageName, NetworkManager.ServerClientId, writer, NetworkDelivery.Unreliable);
            }
        }

        static void OnMessage(ulong senderId, FastBufferReader reader)
        {
            if (_nm == null) return;
            ulong speaker = senderId;
            if (!_nm.IsServer) reader.ReadValueSafe(out speaker); // le serveur précise qui parle

            reader.ReadValueSafe(out byte flagsByte);
            reader.ReadValueSafe(out ushort length);
            var data = new byte[length];
            reader.ReadBytesSafe(ref data, length);
            var flags = (VoiceFlags)flagsByte;

            if (_nm.IsServer) Broadcast(speaker, flags, data);
            else Deliver(speaker, flags, data);
        }

        /// <summary>Serveur : joue la voix pour l'hôte et la renvoie à tous les autres clients.</summary>
        static void Broadcast(ulong speaker, VoiceFlags flags, byte[] data)
        {
            if (speaker != _nm.LocalClientId) Deliver(speaker, flags, data);

            Targets.Clear();
            foreach (var id in _nm.ConnectedClientsIds)
                if (id != speaker && id != NetworkManager.ServerClientId) Targets.Add(id);
            if (Targets.Count == 0) return;

            using var writer = new FastBufferWriter(data.Length + 16, Allocator.Temp);
            writer.WriteValueSafe(speaker);
            writer.WriteValueSafe((byte)flags);
            writer.WriteValueSafe((ushort)data.Length);
            writer.WriteBytesSafe(data, data.Length);
            _nm.CustomMessagingManager.SendNamedMessage(MessageName, Targets, writer, NetworkDelivery.Unreliable);
        }

        static void Deliver(ulong speaker, VoiceFlags flags, byte[] data)
        {
            if (PlayerNetwork.All.TryGetValue(speaker, out var player) && player.TryGetComponent<VoicePlayback>(out var playback))
                playback.Receive(data, (flags & VoiceFlags.Talkie) != 0, (flags & VoiceFlags.Mort) != 0);
        }
    }
}
