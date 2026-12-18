using System.Net;
using System.Text;

namespace HotelDeNuit.Network
{
    /// <summary>
    /// Code de partie : l'adresse IPv4 de l'hôte (et son port s'il n'est pas 7777) écrite en 7 caractères faciles à dicter
    /// (pas de 0/O ni de 1/I/L). Exemple : « K7QZ4M8 ». Marche en réseau local et en VPN de jeu (Radmin, ZeroTier...).
    /// Pour jouer par Internet sans VPN, il faudra Steam ou Unity Relay : le code restera le même pour les joueurs.
    /// </summary>
    public static class JoinCode
    {
        const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ"; // 31 caractères lisibles
        const ushort DefaultPort = 7777;

        public static string Encode(string ip, ushort port)
        {
            if (!IPAddress.TryParse(ip, out var address)) return "?";
            var bytes = address.GetAddressBytes();
            if (bytes.Length != 4) return "?";
            ulong value = ((ulong)bytes[0] << 24) | ((ulong)bytes[1] << 16) | ((ulong)bytes[2] << 8) | bytes[3];
            if (port != DefaultPort) value |= (ulong)port << 32;
            var sb = new StringBuilder();
            int length = port != DefaultPort ? 10 : 7;
            for (int i = 0; i < length; i++)
            {
                sb.Insert(0, Alphabet[(int)(value % (ulong)Alphabet.Length)]);
                value /= (ulong)Alphabet.Length;
            }
            return sb.ToString();
        }

        /// <summary>Accepte un code, ou directement une adresse IP (« 192.168.1.20 » ou « 192.168.1.20:7777 »).</summary>
        public static bool TryDecode(string text, out string ip, out ushort port)
        {
            ip = null;
            port = DefaultPort;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            if (text.Contains("."))
            {
                var parts = text.Split(':');
                if (!IPAddress.TryParse(parts[0], out _)) return false;
                ip = parts[0];
                return parts.Length < 2 || ushort.TryParse(parts[1], out port);
            }

            string code = Normalize(text);
            if (code.Length != 7 && code.Length != 10) return false;
            ulong value = 0;
            foreach (char c in code)
            {
                int digit = Alphabet.IndexOf(c);
                if (digit < 0) return false;
                value = value * (ulong)Alphabet.Length + (ulong)digit;
            }
            ip = $"{(value >> 24) & 255}.{(value >> 16) & 255}.{(value >> 8) & 255}.{value & 255}";
            if (code.Length == 10) port = (ushort)((value >> 32) & 0xFFFF);
            return true;
        }

        /// <summary>Majuscules, sans espaces ni tirets.</summary>
        public static string Normalize(string text)
        {
            var sb = new StringBuilder();
            foreach (char raw in text.ToUpperInvariant())
            {
                char c = raw;
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
