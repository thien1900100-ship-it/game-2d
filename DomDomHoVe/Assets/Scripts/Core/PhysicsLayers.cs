using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Chỉ số Layer dùng cho va chạm 2D và ma trận va chạm giữa chúng.
    /// GameBuilder tạo tên các layer này trong TagManager.
    /// </summary>
    public static class PhysicsLayers
    {
        public const int Player = 6;
        public const int PlayerBullet = 7;
        public const int Enemy = 8;
        public const int EnemyBullet = 9;
        public const int Pickup = 10;

        public static readonly string[] Names = { "Player", "PlayerBullet", "Enemy", "EnemyBullet", "Pickup" };
        public static readonly int[] Indices = { Player, PlayerBullet, Enemy, EnemyBullet, Pickup };

        /// <summary>Chỉ để lại các cặp va chạm có nghĩa (xem mục 5.6 tài liệu thiết kế).</summary>
        public static void ApplyCollisionMatrix()
        {
            foreach (var a in Indices)
            {
                foreach (var b in Indices)
                    Physics2D.IgnoreLayerCollision(a, b, !ShouldCollide(a, b));
            }
        }

        public static bool ShouldCollide(int a, int b)
        {
            return Pair(a, b, Player, EnemyBullet)
                || Pair(a, b, Player, Enemy)
                || Pair(a, b, Player, Pickup)
                || Pair(a, b, PlayerBullet, Enemy);
        }

        static bool Pair(int a, int b, int x, int y)
        {
            return (a == x && b == y) || (a == y && b == x);
        }
    }
}
