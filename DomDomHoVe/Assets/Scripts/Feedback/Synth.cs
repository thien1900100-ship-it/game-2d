using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Tổng hợp âm thanh bằng code (sóng sin/vuông/tam giác/răng cưa và nhiễu), nên game không cần file âm thanh.
    /// </summary>
    public static class Synth
    {
        public const int SampleRate = 44100;

        public enum Wave
        {
            Sine,
            Square,
            Triangle,
            Saw
        }

        public static float[] Buffer(float seconds)
        {
            return new float[Mathf.Max(1, Mathf.CeilToInt(seconds * SampleRate))];
        }

        static float Osc(Wave wave, float phase)
        {
            phase -= Mathf.Floor(phase);
            switch (wave)
            {
                case Wave.Square: return phase < 0.5f ? 1f : -1f;
                case Wave.Triangle: return 1f - 4f * Mathf.Abs(phase - 0.5f);
                case Wave.Saw: return 2f * phase - 1f;
                default: return Mathf.Sin(phase * 2f * Mathf.PI);
            }
        }

        /// <summary>Thêm một nốt có cao độ trượt từ f0 tới f1, đường bao tấn công nhanh rồi tắt dần.</summary>
        public static void Tone(float[] buf, float start, float duration, float f0, float f1, Wave wave, float amp,
            float attack = 0.005f, float decayPower = 1.5f)
        {
            int s0 = Mathf.Max(0, (int)(start * SampleRate));
            int n = (int)(duration * SampleRate);
            float phase = 0f;
            float ratio = f1 / Mathf.Max(1f, f0);
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)n;
                float f = f0 * Mathf.Pow(ratio, u);
                phase += f / SampleRate;
                float env = Mathf.Min(1f, t / Mathf.Max(0.0001f, attack)) * Mathf.Pow(1f - u, decayPower);
                buf[s0 + i] += Osc(wave, phase) * amp * env;
            }
        }

        /// <summary>Thêm một đoạn nhiễu đã lọc thông thấp (lowpass 0..1, càng nhỏ càng trầm).</summary>
        public static void Noise(float[] buf, float start, float duration, float amp, float lowpass, float decayPower, int seed)
        {
            var rng = new System.Random(seed);
            int s0 = Mathf.Max(0, (int)(start * SampleRate));
            int n = (int)(duration * SampleRate);
            float y = 0f;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                y += lowpass * (x - y);
                float u = i / (float)n;
                float env = Mathf.Min(1f, i / (0.002f * SampleRate)) * Mathf.Pow(1f - u, decayPower);
                buf[s0 + i] += y * amp * env;
            }
        }

        public static void LowPass(float[] buf, float a)
        {
            float y = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                y += a * (buf[i] - y);
                buf[i] = y;
            }
        }

        /// <summary>Làm mượt 5 ms đầu và cuối để không bị tiếng "tách".</summary>
        public static void EdgeFade(float[] buf, float seconds = 0.005f)
        {
            int n = Mathf.Min(buf.Length / 2, (int)(seconds * SampleRate));
            for (int i = 0; i < n; i++)
            {
                float g = i / (float)n;
                buf[i] *= g;
                buf[buf.Length - 1 - i] *= g;
            }
        }

        public static void Normalize(float[] buf, float peak)
        {
            float max = 0f;
            foreach (var v in buf)
                max = Mathf.Max(max, Mathf.Abs(v));
            if (max < 0.0001f)
                return;
            float g = peak / max;
            if (g >= 1f)
                return;
            for (int i = 0; i < buf.Length; i++)
                buf[i] *= g;
        }

        public static AudioClip ToClip(string name, float[] buf, bool edgeFade = true)
        {
            if (edgeFade)
                EdgeFade(buf);
            Normalize(buf, 0.95f);
            var clip = AudioClip.Create(name, buf.Length, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        /// <summary>Nhạc nền đêm rừng 16 giây, lặp liền mạch: tiếng đêm + hợp âm pad + tiếng leng keng ngũ cung.</summary>
        public static AudioClip NightBed()
        {
            const float length = 16f;
            const float cross = 1f;
            int loopLen = (int)(length * SampleRate);
            int crossLen = (int)(cross * SampleRate);
            var buf = new float[loopLen + crossLen];
            var rng = new System.Random(7);

            // Tiếng đêm (nhiễu nâu nhẹ).
            float brown = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                brown += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.02f;
                brown *= 0.995f;
                buf[i] += Mathf.Clamp(brown, -1f, 1f) * 0.5f;
            }

            // Hợp âm pad: Am – F – C – G, mỗi hợp âm 4 giây.
            float[][] chords =
            {
                new[] { 220f, 261.63f, 329.63f },
                new[] { 174.61f, 220f, 261.63f },
                new[] { 261.63f, 329.63f, 392f },
                new[] { 196f, 246.94f, 293.66f }
            };
            for (int c = 0; c <= chords.Length; c++)
            {
                var chord = chords[c % chords.Length];
                float start = c * 4f - 0.5f;
                foreach (var f in chord)
                    Pad(buf, start, 5f, f, 0.05f);
            }

            // Leng keng ngũ cung.
            float[] pent = { 440f, 523.25f, 587.33f, 659.25f, 783.99f, 880f };
            for (float t = 0.25f; t < length - 0.7f; t += 0.5f)
            {
                if (rng.NextDouble() < 0.4)
                {
                    float f = pent[rng.Next(pent.Length)];
                    Tone(buf, t, 0.7f, f, f, Wave.Sine, 0.035f, 0.004f, 3f);
                    Tone(buf, t, 0.5f, f * 2f, f * 2f, Wave.Sine, 0.01f, 0.004f, 4f);
                }
            }

            // Ghép đuôi vào đầu để vòng lặp liền mạch.
            for (int i = 0; i < crossLen; i++)
            {
                float g = i / (float)crossLen;
                buf[i] = buf[i] * g + buf[loopLen + i] * (1f - g);
            }
            var loop = new float[loopLen];
            System.Array.Copy(buf, loop, loopLen);
            return ToClip("NightBed", loop, false);
        }

        static void Pad(float[] buf, float start, float duration, float f, float amp)
        {
            int s0 = (int)(start * SampleRate);
            int n = (int)(duration * SampleRate);
            float fade = 1.2f * SampleRate;
            for (int i = 0; i < n; i++)
            {
                int k = s0 + i;
                if (k < 0 || k >= buf.Length)
                    continue;
                float t = i / (float)SampleRate;
                float env = Mathf.Min(1f, i / fade) * Mathf.Min(1f, (n - i) / fade);
                float lfo = 1f + 0.15f * Mathf.Sin(t * 0.7f * 2f * Mathf.PI);
                buf[k] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 2.003f * t)) * amp * env * lfo;
            }
        }
    }
}
