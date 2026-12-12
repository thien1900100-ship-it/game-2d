using UnityEngine;

namespace DomDom.EditorTools
{
    /// <summary>
    /// Bảng vẽ điểm ảnh dùng hàm khoảng cách có dấu (SDF): vẽ hình tròn, elip, đa giác, viên nang
    /// có khử răng cưa, viền và quầng sáng. Dùng để tạo toàn bộ sprite của game.
    /// </summary>
    public class SpriteCanvas
    {
        public delegate float Sdf(Vector2 p);

        public readonly int Width;
        public readonly int Height;
        readonly Color[] px;

        public SpriteCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            px = new Color[width * height];
        }

        public void Fill(Sdf sdf, Color color, float feather = 1.2f, RectInt? bounds = null)
        {
            Clip(bounds, out int x0, out int y0, out int x1, out int y1);
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                    float a = Mathf.Clamp01(0.5f - d / feather);
                    if (a > 0f)
                        Blend(y * Width + x, color, a * color.a);
                }
            }
        }

        /// <summary>Viền: tô hình nở rộng thêm width điểm ảnh.</summary>
        public void Outline(Sdf sdf, float width, Color color, RectInt? bounds = null)
        {
            Fill(p => sdf(p) - width, color, 1.2f, bounds);
        }

        /// <summary>Quầng sáng mờ dần ra ngoài hình trong bán kính radius.</summary>
        public void Glow(Sdf sdf, Color color, float radius, float strength, RectInt? bounds = null)
        {
            Clip(bounds, out int x0, out int y0, out int x1, out int y1);
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                    float a = d <= 0f ? strength : strength * Mathf.Pow(1f - Mathf.Clamp01(d / radius), 2f);
                    if (a > 0.001f)
                        Blend(y * Width + x, color, a * color.a);
                }
            }
        }

        void Clip(RectInt? bounds, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = 0;
            y0 = 0;
            x1 = Width;
            y1 = Height;
            if (bounds.HasValue)
            {
                var b = bounds.Value;
                x0 = Mathf.Clamp(b.xMin, 0, Width);
                y0 = Mathf.Clamp(b.yMin, 0, Height);
                x1 = Mathf.Clamp(b.xMax, 0, Width);
                y1 = Mathf.Clamp(b.yMax, 0, Height);
            }
        }

        /// <summary>Vùng vuông bao quanh tâm c với nửa cạnh r (để vẽ nhanh các hình nhỏ).</summary>
        public static RectInt Around(Vector2 c, float r)
        {
            int x = Mathf.FloorToInt(c.x - r);
            int y = Mathf.FloorToInt(c.y - r);
            int size = Mathf.CeilToInt(r * 2f) + 2;
            return new RectInt(x, y, size, size);
        }

        /// <summary>Tô dải màu dọc từ dưới (bottom) lên trên (top).</summary>
        public void VerticalGradient(Color bottom, Color top)
        {
            for (int y = 0; y < Height; y++)
            {
                var c = Color.Lerp(bottom, top, y / (float)(Height - 1));
                for (int x = 0; x < Width; x++)
                    px[y * Width + x] = c;
            }
        }

        void Blend(int i, Color c, float a)
        {
            var dst = px[i];
            float outA = a + dst.a * (1f - a);
            if (outA <= 0f)
                return;
            float r = (c.r * a + dst.r * dst.a * (1f - a)) / outA;
            float g = (c.g * a + dst.g * dst.a * (1f - a)) / outA;
            float b = (c.b * a + dst.b * dst.a * (1f - a)) / outA;
            px[i] = new Color(r, g, b, outA);
        }

        /// <summary>Bản trắng cùng hình dạng (dùng cho hiệu ứng nháy khi trúng đạn).</summary>
        public SpriteCanvas Silhouette(Color tint)
        {
            var s = new SpriteCanvas(Width, Height);
            for (int i = 0; i < px.Length; i++)
                s.px[i] = new Color(tint.r, tint.g, tint.b, px[i].a);
            return s;
        }

        public byte[] EncodePng()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            var bytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            return bytes;
        }
    }

    /// <summary>Các hàm khoảng cách có dấu (đơn vị: điểm ảnh, âm = bên trong hình).</summary>
    public static class Sd
    {
        public static float Circle(Vector2 p, Vector2 c, float r)
        {
            return (p - c).magnitude - r;
        }

        public static float Ellipse(Vector2 p, Vector2 c, float rx, float ry, float angleDeg = 0f)
        {
            var v = Rotate(p - c, -angleDeg);
            var q = new Vector2(v.x / rx, v.y / ry);
            float k = q.magnitude;
            return (k - 1f) * Mathf.Min(rx, ry);
        }

        public static float Box(Vector2 p, Vector2 c, Vector2 half, float radius = 0f)
        {
            var d = p - c;
            var q = new Vector2(Mathf.Abs(d.x), Mathf.Abs(d.y)) - half + new Vector2(radius, radius);
            var outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        public static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - r;
        }

        public static float Ring(Vector2 p, Vector2 c, float r, float halfThickness)
        {
            return Mathf.Abs((p - c).magnitude - r) - halfThickness;
        }

        /// <summary>Đa giác lồi hoặc lõm bất kỳ (theo Inigo Quilez).</summary>
        public static float Polygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                var e = v[j] - v[i];
                var w = p - v[i];
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                    s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        public static float Union(params float[] d)
        {
            float m = float.MaxValue;
            foreach (var x in d)
                m = Mathf.Min(m, x);
            return m;
        }

        public static float Subtract(float a, float b) => Mathf.Max(a, -b);
        public static float Intersect(float a, float b) => Mathf.Max(a, b);

        public static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(r);
            float s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public static Vector2[] MirrorX(Vector2[] v, float width)
        {
            var r = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
                r[v.Length - 1 - i] = new Vector2(width - v[i].x, v[i].y);
            return r;
        }

        public static Vector2 V(float x, float y) => new Vector2(x, y);
    }
}
