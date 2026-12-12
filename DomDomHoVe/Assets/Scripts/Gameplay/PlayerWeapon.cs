using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Vũ khí của Lumi. Sát thương, tốc độ bắn, số tia và nam châm tăng theo cấp nâng cấp ở Kho Trang Bị.
    /// </summary>
    public class PlayerWeapon : MonoBehaviour
    {
        public const int MaxDamageLevel = 5;
        public const int MaxFireRateLevel = 5;
        public const int MaxSpreadLevel = 3;
        public const int MaxMagnetLevel = 3;
        public const float BaseFireInterval = 0.22f;
        public const float FireRateStep = 0.86f;
        public const float TripleShotDuration = 8f;

        static readonly int[] RaysBySpread = { 1, 2, 3, 5 };
        static readonly float[] MagnetByLevel = { 1.2f, 2.2f, 3.2f, 4.5f };

        [SerializeField] GameObject bulletPrefab;
        [SerializeField] Transform muzzle;
        [SerializeField] float bulletSpeed = 14f;
        [SerializeField] float raySpacingDegrees = 7f;

        public int DamageLevel { get; private set; }
        public int FireRateLevel { get; private set; }
        public int SpreadLevel { get; private set; }
        public int MagnetLevel { get; private set; }
        public float TripleShotTimeLeft => tripleTimer;

        public float Damage => 1f + 0.5f * DamageLevel;
        public float FireInterval => BaseFireInterval * Mathf.Pow(FireRateStep, FireRateLevel);
        public int Rays => RaysBySpread[SpreadLevel] + (tripleTimer > 0f ? 2 : 0);
        public float MagnetRadius => MagnetByLevel[MagnetLevel];
        public GameObject BulletPrefab => bulletPrefab;

        float cooldown;
        float tripleTimer;

        public void ResetForRun()
        {
            DamageLevel = 0;
            FireRateLevel = 0;
            SpreadLevel = 0;
            MagnetLevel = 0;
            cooldown = 0f;
            tripleTimer = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (cooldown > 0f)
                cooldown -= dt;
            if (tripleTimer > 0f)
                tripleTimer -= dt;
        }

        public bool TryFire()
        {
            if (cooldown > 0f || bulletPrefab == null)
                return false;
            cooldown = FireInterval;

            int n = Rays;
            Vector2 origin = muzzle != null ? (Vector2)muzzle.position : (Vector2)transform.position + Vector2.up * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float k = i - (n - 1) * 0.5f;
                var dir = BulletPatterns.Rotate(Vector2.up, -k * raySpacingDegrees);
                BulletPatterns.Fire(bulletPrefab, origin + new Vector2(k * 0.12f, 0f), dir, bulletSpeed, Damage);
            }
            AudioManager.Play(Sfx.Shoot, 0.35f);
            return true;
        }

        public void ActivateTripleShot()
        {
            tripleTimer = TripleShotDuration;
        }

        // ---------- Nâng cấp (gọi từ UpgradeShop) ----------

        public bool UpgradeDamage()
        {
            if (DamageLevel >= MaxDamageLevel) return false;
            DamageLevel++;
            return true;
        }

        public bool UpgradeFireRate()
        {
            if (FireRateLevel >= MaxFireRateLevel) return false;
            FireRateLevel++;
            return true;
        }

        public bool UpgradeSpread()
        {
            if (SpreadLevel >= MaxSpreadLevel) return false;
            SpreadLevel++;
            return true;
        }

        public bool UpgradeMagnet()
        {
            if (MagnetLevel >= MaxMagnetLevel) return false;
            MagnetLevel++;
            return true;
        }
    }
}
