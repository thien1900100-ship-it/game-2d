using UnityEngine;
using static DomDom.EditorTools.Sd;

namespace DomDom.EditorTools
{
    /// <summary>
    /// Bản vẽ từng sprite của game (tọa độ điểm ảnh, gốc ở góc dưới trái). Mọi màu đều lấy từ Palette.
    /// </summary>
    public static class SpriteLibrary
    {
        static Color Body => Palette.Mix(Palette.FarForest, Palette.MothViolet, 0.2f);
        static Color DarkBody => Palette.Mix(Palette.FarForest, Palette.Abyss, 0.35f);

        // ------------------------------------------------------------------ Lumi (người chơi)

        public static SpriteCanvas Player()
        {
            var c = new SpriteCanvas(160, 160);
            SpriteCanvas.Sdf abdomen = p => Ellipse(p, V(80, 58), 23, 30);
            SpriteCanvas.Sdf wings = p => Union(Ellipse(p, V(50, 98), 31, 17, 30), Ellipse(p, V(110, 98), 31, 17, -30));
            SpriteCanvas.Sdf bodyShape = p => Union(
                Circle(p, V(80, 114), 15),
                Ellipse(p, V(80, 93), 15, 13),
                abdomen(p),
                Capsule(p, V(75, 126), V(63, 146), 2.5f),
                Capsule(p, V(85, 126), V(97, 146), 2.5f),
                Circle(p, V(63, 146), 5),
                Circle(p, V(97, 146), 5));

            c.Glow(abdomen, Palette.Firefly, 30, 0.45f);
            c.Outline(wings, 3, Palette.WithAlpha(Palette.Abyss, 0.85f));
            c.Fill(wings, Palette.WithAlpha(Palette.Mint, 0.6f));
            c.Fill(p => Union(Ellipse(p, V(46, 101), 18, 7, 30), Ellipse(p, V(114, 101), 18, 7, -30)), Palette.WithAlpha(Palette.Paper, 0.35f));
            c.Outline(bodyShape, 4, Palette.Abyss);
            c.Fill(p => Union(Circle(p, V(80, 114), 15), Ellipse(p, V(80, 93), 15, 13),
                Capsule(p, V(75, 126), V(63, 146), 2.5f), Capsule(p, V(85, 126), V(97, 146), 2.5f)), Body);
            c.Fill(abdomen, Palette.Firefly);
            c.Fill(p => Intersect(abdomen(p), Box(p, V(80, 80), V(30, 4))), Palette.Lantern);
            c.Fill(p => Intersect(abdomen(p), Box(p, V(80, 70), V(30, 2.5f))), Palette.Mix(Palette.Firefly, Palette.Lantern, 0.5f));
            c.Fill(p => Ellipse(p, V(72, 60), 6, 11, -10), Palette.WithAlpha(Palette.Paper, 0.7f));
            c.Fill(p => Union(Circle(p, V(63, 146), 5), Circle(p, V(97, 146), 5)), Palette.Firefly);
            c.Fill(p => Union(Circle(p, V(74, 117), 4.5f), Circle(p, V(86, 117), 4.5f)), Palette.Paper);
            c.Fill(p => Union(Circle(p, V(74, 118.5f), 2.2f), Circle(p, V(86, 118.5f), 2.2f)), Palette.Abyss);
            return c;
        }

        public static SpriteCanvas ShieldBubble()
        {
            var c = new SpriteCanvas(160, 160);
            c.Fill(p => Circle(p, V(80, 80), 70), Palette.WithAlpha(Palette.Mint, 0.12f));
            c.Glow(p => Ring(p, V(80, 80), 70, 2.5f), Palette.Mint, 8, 0.6f);
            c.Fill(p => Ring(p, V(80, 80), 70, 2.5f), Palette.WithAlpha(Palette.Mint, 0.9f));
            c.Fill(p => Intersect(Ring(p, V(80, 80), 60, 3f), Box(p, V(52, 112), V(22, 18))), Palette.WithAlpha(Palette.Paper, 0.6f));
            return c;
        }

        // ------------------------------------------------------------------ Quái

        public static SpriteCanvas AshMoth()
        {
            var c = new SpriteCanvas(160, 128);
            SpriteCanvas.Sdf upper = p => Union(Ellipse(p, V(46, 76), 40, 25, 22), Ellipse(p, V(114, 76), 40, 25, -22));
            SpriteCanvas.Sdf lower = p => Union(Ellipse(p, V(56, 46), 26, 18, -22), Ellipse(p, V(104, 46), 26, 18, 22));
            SpriteCanvas.Sdf body = p => Union(Ellipse(p, V(80, 68), 11, 34), Circle(p, V(80, 34), 12),
                Capsule(p, V(76, 26), V(66, 9), 2), Capsule(p, V(84, 26), V(94, 9), 2),
                Circle(p, V(66, 9), 3.5f), Circle(p, V(94, 9), 3.5f));

            c.Outline(p => Union(upper(p), lower(p), body(p)), 4, Palette.Abyss);
            c.Fill(lower, Palette.Mix(Palette.MothViolet, Palette.Abyss, 0.3f));
            c.Fill(upper, Palette.MothViolet);
            c.Fill(p => Union(Ellipse(p, V(42, 84), 26, 9, 22), Ellipse(p, V(118, 84), 26, 9, -22)), Palette.Mix(Palette.MothViolet, Palette.Paper, 0.2f));
            c.Fill(p => Union(Circle(p, V(46, 76), 10), Circle(p, V(114, 76), 10)), Palette.Abyss);
            c.Fill(p => Union(Circle(p, V(46, 76), 5.5f), Circle(p, V(114, 76), 5.5f)), Palette.ThornRose);
            c.Fill(body, DarkBody);
            for (int i = 0; i < 3; i++)
            {
                float y = 80 - i * 11;
                c.Fill(p => Intersect(Ellipse(p, V(80, 68), 11, 34), Box(p, V(80, y), V(14, 1.8f))), Palette.Mix(Palette.MothViolet, Palette.Abyss, 0.4f));
            }
            c.Glow(p => Union(Circle(p, V(75, 31), 3.5f), Circle(p, V(85, 31), 3.5f)), Palette.ThornRose, 5, 0.5f);
            c.Fill(p => Union(Circle(p, V(75, 31), 3.5f), Circle(p, V(85, 31), 3.5f)), Palette.ThornRose);
            return c;
        }

        public static SpriteCanvas ThornMoth()
        {
            var c = new SpriteCanvas(128, 128);
            var left = new[] { V(62, 76), V(10, 112), V(26, 72), V(4, 40), V(58, 54) };
            var right = MirrorX(left, 128);
            var leftInner = new[] { V(56, 72), V(22, 96), V(32, 70), V(18, 50), V(54, 58) };
            var rightInner = MirrorX(leftInner, 128);
            SpriteCanvas.Sdf wings = p => Union(Polygon(p, left), Polygon(p, right));
            SpriteCanvas.Sdf body = p => Union(Ellipse(p, V(64, 64), 9, 30), Circle(p, V(64, 34), 10),
                Capsule(p, V(60, 26), V(50, 12), 2), Capsule(p, V(68, 26), V(78, 12), 2));

            c.Outline(p => Union(wings(p), body(p)), 4, Palette.Abyss);
            c.Fill(wings, Palette.ThornRose);
            c.Fill(p => Union(Polygon(p, leftInner), Polygon(p, rightInner)), Palette.Mix(Palette.ThornRose, Palette.Abyss, 0.35f));
            c.Fill(p => Union(Circle(p, V(34, 74), 4), Circle(p, V(94, 74), 4)), Palette.Firefly);
            c.Fill(body, DarkBody);
            c.Glow(p => Union(Circle(p, V(60, 32), 3), Circle(p, V(68, 32), 3)), Palette.Firefly, 4, 0.5f);
            c.Fill(p => Union(Circle(p, V(60, 32), 3), Circle(p, V(68, 32), 3)), Palette.Firefly);
            return c;
        }

        public static SpriteCanvas TarBeetle()
        {
            var c = new SpriteCanvas(144, 144);
            SpriteCanvas.Sdf legs = p => Union(
                Capsule(p, V(40, 92), V(12, 108), 4), Capsule(p, V(36, 72), V(8, 72), 4), Capsule(p, V(42, 52), V(14, 38), 4),
                Capsule(p, V(104, 92), V(132, 108), 4), Capsule(p, V(108, 72), V(136, 72), 4), Capsule(p, V(102, 52), V(130, 38), 4));
            SpriteCanvas.Sdf head = p => Union(Ellipse(p, V(72, 30), 24, 16),
                Capsule(p, V(62, 20), V(55, 7), 4), Capsule(p, V(82, 20), V(89, 7), 4));
            SpriteCanvas.Sdf shell = p => Ellipse(p, V(72, 82), 50, 54);

            c.Outline(p => Union(legs(p), head(p), shell(p)), 4, Palette.Abyss);
            c.Fill(legs, DarkBody);
            c.Fill(head, DarkBody);
            c.Fill(shell, Palette.TarSlate);
            c.Fill(p => Intersect(shell(p), Capsule(p, V(72, 140), V(72, 28), 2.5f)), Palette.Abyss);
            c.Fill(p => Union(Circle(p, V(50, 78), 7), Circle(p, V(94, 78), 7), Circle(p, V(58, 52), 5), Circle(p, V(86, 52), 5), Circle(p, V(54, 108), 5), Circle(p, V(90, 108), 5)),
                Palette.Mix(Palette.TarSlate, Palette.Abyss, 0.45f));
            c.Fill(p => Ellipse(p, V(50, 106), 12, 20, 25), Palette.WithAlpha(Palette.Mix(Palette.TarSlate, Palette.Paper, 0.45f), 0.6f));
            c.Glow(p => Union(Circle(p, V(64, 28), 3), Circle(p, V(80, 28), 3)), Palette.ThornRose, 4, 0.5f);
            c.Fill(p => Union(Circle(p, V(64, 28), 3), Circle(p, V(80, 28), 3)), Palette.ThornRose);
            return c;
        }

        public static SpriteCanvas MothQueen()
        {
            var c = new SpriteCanvas(320, 256);
            SpriteCanvas.Sdf upper = p => Union(Ellipse(p, V(92, 150), 92, 62, 22), Ellipse(p, V(228, 150), 92, 62, -22));
            SpriteCanvas.Sdf lower = p => Union(Ellipse(p, V(110, 86), 64, 44, -24), Ellipse(p, V(210, 86), 64, 44, 24));
            var tailL = new[] { V(92, 66), V(80, 6), V(122, 50) };
            var tailR = MirrorX(tailL, 320);
            SpriteCanvas.Sdf tails = p => Union(Polygon(p, tailL), Polygon(p, tailR));
            var crown = new[] { V(140, 196), V(146, 228), V(154, 206), V(160, 238), V(166, 206), V(174, 228), V(180, 196) };
            SpriteCanvas.Sdf body = p => Union(Ellipse(p, V(160, 128), 22, 72), Circle(p, V(160, 60), 24),
                Capsule(p, V(152, 42), V(128, 10), 3), Capsule(p, V(168, 42), V(192, 10), 3),
                Circle(p, V(128, 10), 6), Circle(p, V(192, 10), 6), Polygon(p, crown));

            c.Glow(p => Union(upper(p), lower(p)), Palette.MothViolet, 12, 0.25f);
            c.Outline(p => Union(upper(p), lower(p), tails(p), body(p)), 5, Palette.Abyss);
            c.Fill(tails, Palette.ThornRose);
            c.Fill(lower, Palette.Mix(Palette.MothViolet, Palette.ThornRose, 0.35f));
            c.Fill(upper, Palette.MothViolet);
            c.Fill(p => Union(Ellipse(p, V(84, 176), 64, 16, 22), Ellipse(p, V(236, 176), 64, 16, -22)), Palette.Mix(Palette.MothViolet, Palette.Paper, 0.2f));
            c.Fill(p => Union(Ring(p, V(84, 152), 26, 6), Ring(p, V(236, 152), 26, 6)), Palette.ThornRose);
            c.Glow(p => Union(Circle(p, V(84, 152), 12), Circle(p, V(236, 152), 12)), Palette.Firefly, 10, 0.55f);
            c.Fill(p => Union(Circle(p, V(84, 152), 12), Circle(p, V(236, 152), 12)), Palette.Firefly);
            c.Fill(p => Union(Circle(p, V(84, 152), 5), Circle(p, V(236, 152), 5)), Palette.Abyss);
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                var a = Vector2.Lerp(V(22, 168), V(120, 204), t);
                var b = Vector2.Lerp(V(298, 168), V(200, 204), t);
                c.Fill(p => Union(Circle(p, a, 4), Circle(p, b, 4)), Palette.WithAlpha(Palette.Paper, 0.55f));
            }
            c.Fill(body, DarkBody);
            for (int i = 0; i < 4; i++)
            {
                float y = 168 - i * 22;
                c.Fill(p => Intersect(Ellipse(p, V(160, 128), 22, 72), Box(p, V(160, y), V(26, 2.5f))), Palette.ThornRose);
            }
            c.Fill(p => Polygon(p, crown), Palette.Lantern);
            c.Fill(p => Union(Circle(p, V(160, 214), 4), Circle(p, V(146, 208), 3), Circle(p, V(174, 208), 3)), Palette.Firefly);
            c.Fill(p => Union(Circle(p, V(128, 10), 6), Circle(p, V(192, 10), 6)), Palette.Firefly);
            c.Glow(p => Union(Circle(p, V(149, 56), 7), Circle(p, V(171, 56), 7)), Palette.ThornRose, 8, 0.6f);
            c.Fill(p => Union(Circle(p, V(149, 56), 7), Circle(p, V(171, 56), 7)), Palette.ThornRose);
            c.Fill(p => Union(Circle(p, V(147, 58), 2.5f), Circle(p, V(169, 58), 2.5f)), Palette.Paper);
            return c;
        }

        // ------------------------------------------------------------------ Đạn

        public static SpriteCanvas PlayerBullet()
        {
            var c = new SpriteCanvas(24, 64);
            SpriteCanvas.Sdf shape = p => Capsule(p, V(12, 13), V(12, 51), 6);
            c.Glow(shape, Palette.Mint, 6, 0.5f);
            c.Fill(shape, Palette.Mint);
            c.Fill(p => Capsule(p, V(12, 16), V(12, 50), 3), Palette.Mix(Palette.Mint, Palette.Paper, 0.7f));
            return c;
        }

        public static SpriteCanvas Orb(Color rim, int size)
        {
            var c = new SpriteCanvas(size, size);
            float h = size * 0.5f;
            float r = size * 0.28f;
            c.Glow(p => Circle(p, V(h, h), r), rim, size * 0.2f, 0.55f);
            c.Fill(p => Circle(p, V(h, h), r), rim);
            c.Fill(p => Circle(p, V(h, h), r * 0.55f), Palette.Abyss);
            c.Fill(p => Circle(p, V(h - r * 0.3f, h + r * 0.3f), r * 0.18f), Palette.Paper);
            return c;
        }

        // ------------------------------------------------------------------ Vật phẩm

        public static SpriteCanvas LightDrop()
        {
            var c = new SpriteCanvas(48, 48);
            SpriteCanvas.Sdf shape = p => Union(Circle(p, V(24, 19), 11), Polygon(p, new[] { V(13.5f, 22), V(24, 42), V(34.5f, 22) }));
            c.Glow(shape, Palette.Lantern, 7, 0.5f);
            c.Outline(shape, 2, Palette.Abyss);
            c.Fill(shape, Palette.Lantern);
            c.Fill(p => Ellipse(p, V(20, 21), 4, 6, -15), Palette.Firefly);
            return c;
        }

        static SpriteCanvas.Sdf HeartShape(float s, Vector2 o)
        {
            return p => Union(Circle(p, o + V(-9, 6) * s, 13 * s), Circle(p, o + V(9, 6) * s, 13 * s),
                Polygon(p, new[] { o + V(-21, 1) * s, o + V(0, -22) * s, o + V(21, 1) * s }));
        }

        public static SpriteCanvas Heart(bool glow)
        {
            var c = new SpriteCanvas(64, 64);
            var shape = HeartShape(1f, V(32, 34));
            if (glow)
                c.Glow(shape, Palette.ThornRose, 8, 0.45f);
            c.Outline(shape, 3, Palette.Abyss);
            c.Fill(shape, Palette.ThornRose);
            c.Fill(p => Ellipse(p, V(23, 42), 5, 7, 30), Palette.WithAlpha(Palette.Paper, 0.7f));
            return c;
        }

        public static SpriteCanvas HeartEmpty()
        {
            var c = new SpriteCanvas(64, 64);
            var shape = HeartShape(1f, V(32, 34));
            c.Outline(shape, 3, Palette.Abyss);
            c.Fill(shape, Palette.Mix(Palette.FarForest, Palette.ThornRose, 0.25f));
            c.Fill(p => Subtract(shape(p), shape(p) + 4f), Palette.WithAlpha(Palette.ThornRose, 0.5f));
            return c;
        }

        public static SpriteCanvas Shield()
        {
            var c = new SpriteCanvas(64, 64);
            SpriteCanvas.Sdf shape = p => Circle(p, V(32, 32), 22);
            c.Glow(shape, Palette.Mint, 8, 0.4f);
            c.Outline(shape, 2.5f, Palette.Abyss);
            c.Fill(shape, Palette.Mix(Palette.FarForest, Palette.Mint, 0.35f));
            c.Fill(p => Ring(p, V(32, 32), 18, 3), Palette.Mint);
            c.Fill(p => Polygon(p, new[] { V(22, 40), V(32, 44), V(42, 40), V(40, 26), V(32, 18), V(24, 26) }), Palette.Mint);
            c.Fill(p => Ellipse(p, V(27, 36), 3, 5, 25), Palette.Paper);
            return c;
        }

        public static SpriteCanvas TripleShot()
        {
            var c = new SpriteCanvas(64, 64);
            SpriteCanvas.Sdf badge = p => Box(p, V(32, 32), V(23, 23), 10);
            c.Glow(badge, Palette.Firefly, 7, 0.35f);
            c.Outline(badge, 3, Palette.Firefly);
            c.Fill(badge, Palette.FarForest);
            c.Fill(p => Union(Capsule(p, V(32, 18), V(32, 46), 4), Capsule(p, V(24, 18), V(17, 44), 4), Capsule(p, V(40, 18), V(47, 44), 4)), Palette.Mint);
            return c;
        }

        // ------------------------------------------------------------------ UI và tiện ích

        public static SpriteCanvas RoundedPanel()
        {
            var c = new SpriteCanvas(96, 96);
            c.Fill(p => Box(p, V(48, 48), V(46, 46), 28), Palette.Paper.WhiteKey());
            return c;
        }

        public static SpriteCanvas WhitePixel()
        {
            var c = new SpriteCanvas(8, 8);
            c.Fill(p => -10f, Palette.Paper.WhiteKey());
            return c;
        }

        public static SpriteCanvas SoftDot()
        {
            var c = new SpriteCanvas(64, 64);
            c.Glow(p => Circle(p, V(32, 32), 4), Palette.Paper.WhiteKey(), 28, 1f);
            return c;
        }

        // ------------------------------------------------------------------ Nền

        public static SpriteCanvas SkyGradient()
        {
            var c = new SpriteCanvas(8, 256);
            c.VerticalGradient(Palette.Mix(Palette.FarForest, Palette.Lantern, 0.12f), Palette.NightSky);
            return c;
        }

        public static SpriteCanvas Moon()
        {
            var c = new SpriteCanvas(192, 192);
            SpriteCanvas.Sdf disc = p => Circle(p, V(96, 96), 40);
            c.Glow(disc, Palette.Moonlight, 56, 0.35f);
            c.Fill(disc, Palette.Mix(Palette.Moonlight, Palette.Paper, 0.5f));
            c.Fill(p => Union(Circle(p, V(84, 108), 9), Circle(p, V(108, 88), 6), Circle(p, V(90, 80), 4), Circle(p, V(110, 110), 3.5f)),
                Palette.WithAlpha(Palette.Mix(Palette.Moonlight, Palette.FarForest, 0.3f), 0.55f));
            return c;
        }

        public static SpriteCanvas Stars(int seed)
        {
            var c = new SpriteCanvas(512, 512);
            var rng = new System.Random(seed);
            Color[] colors = { Palette.Paper, Palette.Moonlight, Palette.Firefly };
            for (int i = 0; i < 150; i++)
            {
                var pos = V((float)rng.NextDouble() * 512f, (float)rng.NextDouble() * 512f);
                float r = 0.6f + (float)rng.NextDouble() * 1.4f;
                var col = colors[rng.Next(colors.Length)];
                float a = 0.35f + (float)rng.NextDouble() * 0.6f;
                var area = SpriteCanvas.Around(pos, r + 8f);
                if (r > 1.6f)
                    c.Glow(p => Circle(p, pos, r), col, 6, 0.35f * a, area);
                c.Fill(p => Circle(p, pos, r), Palette.WithAlpha(col, a), 1.2f, area);
            }
            return c;
        }

        static float Noise1(float x, int seed)
        {
            return Mathf.PerlinNoise(x, seed * 0.37f);
        }

        /// <summary>Dải đồi rừng xa, lặp liền mạch theo chiều ngang.</summary>
        public static SpriteCanvas FarForest()
        {
            const int w = 1024;
            var c = new SpriteCanvas(w, 220);
            var color = Palette.FarForest;
            int count = w / 48;
            var hillsList = new System.Collections.Generic.List<Vector3>();
            for (int k = 0; k < count; k++)
            {
                float cy = 70f + Noise1(k * 0.6f, 3) * 70f;
                float r = 40f + Noise1(k * 0.9f, 5) * 30f;
                for (int o = -1; o <= 1; o++)
                    hillsList.Add(new Vector3(k * 48f + o * w, cy, r));
            }
            var hillArr = hillsList.ToArray();
            SpriteCanvas.Sdf hills = p =>
            {
                float d = p.y - 70f;
                foreach (var hl in hillArr)
                {
                    if (Mathf.Abs(p.x - hl.x) > hl.z + 4f)
                        continue;
                    d = Mathf.Min(d, Circle(p, V(hl.x, hl.y), hl.z));
                }
                return d;
            };
            c.Fill(hills, color);
            var rng = new System.Random(9);
            for (int i = 0; i < 14; i++)
            {
                var pos = V((float)rng.NextDouble() * w, 20f + (float)rng.NextDouble() * 50f);
                var area = SpriteCanvas.Around(pos, 9f);
                c.Glow(p => Circle(p, pos, 1.6f), Palette.Lantern, 6, 0.5f, area);
                c.Fill(p => Circle(p, pos, 1.6f), Palette.Lantern, 1.2f, area);
            }
            return c;
        }

        public static SpriteCanvas Mist()
        {
            const int w = 1024;
            var c = new SpriteCanvas(w, 128);
            var rng = new System.Random(13);
            for (int i = 0; i < 12; i++)
            {
                float x = (float)rng.NextDouble() * w;
                float y = 40f + (float)rng.NextDouble() * 50f;
                float rx = 90f + (float)rng.NextDouble() * 90f;
                for (int o = -1; o <= 1; o++)
                {
                    var center = V(x + o * w, y);
                    c.Glow(p => Ellipse(p, center, rx, 14f), Palette.Moonlight, 26f, 0.12f);
                }
            }
            return c;
        }

        /// <summary>Dải rừng thông gần, lặp liền mạch theo chiều ngang.</summary>
        public static SpriteCanvas NearForest()
        {
            const int w = 1024;
            const int h = 256;
            var c = new SpriteCanvas(w, h);
            var rng = new System.Random(17);
            var trees = new System.Collections.Generic.List<Vector3>();
            for (float x = 10f; x < w; x += 46f + (float)rng.NextDouble() * 40f)
                trees.Add(new Vector3(x, 110f + (float)rng.NextDouble() * 120f, 26f + (float)rng.NextDouble() * 18f));

            var bushList = new System.Collections.Generic.List<Vector2>();
            for (int k = 0; k < w / 30 + 1; k++)
            {
                float by = 40f + Noise1(k * 0.7f, 21) * 18f;
                bushList.Add(V(k * 30f, by));
                bushList.Add(V(k * 30f - w, by));
                bushList.Add(V(k * 30f + w, by));
            }
            var bushes = bushList.ToArray();
            SpriteCanvas.Sdf forest = p =>
            {
                float d = p.y - 44f;
                foreach (var t in trees)
                {
                    for (int o = -1; o <= 1; o++)
                    {
                        float tx = t.x + o * w;
                        if (Mathf.Abs(p.x - tx) > t.z * 1.6f)
                            continue;
                        for (int tier = 0; tier < 3; tier++)
                        {
                            float top = t.y - tier * (t.y - 40f) * 0.28f;
                            float half = t.z * (0.65f + tier * 0.3f);
                            float baseY = top - (t.y - 40f) * 0.42f;
                            d = Mathf.Min(d, Polygon(p, new[] { V(tx - half, baseY), V(tx, top), V(tx + half, baseY) }));
                        }
                    }
                }
                foreach (var b in bushes)
                {
                    if (Mathf.Abs(p.x - b.x) > 26f)
                        continue;
                    d = Mathf.Min(d, Circle(p, b, 22f));
                }
                return d;
            };
            c.Fill(forest, Palette.Mix(Palette.NightLeaf, Palette.Abyss, 0.2f));
            c.Fill(p => Box(p, V(w * 0.5f, 10f), V(w, 26f)), Palette.WithAlpha(Palette.Abyss, 0.55f), 30f);
            return c;
        }

        public static SpriteCanvas Lantern(bool lit)
        {
            var c = new SpriteCanvas(64, 96);
            var bodyColor = lit ? Palette.Lantern : Palette.Mix(Palette.Lantern, Palette.Abyss, 0.7f);
            SpriteCanvas.Sdf body = p => Box(p, V(32, 52), V(20, 24), 12);
            if (lit)
                c.Glow(body, Palette.Lantern, 12, 0.4f);
            c.Fill(p => Capsule(p, V(32, 96), V(32, 78), 1.5f), Palette.Abyss);
            c.Fill(p => Box(p, V(32, 78), V(12, 3), 1.5f), Palette.Abyss);
            c.Fill(p => Box(p, V(32, 26), V(10, 3), 1.5f), Palette.Abyss);
            c.Outline(body, 2.5f, Palette.Abyss);
            c.Fill(body, bodyColor);
            if (lit)
                c.Fill(p => Ellipse(p, V(32, 52), 10, 15), Palette.Firefly);
            c.Fill(p => Intersect(body(p), Union(Box(p, V(22, 52), V(1.4f, 30)), Box(p, V(42, 52), V(1.4f, 30)))),
                Palette.Mix(bodyColor, Palette.Abyss, 0.35f));
            c.Fill(p => Capsule(p, V(32, 22), V(32, 6), 2), Palette.ThornRose);
            return c;
        }

        /// <summary>Màu trắng tinh (khóa màu) cho sprite UI dùng để nhuộm bằng Image.color.</summary>
        static Color WhiteKey(this Color _) => new Color(1f, 1f, 1f, 1f);
    }
}
