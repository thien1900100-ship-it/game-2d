using System.Collections.Generic;
using UnityEngine;

namespace DomDom
{
    public enum Sfx
    {
        Shoot,
        EnemyShoot,
        Hit,
        Explode,
        BigExplode,
        Pickup,
        PowerUp,
        Hurt,
        WaveStart,
        WaveClear,
        Buy,
        Deny,
        UiClick,
        Win,
        Lose,
        BossRoar
    }

    /// <summary>
    /// Lớp âm lượng tĩnh Nhạc / Hiệu ứng (lưu bằng PlayerPrefs). Mọi AudioSource đều nhân qua lớp này;
    /// thanh trượt trong menu Tạm dừng ghi vào đây.
    /// </summary>
    public static class AudioGain
    {
        const string MusicKey = "DomDom.MusicVolume";
        const string SfxKey = "DomDom.SfxVolume";

        static float? music;
        static float? sfx;

        public static float Music
        {
            get => music ?? (music = PlayerPrefs.GetFloat(MusicKey, 0.7f)).Value;
            set
            {
                music = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, music.Value);
            }
        }

        public static float Effects
        {
            get => sfx ?? (sfx = PlayerPrefs.GetFloat(SfxKey, 0.8f)).Value;
            set
            {
                sfx = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxKey, sfx.Value);
            }
        }
    }

    /// <summary>Phát hiệu ứng âm thanh (có thay đổi cao độ để không nhàm) và nhạc nền.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] int voices = 14;
        [SerializeField] float musicVolume = 0.55f;

        // Clip được tạo một lần và dùng lại qua các lần tải lại scene.
        static Dictionary<Sfx, AudioClip> clipCache;
        static AudioClip musicCache;

        AudioSource music;
        AudioSource[] pool;
        int next;
        readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();

        public AudioSource MusicSource => music;
        public float LastEffectiveSfxVolume { get; private set; }

        void Awake()
        {
            Instance = this;
            BuildClips();

            music = gameObject.AddComponent<AudioSource>();
            music.clip = musicCache;
            music.loop = true;
            music.playOnAwake = false;
            music.spatialBlend = 0f;
            music.volume = 0f;

            pool = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                pool[i] = src;
            }
        }

        void Start()
        {
            music.Play();
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.StateChanged += OnStateChanged;
                gm.WaveStarted += OnWaveStarted;
                gm.WaveCleared += OnWaveCleared;
            }
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.StateChanged -= OnStateChanged;
                gm.WaveStarted -= OnWaveStarted;
                gm.WaveCleared -= OnWaveCleared;
            }
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            float duck = gm != null && gm.State == GameState.Paused ? 0.5f : 1f; // -6 dB khi tạm dừng
            music.volume = AudioGain.Music * musicVolume * duck;
        }

        void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.Won) PlayInternal(Sfx.Win, 1f);
            else if (to == GameState.Lost) PlayInternal(Sfx.Lose, 1f);
        }

        void OnWaveStarted(int wave) => PlayInternal(Sfx.WaveStart, 0.9f);
        void OnWaveCleared(int wave) => PlayInternal(Sfx.WaveClear, 0.9f);

        public static void Play(Sfx id, float volume = 1f)
        {
            if (Instance != null)
                Instance.PlayInternal(id, volume);
        }

        public AudioClip Clip(Sfx id)
        {
            return clipCache != null && clipCache.TryGetValue(id, out var c) ? c : null;
        }

        void PlayInternal(Sfx id, float volume)
        {
            if (pool == null || !clipCache.TryGetValue(id, out var clip) || clip == null)
                return;

            // Tránh dồn quá nhiều âm giống nhau trong cùng một khoảnh khắc.
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out var last) && now - last < MinInterval(id))
                return;
            lastPlayed[id] = now;

            var src = pool[next];
            next = (next + 1) % pool.Length;
            src.clip = clip;
            src.volume = volume * AudioGain.Effects;
            src.pitch = 1f + Random.Range(-1f, 1f) * PitchVariance(id);
            LastEffectiveSfxVolume = src.volume;
            src.Play();
        }

        static float MinInterval(Sfx id)
        {
            switch (id)
            {
                case Sfx.Shoot:
                case Sfx.Hit:
                case Sfx.Pickup:
                case Sfx.EnemyShoot:
                    return 0.035f;
                case Sfx.Explode:
                    return 0.05f;
                default:
                    return 0f;
            }
        }

        static float PitchVariance(Sfx id)
        {
            switch (id)
            {
                case Sfx.Shoot:
                case Sfx.Hit:
                case Sfx.Pickup:
                case Sfx.Explode:
                case Sfx.EnemyShoot:
                    return 0.08f;
                default:
                    return 0f;
            }
        }

        static void BuildClips()
        {
            if (clipCache != null && musicCache != null)
                return;

            clipCache = new Dictionary<Sfx, AudioClip>();
            float[] b;

            b = Synth.Buffer(0.07f);
            Synth.Tone(b, 0f, 0.07f, 1100f, 700f, Synth.Wave.Square, 0.18f, 0.002f, 2f);
            Synth.Tone(b, 0f, 0.05f, 2200f, 1400f, Synth.Wave.Sine, 0.08f, 0.002f, 2f);
            Synth.LowPass(b, 0.5f);
            clipCache[Sfx.Shoot] = Synth.ToClip("Shoot", b);

            b = Synth.Buffer(0.11f);
            Synth.Tone(b, 0f, 0.11f, 440f, 240f, Synth.Wave.Sine, 0.4f, 0.002f, 1.5f);
            Synth.Tone(b, 0f, 0.11f, 220f, 150f, Synth.Wave.Triangle, 0.2f, 0.002f, 1.5f);
            clipCache[Sfx.EnemyShoot] = Synth.ToClip("EnemyShoot", b);

            b = Synth.Buffer(0.06f);
            Synth.Noise(b, 0f, 0.06f, 0.5f, 0.4f, 2f, 11);
            Synth.Tone(b, 0f, 0.06f, 320f, 180f, Synth.Wave.Sine, 0.3f, 0.001f, 2f);
            clipCache[Sfx.Hit] = Synth.ToClip("Hit", b);

            b = Synth.Buffer(0.45f);
            Synth.Noise(b, 0f, 0.45f, 0.9f, 0.12f, 1.6f, 21);
            Synth.Tone(b, 0f, 0.4f, 140f, 45f, Synth.Wave.Sine, 0.6f, 0.002f, 1.2f);
            clipCache[Sfx.Explode] = Synth.ToClip("Explode", b);

            b = Synth.Buffer(1.2f);
            Synth.Noise(b, 0f, 1.1f, 0.9f, 0.08f, 1.3f, 31);
            Synth.Noise(b, 0.15f, 0.9f, 0.6f, 0.15f, 1.6f, 32);
            Synth.Tone(b, 0f, 1.1f, 110f, 30f, Synth.Wave.Sine, 0.7f, 0.002f, 1.1f);
            clipCache[Sfx.BigExplode] = Synth.ToClip("BigExplode", b);

            b = Synth.Buffer(0.1f);
            Synth.Tone(b, 0f, 0.1f, 880f, 1320f, Synth.Wave.Sine, 0.45f, 0.002f, 1.2f);
            clipCache[Sfx.Pickup] = Synth.ToClip("Pickup", b);

            b = Synth.Buffer(0.45f);
            float[] up = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < up.Length; i++)
                Synth.Tone(b, i * 0.07f, 0.16f, up[i], up[i], Synth.Wave.Triangle, 0.3f, 0.003f, 1.4f);
            clipCache[Sfx.PowerUp] = Synth.ToClip("PowerUp", b);

            b = Synth.Buffer(0.3f);
            Synth.Tone(b, 0f, 0.28f, 380f, 110f, Synth.Wave.Saw, 0.4f, 0.002f, 1.2f);
            Synth.Noise(b, 0f, 0.12f, 0.35f, 0.3f, 2f, 41);
            Synth.LowPass(b, 0.35f);
            clipCache[Sfx.Hurt] = Synth.ToClip("Hurt", b);

            b = Synth.Buffer(0.75f);
            float[] sting = { 523.25f, 659.25f, 783.99f };
            for (int i = 0; i < sting.Length; i++)
            {
                float d = i == sting.Length - 1 ? 0.4f : 0.16f;
                Synth.Tone(b, i * 0.12f, d, sting[i], sting[i], Synth.Wave.Triangle, 0.3f, 0.004f, 1.3f);
                Synth.Tone(b, i * 0.12f, d, sting[i] * 2f, sting[i] * 2f, Synth.Wave.Sine, 0.08f, 0.004f, 1.8f);
            }
            clipCache[Sfx.WaveStart] = Synth.ToClip("WaveStart", b);

            b = Synth.Buffer(0.6f);
            float[] clear = { 659.25f, 783.99f, 987.77f, 1318.5f };
            for (int i = 0; i < clear.Length; i++)
                Synth.Tone(b, i * 0.08f, 0.22f, clear[i], clear[i], Synth.Wave.Sine, 0.32f, 0.003f, 1.5f);
            clipCache[Sfx.WaveClear] = Synth.ToClip("WaveClear", b);

            b = Synth.Buffer(0.22f);
            Synth.Tone(b, 0f, 0.08f, 784f, 784f, Synth.Wave.Square, 0.12f, 0.002f, 1.5f);
            Synth.Tone(b, 0.06f, 0.15f, 1175f, 1175f, Synth.Wave.Sine, 0.35f, 0.002f, 1.5f);
            clipCache[Sfx.Buy] = Synth.ToClip("Buy", b);

            b = Synth.Buffer(0.26f);
            Synth.Tone(b, 0f, 0.1f, 220f, 190f, Synth.Wave.Square, 0.16f, 0.002f, 1f);
            Synth.Tone(b, 0.13f, 0.12f, 190f, 160f, Synth.Wave.Square, 0.16f, 0.002f, 1f);
            Synth.LowPass(b, 0.3f);
            clipCache[Sfx.Deny] = Synth.ToClip("Deny", b);

            b = Synth.Buffer(0.03f);
            Synth.Noise(b, 0f, 0.025f, 0.45f, 0.5f, 3f, 51);
            clipCache[Sfx.UiClick] = Synth.ToClip("UiClick", b);

            b = Synth.Buffer(1.8f);
            float[] win = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < win.Length; i++)
            {
                float d = i == win.Length - 1 ? 1.3f : 0.2f;
                Synth.Tone(b, i * 0.14f, d, win[i], win[i], Synth.Wave.Triangle, 0.3f, 0.004f, 1.2f);
            }
            Synth.Tone(b, 0.42f, 1.3f, 523.25f, 523.25f, Synth.Wave.Sine, 0.18f, 0.05f, 1.2f);
            Synth.Tone(b, 0.42f, 1.3f, 659.25f, 659.25f, Synth.Wave.Sine, 0.14f, 0.05f, 1.2f);
            clipCache[Sfx.Win] = Synth.ToClip("Win", b);

            b = Synth.Buffer(1.6f);
            float[] lose = { 392f, 349.23f, 311.13f, 261.63f };
            for (int i = 0; i < lose.Length; i++)
            {
                float d = i == lose.Length - 1 ? 0.8f : 0.3f;
                Synth.Tone(b, i * 0.26f, d, lose[i], lose[i] * 0.98f, Synth.Wave.Triangle, 0.3f, 0.005f, 1.2f);
                Synth.Tone(b, i * 0.26f, d, lose[i] * 0.5f, lose[i] * 0.49f, Synth.Wave.Sine, 0.2f, 0.005f, 1.2f);
            }
            clipCache[Sfx.Lose] = Synth.ToClip("Lose", b);

            b = Synth.Buffer(1.1f);
            Synth.Tone(b, 0f, 1.05f, 95f, 55f, Synth.Wave.Saw, 0.45f, 0.08f, 1.1f);
            Synth.Tone(b, 0f, 1.05f, 142f, 80f, Synth.Wave.Saw, 0.25f, 0.08f, 1.1f);
            Synth.Noise(b, 0f, 1f, 0.35f, 0.05f, 1.2f, 61);
            for (int i = 0; i < b.Length; i++)
                b[i] *= 0.75f + 0.25f * Mathf.Sin(i / (float)Synth.SampleRate * 2f * Mathf.PI * 9f);
            Synth.LowPass(b, 0.25f);
            clipCache[Sfx.BossRoar] = Synth.ToClip("BossRoar", b);

            musicCache = Synth.NightBed();
        }
    }
}
