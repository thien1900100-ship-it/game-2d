using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Điều khiển Lumi: bay 8 hướng trong nửa dưới màn hình, nghiêng theo hướng bay, giữ phím để bắn.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerWeapon))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public const float TopLimitY = 0.8f;
        public const float SideMargin = 0.6f;
        public const float BottomMargin = 0.9f;
        public static readonly Vector2 SpawnPosition = new Vector2(0f, -3.4f);

        [SerializeField] float moveSpeed = 7f;
        [SerializeField] Transform visual;
        [SerializeField] float tiltDegrees = 14f;

        public PlayerHealth Health { get; private set; }
        public PlayerWeapon Weapon { get; private set; }
        public bool AutoFire { get; set; } = true;
        public float MoveSpeed => moveSpeed;

        /// <summary>Dùng cho kiểm thử tự động: nếu khác null sẽ thay cho bàn phím.</summary>
        public Vector2? MoveOverride { get; set; }

        Rigidbody2D rb;
        Vector2 input;
        float tilt;
        float bobTime;
        Vector3 visualBasePos;

        void Awake()
        {
            Instance = this;
            rb = GetComponent<Rigidbody2D>();
            Health = GetComponent<PlayerHealth>();
            Weapon = GetComponent<PlayerWeapon>();
            if (visual != null)
                visualBasePos = visual.localPosition;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ResetForRun()
        {
            transform.position = SpawnPosition;
            rb.position = SpawnPosition;
            rb.linearVelocity = Vector2.zero;
            input = Vector2.zero;
            Health.ResetForRun();
            Weapon.ResetForRun();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool playing = gm != null && gm.State == GameState.Playing && Health.IsAlive;

            if (playing)
            {
                input = MoveOverride ?? InputReader.Move;
                if (InputReader.AutoFireTogglePressed)
                    AutoFire = !AutoFire;
                if (AutoFire || InputReader.FireHeld)
                    Weapon.TryFire();
            }
            else
            {
                input = Vector2.zero;
            }

            AnimateVisual(Time.deltaTime);
        }

        void FixedUpdate()
        {
            if (!Health.IsAlive)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }
            float dt = Time.fixedDeltaTime;
            Vector2 target = ClampToPlayArea(rb.position + input * moveSpeed * dt);
            rb.linearVelocity = (target - rb.position) / dt;
        }

        public static Vector2 ClampToPlayArea(Vector2 p)
        {
            float hw = CameraBounds.HalfWidth - SideMargin;
            float bottom = -CameraBounds.HalfHeight + BottomMargin;
            return new Vector2(Mathf.Clamp(p.x, -hw, hw), Mathf.Clamp(p.y, bottom, TopLimitY));
        }

        void AnimateVisual(float dt)
        {
            if (visual == null)
                return;
            // Nghiêng thân theo hướng bay và nhún nhẹ như đang thở – nhân vật không bao giờ đứng im như tượng.
            tilt = Mathf.Lerp(tilt, -input.x * tiltDegrees, 1f - Mathf.Exp(-12f * dt));
            bobTime += dt;
            visual.localRotation = Quaternion.Euler(0f, 0f, tilt);
            visual.localPosition = visualBasePos + new Vector3(0f, Mathf.Sin(bobTime * Mathf.PI) * 0.05f, 0f);
        }
    }
}
