using System;
using UnityEngine;

namespace DomDom
{
    /// <summary>Máu của Lumi, thời gian bất tử sau khi trúng đòn, khiên và nhấp nháy.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public const int BaseMaxHP = 5;
        public const int MaxHPCap = 8;
        public const float InvulnerableTime = 1.2f;

        [SerializeField] SpriteRenderer visualRenderer;
        [SerializeField] GameObject shieldBubble;

        public int HP { get; private set; }
        public int MaxHP { get; private set; }
        public bool IsAlive => HP > 0;
        public bool IsShielded => shieldTimer > 0f;
        public bool IsInvulnerable => invulnerableTimer > 0f || shieldTimer > 0f;
        public float ShieldTimeLeft => shieldTimer;

        /// <summary>(máu hiện tại, máu tối đa)</summary>
        public event Action<int, int> Changed;
        public event Action Hurt;

        float invulnerableTimer;
        float shieldTimer;
        Collider2D[] colliders;

        void Awake()
        {
            colliders = GetComponentsInChildren<Collider2D>(true);
            MaxHP = BaseMaxHP;
            HP = MaxHP;
        }

        public void ResetForRun()
        {
            MaxHP = BaseMaxHP;
            HP = MaxHP;
            invulnerableTimer = 0f;
            shieldTimer = 0f;
            SetVisible(true);
            if (shieldBubble != null)
                shieldBubble.SetActive(false);
            Changed?.Invoke(HP, MaxHP);
        }

        void Update()
        {
            if (!IsAlive)
                return;
            float dt = Time.deltaTime;
            if (invulnerableTimer > 0f)
                invulnerableTimer -= dt;
            if (shieldTimer > 0f)
            {
                shieldTimer -= dt;
                if (shieldTimer <= 0f)
                    AudioManager.Play(Sfx.Deny, 0.5f);
            }

            if (shieldBubble != null && shieldBubble.activeSelf != IsShielded)
                shieldBubble.SetActive(IsShielded);

            // Nhấp nháy 12 lần/giây trong thời gian bất tử.
            if (visualRenderer != null)
            {
                bool blinkOff = invulnerableTimer > 0f && !IsShielded && Mathf.Repeat(Time.time * 12f, 1f) < 0.5f;
                visualRenderer.enabled = !blinkOff;
            }
        }

        static bool CanTakeDamageNow()
        {
            var gm = GameManager.Instance;
            return gm == null || gm.State == GameState.Playing;
        }

        /// <summary>Bị trúng đạn hoặc đâm vào quái. Trả về true nếu thực sự mất máu.</summary>
        public bool TakeHit()
        {
            if (!IsAlive || IsInvulnerable || !CanTakeDamageNow())
                return false;
            ApplyDamage();
            return true;
        }

        /// <summary>Quái lọt xuống hàng đèn lồng: mất 1 máu, không tính thời gian bất tử.</summary>
        public void LoseLight()
        {
            if (!IsAlive || !CanTakeDamageNow())
                return;
            ApplyDamage();
        }

        void ApplyDamage()
        {
            HP = Mathf.Max(0, HP - 1);
            invulnerableTimer = InvulnerableTime;
            Changed?.Invoke(HP, MaxHP);
            Hurt?.Invoke();

            FxManager.Burst(transform.position, Palette.Firefly, 14, 4f, 0.2f);
            FxManager.Shake(0.25f, 0.25f);
            FxManager.HitStop(0.06f);
            FxManager.ScreenFlash(Palette.ThornRose, 0.3f);
            AudioManager.Play(Sfx.Hurt, 1f);

            if (HP <= 0)
                Die();
        }

        void Die()
        {
            FxManager.Explode(transform.position, Palette.Firefly, 2f);
            AudioManager.Play(Sfx.BigExplode, 1f);
            SetVisible(false);
            if (shieldBubble != null)
                shieldBubble.SetActive(false);
            var gm = GameManager.Instance;
            if (gm != null)
                gm.Lose();
        }

        public void Heal(int amount)
        {
            if (!IsAlive || amount <= 0)
                return;
            HP = Mathf.Min(MaxHP, HP + amount);
            Changed?.Invoke(HP, MaxHP);
        }

        public bool IncreaseMax()
        {
            if (MaxHP >= MaxHPCap)
                return false;
            MaxHP++;
            HP = Mathf.Min(MaxHP, HP + 1);
            Changed?.Invoke(HP, MaxHP);
            return true;
        }

        public void ActivateShield(float seconds)
        {
            shieldTimer = Mathf.Max(shieldTimer, seconds);
            if (shieldBubble != null)
                shieldBubble.SetActive(true);
        }

        void SetVisible(bool visible)
        {
            if (visualRenderer != null)
            {
                visualRenderer.enabled = visible;
                visualRenderer.gameObject.SetActive(visible);
            }
            if (colliders != null)
            {
                foreach (var c in colliders)
                    c.enabled = visible;
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var enemy = other.GetComponentInParent<Enemy>();
            if (enemy == null || !enemy.IsAlive)
                return;
            bool shielded = IsShielded;
            if (TakeHit() || shielded)
                enemy.TakeDamage(enemy.Data.contactSelfDamage);
        }
    }
}
