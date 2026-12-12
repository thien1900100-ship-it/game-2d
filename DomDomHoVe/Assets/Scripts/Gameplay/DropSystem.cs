using UnityEngine;

namespace DomDom
{
    /// <summary>Rơi Giọt Sáng và vật phẩm khi quái chết (bảng tỉ lệ ở mục 2.3).</summary>
    public class DropSystem : MonoBehaviour
    {
        public static DropSystem Instance { get; private set; }

        [SerializeField] GameObject lightDropPrefab;
        [SerializeField] GameObject heartPrefab;
        [SerializeField] GameObject shieldPrefab;
        [SerializeField] GameObject tripleShotPrefab;

        [SerializeField, Range(0f, 1f)] float heartChance = 0.06f;
        [SerializeField, Range(0f, 1f)] float shieldChance = 0.04f;
        [SerializeField, Range(0f, 1f)] float tripleShotChance = 0.05f;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static void DropFrom(Vector2 position, int lightDrops, bool allowPowerUps)
        {
            if (Instance != null)
                Instance.Drop(position, lightDrops, allowPowerUps);
        }

        public void Drop(Vector2 position, int lightDrops, bool allowPowerUps)
        {
            for (int i = 0; i < lightDrops; i++)
            {
                var dir = BulletPatterns.Rotate(Vector2.up, Random.Range(-70f, 70f));
                Spawn(PickupType.LightDrop, position + Random.insideUnitCircle * 0.2f, dir * Random.Range(1.5f, 3.2f));
            }

            if (!allowPowerUps)
                return;
            float r = Random.value;
            if (r < heartChance)
                Spawn(PickupType.Heart, position, Vector2.up * 1.5f);
            else if (r < heartChance + shieldChance)
                Spawn(PickupType.Shield, position, Vector2.up * 1.5f);
            else if (r < heartChance + shieldChance + tripleShotChance)
                Spawn(PickupType.TripleShot, position, Vector2.up * 1.5f);
        }

        public Pickup Spawn(PickupType type, Vector2 position, Vector2 velocity)
        {
            var prefab = PrefabFor(type);
            if (prefab == null)
                return null;
            var pickup = PoolManager.Spawn<Pickup>(prefab, position);
            pickup.Launch(velocity);
            return pickup;
        }

        GameObject PrefabFor(PickupType type)
        {
            switch (type)
            {
                case PickupType.Heart: return heartPrefab;
                case PickupType.Shield: return shieldPrefab;
                case PickupType.TripleShot: return tripleShotPrefab;
                default: return lightDropPrefab;
            }
        }
    }
}
