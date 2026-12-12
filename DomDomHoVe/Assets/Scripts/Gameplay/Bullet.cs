using UnityEngine;

namespace DomDom
{
    /// <summary>Đạn bay thẳng; tự trả về pool khi ra khỏi màn hình, hết thời gian hoặc trúng mục tiêu.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Bullet : MonoBehaviour
    {
        [SerializeField] bool fromPlayer;
        [SerializeField] float lifetime = 4f;
        [SerializeField] Color sparkColor = Palette.Mint;

        public bool FromPlayer => fromPlayer;
        public float Damage { get; private set; }

        Rigidbody2D rb;
        float life;
        bool spent;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        public void Fire(Vector2 direction, float speed, float damage)
        {
            spent = false;
            life = lifetime;
            Damage = damage;
            rb.position = transform.position;
            rb.rotation = transform.eulerAngles.z;
            rb.linearVelocity = direction * speed;
        }

        void Update()
        {
            if (spent)
                return;
            life -= Time.deltaTime;
            var p = transform.position;
            if (life <= 0f
                || p.y > CameraBounds.HalfHeight + 1f
                || p.y < -CameraBounds.HalfHeight - 1f
                || Mathf.Abs(p.x) > CameraBounds.HalfWidth + 1f)
            {
                Despawn();
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (spent)
                return;

            if (fromPlayer)
            {
                var enemy = other.GetComponentInParent<Enemy>();
                if (enemy == null || !enemy.IsAlive)
                    return;
                spent = true;
                enemy.TakeDamage(Damage);
                FxManager.Burst(transform.position, sparkColor, 3, 1.5f, 0.1f);
                Despawn();
            }
            else
            {
                var health = other.GetComponentInParent<PlayerHealth>();
                if (health == null || !health.IsAlive)
                    return;
                spent = true;
                if (health.IsShielded)
                    FxManager.Burst(transform.position, Palette.Mint, 6, 2f, 0.12f);
                else
                    health.TakeHit();
                Despawn();
            }
        }

        /// <summary>Tan biến (khi hết đợt).</summary>
        public void Fizzle()
        {
            if (spent)
                return;
            FxManager.Burst(transform.position, sparkColor, 3, 1f, 0.1f);
            Despawn();
        }

        void Despawn()
        {
            spent = true;
            rb.linearVelocity = Vector2.zero;
            PoolManager.Despawn(gameObject);
        }
    }
}
