using System.Collections;
using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Trùm Bướm Đêm Chúa: lượn ngang phía trên, 2 giai đoạn tấn công, gọi quân tiếp viện.
    /// </summary>
    public class BossEnemy : Enemy
    {
        public const float HoverY = 2.75f;

        [Header("Giai đoạn 1")]
        [SerializeField] float aimedInterval1 = 1.6f;
        [SerializeField] float ringInterval1 = 3.6f;
        [Header("Giai đoạn 2 (≤ 50% máu)")]
        [SerializeField] float aimedInterval2 = 1.3f;
        [SerializeField] float ringInterval2 = 2.4f;
        [SerializeField] float summonInterval = 7f;
        [SerializeField] int maxSummonsAlive = 6;
        [Header("Đạn")]
        [SerializeField] float aimedSpeed = 5.6f;
        [SerializeField] float ringSpeed = 4.6f;

        public bool InPhaseTwo { get; private set; }
        public bool HasArrived => arrived;
        public float HealthFraction => MaxHP > 0f ? Mathf.Clamp01(HP / MaxHP) : 0f;

        float aimedTimer;
        float ringTimer;
        float summonTimer;
        float ringOffset;
        float hoverTime;
        bool arrived;

        public override void Init(EnemyData data, int wave, Vector2 start, Vector2 end, WaveManager waveOwner, Vector2? entry = null)
        {
            base.Init(data, wave, start, end, waveOwner, new Vector2(0f, Enemy.EntryY + 1f));
            InPhaseTwo = false;
            arrived = false;
            hoverTime = 0f;
            ringOffset = 0f;
            aimedTimer = 2.2f;
            ringTimer = 3.4f;
            summonTimer = summonInterval;
            var gm = GameManager.Instance;
            if (gm != null)
                gm.ActiveBoss = this;
            AudioManager.Play(Sfx.BossRoar, 1f);
            FxManager.Shake(0.25f, 0.8f);
        }

        protected override void FixedUpdate()
        {
            if (phase == Phase.Dead)
                return;
            float dt = Time.fixedDeltaTime;
            age += dt;
            Vector2 pos = rb.position;

            if (!arrived)
            {
                var target = new Vector2(0f, HoverY);
                pos = Vector2.MoveTowards(pos, target, 2.6f * dt);
                if ((pos - target).sqrMagnitude < 0.0004f)
                {
                    arrived = true;
                    phase = Phase.Patrol;
                }
                rb.MovePosition(pos);
                return;
            }

            hoverTime += dt;
            float range = Mathf.Max(1f, CameraBounds.HalfWidth - 2.6f);
            pos = new Vector2(Mathf.Sin(hoverTime * 0.45f) * range, HoverY + Mathf.Sin(hoverTime * 0.9f) * 0.35f);
            rb.MovePosition(pos);

            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing)
                return;
            TickAttacks(pos, dt);
        }

        void TickAttacks(Vector2 pos, float dt)
        {
            var muzzle = pos + Vector2.down * 0.9f;
            aimedTimer -= dt;
            ringTimer -= dt;

            if (!InPhaseTwo)
            {
                if (aimedTimer <= 0f)
                {
                    aimedTimer = aimedInterval1;
                    BulletPatterns.Fan(owner.EnemyBulletPrefab, muzzle, BulletPatterns.AimAtPlayer(muzzle), 3, 12f, aimedSpeed);
                    AudioManager.Play(Sfx.EnemyShoot, 0.6f);
                }
                if (ringTimer <= 0f)
                {
                    ringTimer = ringInterval1;
                    BulletPatterns.Ring(owner.BossBulletPrefab, pos, 12, ringOffset, ringSpeed);
                    ringOffset += 15f;
                    AudioManager.Play(Sfx.EnemyShoot, 0.8f);
                }
                return;
            }

            summonTimer -= dt;
            if (aimedTimer <= 0f)
            {
                aimedTimer = aimedInterval2;
                BulletPatterns.Fan(owner.EnemyBulletPrefab, muzzle, BulletPatterns.AimAtPlayer(muzzle), 5, 10f, aimedSpeed);
                AudioManager.Play(Sfx.EnemyShoot, 0.6f);
            }
            if (ringTimer <= 0f)
            {
                ringTimer = ringInterval2;
                BulletPatterns.Ring(owner.BossBulletPrefab, pos, 16, ringOffset, ringSpeed);
                ringOffset += 11f;
                AudioManager.Play(Sfx.EnemyShoot, 0.8f);
            }
            if (summonTimer <= 0f)
            {
                summonTimer = summonInterval;
                if (owner.AliveCount - 1 < maxSummonsAlive)
                {
                    owner.SpawnSummon(pos + new Vector2(-1.2f, -0.4f));
                    owner.SpawnSummon(pos + new Vector2(1.2f, -0.4f));
                    FxManager.Burst(pos, Palette.MothViolet, 20, 3.5f, 0.22f);
                }
            }
        }

        public override void TakeDamage(float damage)
        {
            if (!IsAlive || !arrived)
                return;
            base.TakeDamage(damage);
            if (IsAlive && !InPhaseTwo && HP <= MaxHP * 0.5f)
                EnterPhaseTwo();
        }

        void EnterPhaseTwo()
        {
            InPhaseTwo = true;
            ringTimer = 0.6f;
            aimedTimer = 1.4f;
            summonTimer = 2.5f;
            AudioManager.Play(Sfx.BossRoar, 1f);
            FxManager.Shake(0.3f, 0.6f);
            FxManager.ScreenFlash(Palette.ThornRose, 0.35f);
            FxManager.Burst(transform.position, Palette.ThornRose, 40, 6f, 0.3f);
            var ui = UIManager.Instance;
            if (ui != null)
                ui.ShowBanner("BƯỚM ĐÊM CHÚA NỔI GIẬN!", Palette.ThornRose);
        }

        protected override void Die(bool rewarded)
        {
            if (phase == Phase.Dead)
                return;
            phase = Phase.Dead;
            SetCollidersEnabled(false);
            StartCoroutine(DeathSequence(rewarded));
        }

        IEnumerator DeathSequence(bool rewarded)
        {
            var gm = GameManager.Instance;
            if (rewarded && gm != null)
                gm.AddScore(Data.score);
            FxManager.HitStop(0.08f);
            AudioManager.Play(Sfx.BigExplode, 1f);
            owner.RemoveAllExcept(this);

            Vector3 startScale = transform.localScale;
            for (int i = 0; i < 7; i++)
            {
                var p = (Vector2)transform.position + Random.insideUnitCircle * 1.4f;
                FxManager.Explode(p, i % 2 == 0 ? Palette.MothViolet : Palette.ThornRose, 1.4f);
                FxManager.Shake(0.22f, 0.2f);
                if (i % 2 == 0)
                    AudioManager.Play(Sfx.Explode, 0.9f);
                transform.localScale = Vector3.Lerp(startScale, startScale * 0.3f, (i + 1) / 7f);
                yield return new WaitForSeconds(0.16f);
            }

            FxManager.Explode(transform.position, Palette.Firefly, 2.5f);
            FxManager.FloatText((Vector2)transform.position + Vector2.up * 0.6f, "+" + Data.score, Palette.Firefly, 1.4f);
            if (gm != null && gm.ActiveBoss == this)
                gm.ActiveBoss = null;
            transform.localScale = startScale;
            owner.NotifyRemoved(this);
            PoolManager.Despawn(gameObject);
        }
    }
}
