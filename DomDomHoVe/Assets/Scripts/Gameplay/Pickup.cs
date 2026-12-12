using UnityEngine;

namespace DomDom
{
    public enum PickupType
    {
        LightDrop,
        Heart,
        Shield,
        TripleShot
    }

    /// <summary>Vật phẩm rơi ra từ quái: rơi xuống, bị hút về Lumi, áp dụng hiệu ứng khi nhặt.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Pickup : MonoBehaviour
    {
        public const float FallSpeed = 1.6f;
        public const float MagnetSpeed = 10f;
        public const float ShieldSeconds = 5f;

        [SerializeField] PickupType type;
        [SerializeField] Transform visual;

        public PickupType Type => type;

        Rigidbody2D rb;
        Vector2 velocity;
        float age;
        bool collected;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        public void Launch(Vector2 initialVelocity)
        {
            velocity = initialVelocity;
            age = 0f;
            collected = false;
            rb.position = transform.position;
            rb.linearVelocity = velocity;
        }

        void FixedUpdate()
        {
            if (collected)
                return;
            float dt = Time.fixedDeltaTime;
            age += dt;
            Vector2 pos = rb.position;

            var player = PlayerController.Instance;
            var gm = GameManager.Instance;
            bool vacuum = gm != null && gm.VacuumPickups;
            bool pulled = false;
            if (player != null && player.Health.IsAlive && age > 0.25f)
            {
                Vector2 toPlayer = (Vector2)player.transform.position - pos;
                float radius = type == PickupType.LightDrop ? player.Weapon.MagnetRadius : 0.9f;
                if (vacuum || toPlayer.sqrMagnitude < radius * radius)
                {
                    velocity = Vector2.MoveTowards(velocity, toPlayer.normalized * MagnetSpeed, 45f * dt);
                    pulled = true;
                }
            }
            if (!pulled)
                velocity = Vector2.MoveTowards(velocity, new Vector2(0f, -FallSpeed), 5f * dt);

            rb.linearVelocity = velocity;

            if (pos.y < -CameraBounds.HalfHeight - 0.8f)
                PoolManager.Despawn(gameObject);
        }

        void Update()
        {
            if (visual != null)
            {
                float s = 1f + Mathf.Sin((age + transform.position.x) * 6f) * 0.08f;
                visual.localScale = new Vector3(s, s, 1f);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (collected)
                return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || !health.IsAlive)
                return;
            Collect(health.GetComponent<PlayerController>());
        }

        public void Collect(PlayerController player)
        {
            if (collected || player == null)
                return;
            collected = true;
            Vector2 pos = transform.position;
            var gm = GameManager.Instance;

            switch (type)
            {
                case PickupType.LightDrop:
                    if (gm != null)
                        gm.AddDrops(1);
                    FxManager.Burst(pos, Palette.Lantern, 5, 1.8f, 0.12f);
                    FxManager.FloatText(pos, "+1", Palette.Lantern, 0.7f);
                    AudioManager.Play(Sfx.Pickup, 0.6f);
                    break;
                case PickupType.Heart:
                    player.Health.Heal(1);
                    FxManager.Burst(pos, Palette.ThornRose, 12, 2.5f, 0.16f);
                    FxManager.FloatText(pos, "+1 Máu", Palette.ThornRose, 1f);
                    AudioManager.Play(Sfx.PowerUp, 0.8f);
                    break;
                case PickupType.Shield:
                    player.Health.ActivateShield(ShieldSeconds);
                    FxManager.Burst(pos, Palette.Mint, 12, 2.5f, 0.16f);
                    FxManager.FloatText(pos, "Khiên Sáng!", Palette.Mint, 1f);
                    AudioManager.Play(Sfx.PowerUp, 0.8f);
                    break;
                case PickupType.TripleShot:
                    player.Weapon.ActivateTripleShot();
                    FxManager.Burst(pos, Palette.Firefly, 12, 2.5f, 0.16f);
                    FxManager.FloatText(pos, "Đạn Chùm!", Palette.Firefly, 1f);
                    AudioManager.Play(Sfx.PowerUp, 0.8f);
                    break;
            }
            PoolManager.Despawn(gameObject);
        }
    }
}
