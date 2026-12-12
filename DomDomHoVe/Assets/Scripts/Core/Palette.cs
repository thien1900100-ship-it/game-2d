using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Nguồn màu duy nhất của game (art bible). Mọi sprite, UI, hạt, ánh sáng đều lấy màu từ đây.
    /// </summary>
    public static class Palette
    {
        public static readonly Color NightSky = Hex(0x0E1430);    // Nền trời – Đêm chàm
        public static readonly Color FarForest = Hex(0x1B2550);   // Rừng xa – Rừng nửa đêm
        public static readonly Color NightLeaf = Hex(0x1F3B4D);   // Rừng gần – Lá đêm
        public static readonly Color Firefly = Hex(0xFFD84A);     // Nhân vật chính – Ánh đom đóm
        public static readonly Color Mint = Hex(0x7CF5C8);        // Đạn người chơi – Bạc hà sáng
        public static readonly Color MothViolet = Hex(0x8E5BD6);  // Quái chính – Tím bướm đêm
        public static readonly Color ThornRose = Hex(0xE0457B);   // Quái nhanh / đạn quái – Hồng gai
        public static readonly Color TarSlate = Hex(0x4E5D94);    // Quái trâu – Xanh hắc ín
        public static readonly Color Abyss = Hex(0x070A1A);       // Viền / bóng – Vực tối
        public static readonly Color Paper = Hex(0xF3EBD3);       // Chữ / giao diện – Giấy đèn lồng
        public static readonly Color Lantern = Hex(0xFF9F3A);     // Điểm nhấn – Cam đèn lồng
        public static readonly Color Moonlight = Hex(0xC9D6FF);   // Ánh trăng (màu đèn toàn cảnh)

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.Lerp(a, b, t);
        }

        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }
    }
}
