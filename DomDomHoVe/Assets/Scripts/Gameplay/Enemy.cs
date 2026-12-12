using System.Collections;
using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Một con quái: bay vào, tuần tra qua lại giữa điểm khởi đầu và điểm kết thúc, hạ thấp dần,
    /// bắn theo vũ khí của đợt, trúng đạn, chết và rơi vật phẩm.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Enemy : MonoBehaviour
    {
        /// <summary>Độ cao hàng đèn lồng: quái xuống tới đây thì người chơi mất 1 máu.</summary>
        public const float LanternLineY = -4.9f;
        public const float EntryY = 6.6f;

        [SerializeField] protected SpriteRenderer body;
        [SerializeField] protected SpriteRenderer flash;

        protected enum Phase
        {
            Entering,
            Patrol,
            Diving,
            Dead
        }

        public EnemyData Data { get; protected set; }
        public float HP { get; protected set; }
        public float MaxHP { get; protected set; }
        public int Wave { get; protected set; }
        public bool IsAlive => phase != Phase.Dead && gameObject.activeInHierarchy;
        public bool IsPatrolling => phase == Phase.Patrol;
        public Vector2 PathStart => pathStart;
        public Vector2 PathEnd => pathEnd;

        protected Phase phase = Phase.Dead;
        protected Rigidbody2D rb;
        protected WaveManager owner;
        protected Collider2D[] colliders;
        protected float age;

        Vector2 pathStart;
        Vector2 pathEnd;
        bool towardEnd;
        float patrolY;
        float speed;
        float fireTimer;
        float diveTimer;
        Vector2 diveVelocity;
        Vector3 baseScale;
        Coroutine flashRoutine;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            colliders = GetComponentsInChildren<Collider2D>(true);
            baseScale = transform.localScale;
        }

        public virtual void Init(EnemyData data, int wave, Vector2 start, Vector2 end, WaveManager waveOwner, Vector2? entry = null)
        {
            Data = data;
            Wave = wave;
            owner = waveOwner;
            MaxHP = data.maxHP * (data.scalesWithWave ? WaveScaling.Hp(wave) : 1f);
            HP = MaxHP;
            pathStart = start;
            pathEnd = end;
            towardEnd = true;
            patrolY = start.y;
            speed = Random.Range(data.patrolSpeed.x, data.patrolSpeed.y);
            age = Random.value * 10f;
            fireTimer = NextFireDelay() + Random.Range(0.4f, 1.4f);
            diveTimer = Random.Range(3f, 6f);
            phase = Phase.Entering;

            var p = entry ?? new Vector2(start.x, EntryY);
            transform.position = p;
            rb.position = p;
            transform.localScale = baseScale;
            if (flash != null)
                flash.enabled = false;
            SetCollidersEnabled(true);
        }

        protected virtual void FixedUpdate()
        {
            if (phase == Phase.Dead)
                return;

            float dt = Time.fixedDeltaTime;
            age += dt;
            Vector2 pos = rb.position;

            switch (phase)
            {
                case Phase.Entering:
                {
                    var target = new Vector2(pathStart.x, patrolY);
                    pos = Vector2.MoveTowards(pos, target, 5.5f * dt);
                    if ((pos - target).sqrMagnitude < 0.0004f)
                        phase = Phase.Patrol;
                    rb.MovePosition(pos);
                    break;
                }
                case Phase.Patrol:
                {
                    pos = TickPatrol(pos, dt);
                    rb.MovePosition(pos);
                    TickWeapon(pos, dt);
                    TickDive(pos, dt);
                    if (pos.y < LanternLineY)
                        ReachLanterns();
                    break;
                }
                case Phase.Diving:
                {
                    pos += diveVelocity * dt;
                    if (pos.y < -CameraBounds.HalfHeight - 1f || Mathf.Abs(pos.x) > CameraBounds.HalfWidth + 1.5f)
                        ReenterFromTop();
                    else
                        rb.MovePosition(pos);
                    break;
                }
            }
        }

        Vector2 TickPatrol(Vector2 pos, float dt)
        {
            patrolY -= Data.descendSpeed * dt;
            float targetX = towardEnd ? pathEnd.x : pathStart.x;
            float x = Mathf.MoveTowards(pos.x, targetX, speed * dt);
            if (Mathf.Abs(x - targetX) < 0.01f)
                towardEnd = !towardEnd;

            float y = patrolY;
            if (Data.movePattern == MovePattern.Zigzag)
                y += Mathf.Sin(age * Data.zigzagFrequency) * Data.zigzagAmplitude;
            return new Vector2(x, y);
        }

        void TickWeapon(Vector2 pos, float dt)
        {
            if (Data.shotPattern == ShotPattern.None || Wave < Data.firstShootingWave)
                return;
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing)
                return;

            fireTimer -= dt;
            if (fireTimer > 0f || pos.y > CameraBounds.HalfHeight - 0.4f)
                return;
            fireTimer = NextFireDelay();
            Shoot(pos);
        }

        void TickDive(Vector2 pos, float dt)
        {
            if (!Data.canDive || Wave < Data.firstDiveWave)
                return;
            var gm = GameManager.Instance;
            var player = PlayerController.Instance;
            if (gm == null || gm.State != GameState.Playing || player == null || !player.Health.IsAlive)
                return;

            diveTimer -= dt;
            if (diveTimer > 0f)
                return;
            diveTimer = Random.Range(4f, 6.5f);
            if (Random.value > 0.35f)
                return;

            diveVelocity = ((Vector2)player.transform.position - pos).normalized * Data.diveSpeed;
            phase = Phase.Diving;
            FxManager.Burst(pos, Data.burstColor, 6, 2f, 0.18f);
        }

        void ReenterFromTop()
        {
            float hw = CameraBounds.HalfWidth;
            var p = new Vector2(Random.Range(-hw + 1f, hw - 1f), EntryY);
            patrolY = Random.Range(2.6f, 4.2f);
            pathStart.x = Mathf.Clamp(p.x, -hw + 1f, hw - 1f);
            rb.position = p;
            transform.position = p;
            phase = Phase.Entering;
        }

        float NextFireDelay()
        {
            return Data.fireInterval * WaveScaling.FireInterval(Wave) * Random.Range(0.8f, 1.25f);
        }

        protected virtual void Shoot(Vector2 pos)
        {
            float bulletSpeed = Data.bulletSpeed * WaveScaling.BulletSpeed(Wave);
            bool upgraded = Wave >= Data.upgradedWeaponWave;
            var muzzle = pos + Vector2.down * 0.35f;
            var prefab = owner.EnemyBulletPrefab;

            switch (Data.shotPattern)
            {
                case ShotPattern.Straight:
                    if (upgraded)
                    {
                        BulletPatterns.Fire(prefab, muzzle + new Vector2(-0.22f, 0f), Vector2.down, bulletSpeed);
                        BulletPatterns.Fire(prefab, muzzle + new Vector2(0.22f, 0f), Vector2.down, bulletSpeed);
                    }
                    else
                    {
                        BulletPatterns.Fire(prefab, muzzle, Vector2.down, bulletSpeed);
                    }
                    break;
                case ShotPattern.Aimed:
                    BulletPatterns.Fire(prefab, muzzle, BulletPatterns.AimAtPlayer(muzzle), bulletSpeed);
                    if (upgraded)
                        StartCoroutine(DelayedAimedShot(prefab, bulletSpeed));
                    break;
                case ShotPattern.Spread3:
                    BulletPatterns.Fan(prefab, muzzle, Vector2.down, 3, 18f, bulletSpeed);
                    break;
            }
            AudioManager.Play(Sfx.EnemyShoot, 0.45f);
        }

        IEnumerator DelayedAimedShot(GameObject prefab, float bulletSpeed)
        {
            yield return new WaitForSeconds(0.18f);
            if (!IsAlive)
                yield break;
            var muzzle = rb.position + Vector2.down * 0.35f;
            BulletPatterns.Fire(prefab, muzzle, BulletPatterns.AimAtPlayer(muzzle), bulletSpeed);
        }

        public virtual void TakeDamage(float damage)
        {
            if (!IsAlive || damage <= 0f)
                return;
            HP -= damage;
            FlashHit();
            FxManager.Burst(transform.position, Data.burstColor, 4, 2.2f, 0.12f);
            AudioManager.Play(Sfx.Hit, 0.55f);
            if (HP <= 0f)
                Die(true);
        }

        protected virtual void Die(bool rewarded)
        {
            if (phase == Phase.Dead)
                return;
            phase = Phase.Dead;
            Vector2 pos = transform.position;

            if (rewarded)
            {
                var gm = GameManager.Instance;
                if (gm != null)
                    gm.AddScore(Data.score);
                DropSystem.DropFrom(pos, Random.Range(Data.drops.x, Data.drops.y + 1), true);
                FxManager.Explode(pos, Data.burstColor, Data.explosionSize);
                FxManager.Shake(0.08f * Data.explosionSize, 0.15f);
                FxManager.FloatText(pos + Vector2.up * 0.3f, "+" + Data.score, Palette.Paper, 0.8f);
                AudioManager.Play(Sfx.Explode, 0.8f);
            }
            else
            {
                FxManager.Explode(pos, Data.burstColor, 0.6f);
            }

            owner.NotifyRemoved(this);
            PoolManager.Despawn(gameObject);
        }

        /// <summary>Gỡ quái khỏi màn chơi không thưởng (khi trùm chết).</summary>
        public void RemoveSilently()
        {
            Die(false);
        }

        void ReachLanterns()
        {
            phase = Phase.Dead;
            Vector2 pos = transform.position;
            FxManager.Burst(pos, Palette.Lantern, 14, 3f, 0.2f);
            FxManager.FloatText(pos + Vector2.up * 0.5f, "Đèn tắt! -1", Palette.ThornRose, 1f);
            LanternRow.ExtinguishNear(pos.x);
            var player = PlayerController.Instance;
            if (player != null)
                player.Health.LoseLight();
            owner.NotifyRemoved(this);
            PoolManager.Despawn(gameObject);
        }

        protected void FlashHit()
        {
            if (!gameObject.activeInHierarchy)
                return;
            if (flashRoutine != null)
                StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }

        IEnumerator FlashRoutine()
        {
            if (flash != null)
                flash.enabled = true;
            transform.localScale = baseScale * 1.12f;
            yield return Ease.Tween(0.12f, t => transform.localScale = Vector3.LerpUnclamped(baseScale * 1.12f, baseScale, t), Ease.OutCubic, false);
            if (flash != null)
                flash.enabled = false;
            flashRoutine = null;
        }

        protected void SetCollidersEnabled(bool on)
        {
            if (colliders == null)
                return;
            foreach (var c in colliders)
                c.enabled = on;
        }

        protected void OnDisable()
        {
            flashRoutine = null;
            if (flash != null)
                flash.enabled = false;
            transform.localScale = baseScale == Vector3.zero ? transform.localScale : baseScale;
        }
    }
}
