using UnityEngine;

namespace DomDom
{
    /// <summary>Các kiểu bắn dùng chung cho quái và trùm.</summary>
    public static class BulletPatterns
    {
        public static Bullet Fire(GameObject prefab, Vector2 position, Vector2 direction, float speed, float damage = 1f)
        {
            if (prefab == null)
                return null;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            var go = PoolManager.Spawn(prefab, position, Quaternion.Euler(0f, 0f, angle));
            var bullet = go.GetComponent<Bullet>();
            bullet.Fire(direction, speed, damage);
            return bullet;
        }

        /// <summary>Bắn hình quạt gồm count viên, mỗi viên cách nhau stepDegrees.</summary>
        public static void Fan(GameObject prefab, Vector2 position, Vector2 centerDirection, int count, float stepDegrees, float speed)
        {
            float start = -(count - 1) * 0.5f * stepDegrees;
            for (int i = 0; i < count; i++)
                Fire(prefab, position, Rotate(centerDirection, start + i * stepDegrees), speed);
        }

        /// <summary>Bắn vòng tròn count viên, lệch góc offsetDegrees.</summary>
        public static void Ring(GameObject prefab, Vector2 position, int count, float offsetDegrees, float speed)
        {
            float step = 360f / count;
            for (int i = 0; i < count; i++)
                Fire(prefab, position, Rotate(Vector2.down, offsetDegrees + i * step), speed);
        }

        public static Vector2 AimAtPlayer(Vector2 from)
        {
            var player = PlayerController.Instance;
            if (player == null)
                return Vector2.down;
            var d = (Vector2)player.transform.position - from;
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.down;
        }

        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r);
            float s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
