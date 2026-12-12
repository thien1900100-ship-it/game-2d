using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Hiệu ứng dùng chung: nổ hạt (một ParticleSystem dùng lại bằng Emit), rung màn hình,
    /// khựng hình (hit-stop), chớp màn hình và chữ bay. Mọi hàm tĩnh đều an toàn khi chưa có FxManager.
    /// </summary>
    public class FxManager : MonoBehaviour
    {
        public static FxManager Instance { get; private set; }

        [SerializeField] ParticleSystem burstSystem;
        [SerializeField] GameObject floatingTextPrefab;
        [SerializeField] CameraShake cameraShake;

        [Header("Tinh chỉnh")]
        [SerializeField] float hitStopScale = 0.05f;
        [SerializeField] float shakeMultiplier = 1f;

        float hitStopUntil;
        bool hitStopping;

        public ParticleSystem BurstSystem => burstSystem;
        public bool IsHitStopping => hitStopping;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (hitStopping && Time.unscaledTime >= hitStopUntil)
            {
                hitStopping = false;
                var gm = GameManager.Instance;
                Time.timeScale = gm != null && gm.State == GameState.Paused ? 0f : 1f;
            }
        }

        public static void Burst(Vector2 position, Color color, int count, float speed, float size)
        {
            if (Instance == null || Instance.burstSystem == null)
                return;
            var ps = Instance.burstSystem;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                var dir = Random.insideUnitCircle.normalized;
                p.position = new Vector3(position.x, position.y, 0f);
                p.velocity = (Vector3)(dir * speed * Random.Range(0.4f, 1f));
                p.startColor = Color.Lerp(color, Palette.Paper, Random.Range(0f, 0.25f));
                p.startSize = size * Random.Range(0.7f, 1.3f);
                p.startLifetime = Random.Range(0.3f, 0.65f);
                ps.Emit(p, 1);
            }
        }

        public static void Explode(Vector2 position, Color color, float scale)
        {
            Burst(position, color, Mathf.RoundToInt(16 * scale), 4f * scale, 0.26f * scale);
            Burst(position, Palette.Lantern, Mathf.RoundToInt(6 * scale), 2.5f * scale, 0.18f * scale);
        }

        public static void Shake(float amplitude, float duration)
        {
            if (Instance != null && Instance.cameraShake != null)
                Instance.cameraShake.Add(amplitude * Instance.shakeMultiplier, duration);
        }

        /// <summary>Khựng hình: thời gian chạy chậm 5% trong vài chục mili-giây (chỉ khi đang chơi).</summary>
        public static void HitStop(float seconds)
        {
            var gm = GameManager.Instance;
            if (Instance == null || gm == null || gm.State != GameState.Playing)
                return;
            Instance.hitStopping = true;
            Instance.hitStopUntil = Mathf.Max(Instance.hitStopUntil, Time.unscaledTime + seconds);
            Time.timeScale = Instance.hitStopScale;
        }

        public static void ScreenFlash(Color color, float alpha)
        {
            var ui = UIManager.Instance;
            if (ui != null)
                ui.Flash(color, alpha);
        }

        public static void FloatText(Vector2 position, string text, Color color, float scale)
        {
            if (Instance == null || Instance.floatingTextPrefab == null)
                return;
            var ft = PoolManager.Spawn<FloatingText>(Instance.floatingTextPrefab, position);
            ft.Show(text, color, scale);
        }
    }
}
