using UnityEngine;

namespace DomDom
{
    /// <summary>Kích thước vùng nhìn của camera trực giao (đơn vị thế giới).</summary>
    public static class CameraBounds
    {
        public const float DefaultHalfHeight = 5.4f;

        public static float HalfHeight
        {
            get
            {
                var cam = Camera.main;
                return cam != null ? cam.orthographicSize : DefaultHalfHeight;
            }
        }

        public static float HalfWidth
        {
            get
            {
                var cam = Camera.main;
                if (cam == null)
                    return DefaultHalfHeight * 16f / 9f;
                float aspect = cam.aspect > 0.1f ? cam.aspect : 16f / 9f;
                return cam.orthographicSize * aspect;
            }
        }
    }
}
