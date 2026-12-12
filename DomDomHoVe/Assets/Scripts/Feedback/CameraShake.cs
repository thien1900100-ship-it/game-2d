using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Rung màn hình bằng nhiễu Perlin quanh vị trí gốc của camera, chạy theo thời gian không scale
    /// (vẫn rung trong lúc khựng hình). Game màn hình cố định nên camera không đi theo nhân vật.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] float maxOffset = 0.6f;
        [SerializeField] float frequency = 22f;

        Vector3 basePosition;
        float amplitude;
        float timeLeft;
        float duration;
        float seed;

        public float CurrentAmplitude => timeLeft > 0f ? amplitude * (timeLeft / Mathf.Max(0.0001f, duration)) : 0f;

        void Awake()
        {
            basePosition = transform.localPosition;
            seed = Random.value * 100f;
        }

        public void Add(float amp, float seconds)
        {
            amplitude = Mathf.Min(maxOffset, Mathf.Max(CurrentAmplitude, amp));
            duration = Mathf.Max(seconds, 0.01f);
            timeLeft = duration;
        }

        void LateUpdate()
        {
            if (timeLeft <= 0f)
            {
                transform.localPosition = basePosition;
                return;
            }
            timeLeft -= Time.unscaledDeltaTime;
            float a = CurrentAmplitude;
            float t = Time.unscaledTime * frequency;
            var offset = new Vector3((Mathf.PerlinNoise(seed, t) - 0.5f) * 2f * a, (Mathf.PerlinNoise(seed + 37f, t) - 0.5f) * 2f * a, 0f);
            transform.localPosition = basePosition + offset;
        }
    }
}
