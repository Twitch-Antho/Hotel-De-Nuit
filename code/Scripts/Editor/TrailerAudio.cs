using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HotelDeNuit.EditorTools
{
    /// <summary>Outils de mixage du trailer : sons du pack Horror Elements posés dans un mixage stéréo, export WAV.</summary>
    public static class TrailerAudio
    {
        const string Sounds = "Assets/Horror Elements/";
        const int SampleRate = 44100;

        /// <summary>
        /// Pose un son du pack dans le mixage : à partir de « clipStart » dans le fichier, joué à « at » pendant « length »
        /// secondes, avec fondus d'entrée et de sortie. « swell » : le son monte de (1 - swell) à 1 sur sa durée.
        /// </summary>
        internal static void Layer(float[] mix, string sound, float clipStart, float at, float length, float gain, float fadeIn, float fadeOut, float swell = 0f)
        {
            var clip = ReadWav(Sounds + sound + ".wav");
            if (clip == null || length <= 0f) return;
            int from = Mathf.Max(0, Mathf.RoundToInt(at * SampleRate));
            int count = Mathf.RoundToInt(length * SampleRate);
            int offset = Mathf.RoundToInt(clipStart * SampleRate);
            for (int k = 0; k < count; k++)
            {
                int dst = from + k, src = offset + k;
                if (dst * 2 + 1 >= mix.Length || src * 2 + 1 >= clip.Length) break;
                float t = k / (float)SampleRate;
                float env = Mathf.Min(fadeIn > 0f ? Mathf.Clamp01(t / fadeIn) : 1f, fadeOut > 0f ? Mathf.Clamp01((length - t) / fadeOut) : 1f);
                env *= 1f - swell + swell * (t / length);
                mix[dst * 2] += clip[src * 2] * gain * env;
                mix[dst * 2 + 1] += clip[src * 2 + 1] * gain * env;
            }
        }

        /// <summary>
        /// Comme Layer, mais pour n'importe quel WAV 16 bits (mono ou stéréo, 44,1 ou 48 kHz) : il est converti
        /// à la volée en stéréo 44,1 kHz (rééchantillonnage linéaire). « assetPath » depuis la racine du projet.
        /// </summary>
        internal static void LayerFile(float[] mix, string assetPath, float clipStart, float at, float length, float gain, float fadeIn, float fadeOut)
        {
            var clip = ReadAnyWav(assetPath);
            if (clip == null || length <= 0f) return;
            int from = Mathf.Max(0, Mathf.RoundToInt(at * SampleRate));
            int count = Mathf.Min(Mathf.RoundToInt(length * SampleRate), clip.Length / 2 - Mathf.RoundToInt(clipStart * SampleRate));
            float realLength = count / (float)SampleRate;
            int offset = Mathf.RoundToInt(clipStart * SampleRate);
            for (int k = 0; k < count; k++)
            {
                int dst = from + k, src = offset + k;
                if (dst * 2 + 1 >= mix.Length || src < 0) break;
                float t = k / (float)SampleRate;
                float env = Mathf.Min(fadeIn > 0f ? Mathf.Clamp01(t / fadeIn) : 1f, fadeOut > 0f ? Mathf.Clamp01((realLength - t) / fadeOut) : 1f);
                mix[dst * 2] += clip[src * 2] * gain * env;
                mix[dst * 2 + 1] += clip[src * 2 + 1] * gain * env;
            }
        }

        static readonly Dictionary<string, float[]> AnyCache = new();

        static float[] ReadAnyWav(string assetPath)
        {
            if (AnyCache.TryGetValue(assetPath, out var cached)) return cached;
            float[] result = null;
            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
            if (File.Exists(full))
            {
                var b = File.ReadAllBytes(full);
                int i = 12, channels = 0, rate = 0, bits = 0;
                while (i < b.Length - 8)
                {
                    string id = System.Text.Encoding.ASCII.GetString(b, i, 4);
                    int size = System.BitConverter.ToInt32(b, i + 4);
                    if (id == "fmt ")
                    {
                        channels = System.BitConverter.ToInt16(b, i + 10);
                        rate = System.BitConverter.ToInt32(b, i + 12);
                        bits = System.BitConverter.ToInt16(b, i + 22);
                    }
                    else if (id == "data" && bits == 16 && channels is 1 or 2 && rate > 0)
                    {
                        int frames = Mathf.Min(size, b.Length - i - 8) / (2 * channels);
                        int outFrames = (int)((long)frames * SampleRate / rate);
                        result = new float[outFrames * 2];
                        float Sample(int frame, int c) => System.BitConverter.ToInt16(b, i + 8 + (frame * channels + (channels == 2 ? c : 0)) * 2) / 32768f;
                        for (int k = 0; k < outFrames; k++)
                        {
                            double pos = (double)k * rate / SampleRate;
                            int p0 = (int)pos, p1 = Mathf.Min(p0 + 1, frames - 1);
                            float f = (float)(pos - p0);
                            for (int c = 0; c < 2; c++) result[k * 2 + c] = Mathf.Lerp(Sample(p0, c), Sample(p1, c), f);
                        }
                        break;
                    }
                    i += 8 + size + (size % 2);
                }
            }
            if (result == null) Debug.LogWarning("[Hotel de Nuit] Trailer : son introuvable ou au mauvais format, ignoré : " + assetPath);
            AnyCache[assetPath] = result;
            return result;
        }

        internal static void WriteWav(string path, float[] stereo)
        {
            using var w = new BinaryWriter(File.Create(path));
            int bytes = stereo.Length * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
            w.Write((short)1); w.Write((short)2); w.Write(SampleRate); w.Write(SampleRate * 4); w.Write((short)4); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            foreach (var v in stereo) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
        }

        static readonly Dictionary<string, float[]> WavCache = new();

        /// <summary>WAV PCM 16 bits stéréo 44,1 kHz → échantillons entrelacés (null si absent ou d'un autre format).</summary>
        static float[] ReadWav(string assetPath)
        {
            if (WavCache.TryGetValue(assetPath, out var cached)) return cached;
            float[] result = null;
            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
            if (File.Exists(full))
            {
                var b = File.ReadAllBytes(full);
                int i = 12, channels = 0, rate = 0, bits = 0;
                while (i < b.Length - 8)
                {
                    string id = System.Text.Encoding.ASCII.GetString(b, i, 4);
                    int size = System.BitConverter.ToInt32(b, i + 4);
                    if (id == "fmt ")
                    {
                        channels = System.BitConverter.ToInt16(b, i + 10);
                        rate = System.BitConverter.ToInt32(b, i + 12);
                        bits = System.BitConverter.ToInt16(b, i + 22);
                    }
                    else if (id == "data" && channels == 2 && rate == SampleRate && bits == 16)
                    {
                        int n = Mathf.Min(size, b.Length - i - 8) / 2;
                        result = new float[n];
                        for (int k = 0; k < n; k++) result[k] = System.BitConverter.ToInt16(b, i + 8 + k * 2) / 32768f;
                        break;
                    }
                    i += 8 + size + (size % 2);
                }
            }
            if (result == null) Debug.LogWarning("[Hotel de Nuit] Trailer : son introuvable ou au mauvais format, ignoré : " + assetPath);
            WavCache[assetPath] = result;
            return result;
        }

        /// <summary>Battement grave (sous les frappes et l'impact), sur les deux canaux.</summary>
        internal static void Thump(float[] mix, float at, float amp)
        {
            int start = Mathf.Max(0, (int)(at * SampleRate));
            for (int k = 0; k < SampleRate / 3; k++)
            {
                int i = start + k;
                if (i * 2 + 1 >= mix.Length) break;
                float t = k / (float)SampleRate;
                float v = Mathf.Sin(2f * Mathf.PI * (55f - t * 60f) * t) * Mathf.Exp(-t * 14f) * amp;
                mix[i * 2] += v;
                mix[i * 2 + 1] += v;
            }
        }
    }
}
