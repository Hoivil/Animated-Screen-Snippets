using System;
using System.IO;
using System.Media;

namespace AnimatedScreenSnippets
{
    internal static class NotificationSoundPlayer
    {
        public static void Play(string name)
        {
            try
            {
                if (string.IsNullOrEmpty(name) || string.Equals(name, "None", StringComparison.OrdinalIgnoreCase))
                    return;

                if (string.Equals(name, "Asterisk", StringComparison.OrdinalIgnoreCase))
                {
                    SystemSounds.Asterisk.Play();
                    return;
                }
                if (string.Equals(name, "Beep", StringComparison.OrdinalIgnoreCase))
                {
                    SystemSounds.Beep.Play();
                    return;
                }
                if (string.Equals(name, "SoftChime", StringComparison.OrdinalIgnoreCase))
                {
                    PlayWav(GenerateChimeWav());
                    return;
                }

                // Default: SoftPop
                PlayWav(GeneratePopWav());
            }
            catch { }
        }

        private static void PlayWav(byte[] wav)
        {
            if (wav == null || wav.Length == 0) return;
            using (MemoryStream ms = new MemoryStream(wav))
            using (SoundPlayer sp = new SoundPlayer(ms))
            {
                sp.Play();
            }
        }

        // Soft pop: short low sine with quick fade
        private static byte[] GeneratePopWav()
        {
            return GenerateToneWav(520.0, 90, 0.18);
        }

        // Soft chime: two gentle tones
        private static byte[] GenerateChimeWav()
        {
            byte[] a = GenerateToneSamples(660.0, 120, 0.14);
            byte[] b = GenerateToneSamples(880.0, 140, 0.12);
            byte[] silence = new byte[44 * 20]; // small gap (20ms at 44100Hz mono 16-bit = 1764 bytes, but we'll use samples)
            // simpler: concatenate tone samples into one wav
            int sampleRate = 44100;
            short[] s1 = ToneToShorts(660.0, 110, 0.13, sampleRate);
            short[] gap = new short[(int)(sampleRate * 0.02)];
            short[] s2 = ToneToShorts(990.0, 160, 0.11, sampleRate);
            short[] all = new short[s1.Length + gap.Length + s2.Length];
            Array.Copy(s1, 0, all, 0, s1.Length);
            Array.Copy(gap, 0, all, s1.Length, gap.Length);
            Array.Copy(s2, 0, all, s1.Length + gap.Length, s2.Length);
            return ShortsToWav(all, sampleRate);
        }

        private static byte[] GenerateToneWav(double freq, int ms, double volume)
        {
            int sampleRate = 44100;
            short[] samples = ToneToShorts(freq, ms, volume, sampleRate);
            return ShortsToWav(samples, sampleRate);
        }

        private static short[] ToneToShorts(double freq, int ms, double volume, int sampleRate)
        {
            int count = (int)(sampleRate * (ms / 1000.0));
            short[] samples = new short[count];
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / sampleRate;
                double env = 1.0;
                // fade in/out to avoid clicks
                int fade = Math.Min(sampleRate / 100, count / 4); // ~10ms
                if (i < fade) env = (double)i / fade;
                else if (i > count - fade) env = (double)(count - i) / fade;
                double val = Math.Sin(2.0 * Math.PI * freq * t) * volume * env;
                samples[i] = (short)(val * short.MaxValue);
            }
            return samples;
        }

        private static byte[] GenerateToneSamples(double freq, int ms, double volume)
        {
            // not used directly, kept simple
            return GenerateToneWav(freq, ms, volume);
        }

        private static byte[] ShortsToWav(short[] samples, int sampleRate)
        {
            int dataBytes = samples.Length * 2;
            using (MemoryStream ms = new MemoryStream(44 + dataBytes))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                int byteRate = sampleRate * 2;
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16); // PCM chunk size
                bw.Write((short)1); // PCM
                bw.Write((short)1); // mono
                bw.Write(sampleRate);
                bw.Write(byteRate);
                bw.Write((short)2); // block align
                bw.Write((short)16); // bits per sample
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++)
                    bw.Write(samples[i]);
                bw.Flush();
                return ms.ToArray();
            }
        }
    }
}
