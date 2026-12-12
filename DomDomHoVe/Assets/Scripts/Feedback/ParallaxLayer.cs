using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Lớp nền trôi ngang chậm và lặp vô hạn (các bản sao con đặt cạnh nhau, mỗi bản rộng tileWidth).
    /// Các lớp xa trôi chậm hơn lớp gần → cảm giác chiều sâu.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] float speed = 0.2f;
        [SerializeField] float tileWidth = 20f;
        [SerializeField] float bobAmplitude;
        [SerializeField] float bobSpeed = 0.3f;

        float offset;
        Vector3 basePos;

        public float Speed => speed;

        void Awake()
        {
            basePos = transform.localPosition;
        }

        void Update()
        {
            offset = Mathf.Repeat(offset + speed * Time.deltaTime, tileWidth);
            float y = bobAmplitude > 0f ? Mathf.Sin(Time.time * bobSpeed) * bobAmplitude : 0f;
            transform.localPosition = basePos + new Vector3(-offset, y, 0f);
        }
    }
}
