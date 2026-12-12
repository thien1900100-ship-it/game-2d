using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DomDom
{
    /// <summary>
    /// Hàng đèn lồng dưới đáy màn hình: lung linh nhẹ; khi quái lọt xuống thì đèn gần nhất tắt một lúc.
    /// </summary>
    public class LanternRow : MonoBehaviour
    {
        public static LanternRow Instance { get; private set; }

        [SerializeField] SpriteRenderer[] lanterns;
        [SerializeField] Light2D[] lights;
        [SerializeField] Sprite litSprite;
        [SerializeField] Sprite unlitSprite;
        [SerializeField] float baseIntensity = 1.1f;
        [SerializeField] float relightSeconds = 6f;

        float[] darkUntil;
        float[] phase;

        public int LitCount
        {
            get
            {
                int n = 0;
                if (darkUntil == null) return lanterns != null ? lanterns.Length : 0;
                foreach (var d in darkUntil)
                    if (Time.time >= d) n++;
                return n;
            }
        }

        void Awake()
        {
            Instance = this;
            int n = lanterns != null ? lanterns.Length : 0;
            darkUntil = new float[n];
            phase = new float[n];
            for (int i = 0; i < n; i++)
            {
                darkUntil[i] = -1f;
                phase[i] = Random.value * 10f;
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static void ExtinguishNear(float x)
        {
            if (Instance != null)
                Instance.Extinguish(x);
        }

        void Extinguish(float x)
        {
            if (lanterns == null || lanterns.Length == 0)
                return;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < lanterns.Length; i++)
            {
                if (Time.time < darkUntil[i])
                    continue;
                float d = Mathf.Abs(lanterns[i].transform.position.x - x);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }
            if (best >= 0)
                darkUntil[best] = Time.time + relightSeconds;
        }

        void Update()
        {
            if (lanterns == null)
                return;
            for (int i = 0; i < lanterns.Length; i++)
            {
                bool lit = Time.time >= darkUntil[i];
                if (lanterns[i] != null)
                    lanterns[i].sprite = lit ? litSprite : unlitSprite;
                if (lights != null && i < lights.Length && lights[i] != null)
                {
                    float flicker = 1f + 0.08f * Mathf.Sin(Time.time * 7.3f + phase[i]) + 0.05f * Mathf.Sin(Time.time * 13.1f + phase[i] * 2f);
                    lights[i].intensity = lit ? baseIntensity * flicker : 0f;
                }
            }
        }
    }
}
