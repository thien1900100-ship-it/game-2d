using TMPro;
using UnityEngine;

namespace DomDom
{
    /// <summary>Chữ "+n" bay lên ~0,8 đơn vị và mờ dần trong 0,6 giây rồi trả về pool.</summary>
    [RequireComponent(typeof(TextMeshPro))]
    public class FloatingText : MonoBehaviour
    {
        [SerializeField] float rise = 0.8f;
        [SerializeField] float duration = 0.6f;

        TextMeshPro text;
        Vector3 start;
        float t;
        Color color;
        float baseScale = 1f;

        void Awake()
        {
            text = GetComponent<TextMeshPro>();
        }

        public void Show(string value, Color c, float scale)
        {
            text.text = value;
            color = c;
            text.color = c;
            baseScale = scale;
            start = transform.position;
            t = 0f;
            transform.localScale = Vector3.one * scale * 0.6f;
        }

        void Update()
        {
            t += Time.deltaTime / duration;
            float e = Ease.OutCubic(t);
            transform.position = start + Vector3.up * rise * e;
            float pop = t < 0.25f ? Mathf.Lerp(0.6f, 1.15f, Ease.OutBack(t / 0.25f)) : Mathf.Lerp(1.15f, 1f, (t - 0.25f) / 0.75f);
            transform.localScale = Vector3.one * baseScale * pop;
            var c = color;
            c.a = 1f - Mathf.Clamp01((t - 0.4f) / 0.6f);
            text.color = c;
            if (t >= 1f)
                PoolManager.Despawn(gameObject);
        }
    }
}
