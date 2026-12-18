namespace HotelDeNuit.Voice
{
    /// <summary>
    /// Compression de la voix (G.711 µ-law) : 1 octet par échantillon au lieu de 2,
    /// simple et suffisant pour un chat vocal (16 Ko/s par joueur qui parle).
    /// </summary>
    public static class MuLaw
    {
        const int Bias = 0x84;
        const int Clip = 32635;

        static readonly byte[] ExponentTable = BuildExponentTable();

        static byte[] BuildExponentTable()
        {
            var table = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                int e = 0;
                for (int v = i >> 1; v > 0; v >>= 1) e++;
                table[i] = (byte)e;
            }
            return table;
        }

        public static byte Encode(short sample)
        {
            int sign = (sample >> 8) & 0x80;
            int s = sample;
            if (sign != 0) s = -s;
            if (s > Clip) s = Clip;
            s += Bias;
            int exponent = ExponentTable[(s >> 7) & 0xFF];
            int mantissa = (s >> (exponent + 3)) & 0x0F;
            return (byte)~(sign | (exponent << 4) | mantissa);
        }

        public static short Decode(byte value)
        {
            int u = ~value & 0xFF;
            int sign = u & 0x80;
            int exponent = (u >> 4) & 0x07;
            int mantissa = u & 0x0F;
            int sample = (((mantissa << 3) + Bias) << exponent) - Bias;
            return (short)(sign != 0 ? -sample : sample);
        }
    }
}
