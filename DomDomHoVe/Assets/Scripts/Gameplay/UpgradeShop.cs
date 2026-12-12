using System;
using UnityEngine;

namespace DomDom
{
    public enum UpgradeId
    {
        Damage,
        FireRate,
        Spread,
        Magnet,
        MaxHP,
        Heal
    }

    /// <summary>Kho Trang Bị: bảng nâng cấp, giá theo cấp, kiểm tra tiền và áp dụng nâng cấp (mục 2.3).</summary>
    public class UpgradeShop : MonoBehaviour
    {
        public const int HealCost = 8;
        public const int UpgradeCount = 6;

        /// <summary>Giá từng cấp của mỗi nâng cấp (Hồi máu có giá cố định HealCost).</summary>
        public static readonly int[][] Costs =
        {
            new[] { 10, 20, 35, 55, 80 }, // Sát thương
            new[] { 10, 18, 30, 45, 65 }, // Tốc độ bắn
            new[] { 25, 50, 90 },         // Số tia đạn
            new[] { 8, 16, 28 },          // Nam châm
            new[] { 20, 40, 65 },         // Máu tối đa
            new int[0]                    // Hồi máu
        };

        [SerializeField] PlayerController player;

        public event Action<UpgradeId> Purchased;

        public static string Title(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Damage: return "Sát Thương";
                case UpgradeId.FireRate: return "Tốc Độ Bắn";
                case UpgradeId.Spread: return "Số Tia Đạn";
                case UpgradeId.Magnet: return "Nam Châm";
                case UpgradeId.MaxHP: return "Máu Tối Đa";
                default: return "Hồi Máu";
            }
        }

        public static string Description(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Damage: return "+0,5 sát thương mỗi tia";
                case UpgradeId.FireRate: return "Bắn nhanh hơn 14%";
                case UpgradeId.Spread: return "Thêm tia đạn (1→2→3→5)";
                case UpgradeId.Magnet: return "Hút Giọt Sáng từ xa hơn";
                case UpgradeId.MaxHP: return "+1 máu tối đa và hồi 1 máu";
                default: return "Hồi 1 máu";
            }
        }

        public int Level(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Damage: return player.Weapon.DamageLevel;
                case UpgradeId.FireRate: return player.Weapon.FireRateLevel;
                case UpgradeId.Spread: return player.Weapon.SpreadLevel;
                case UpgradeId.Magnet: return player.Weapon.MagnetLevel;
                case UpgradeId.MaxHP: return player.Health.MaxHP - PlayerHealth.BaseMaxHP;
                default: return 0;
            }
        }

        public static int MaxLevel(UpgradeId id)
        {
            return Costs[(int)id].Length;
        }

        public bool IsMaxed(UpgradeId id)
        {
            return id != UpgradeId.Heal && Level(id) >= MaxLevel(id);
        }

        /// <summary>Giá cho lần mua tiếp theo, -1 nếu đã tối đa.</summary>
        public int Cost(UpgradeId id)
        {
            if (id == UpgradeId.Heal)
                return HealCost;
            return IsMaxed(id) ? -1 : Costs[(int)id][Level(id)];
        }

        /// <summary>Còn mua được không (chưa tối đa; Hồi máu chỉ khi chưa đầy máu).</summary>
        public bool IsAvailable(UpgradeId id)
        {
            if (IsMaxed(id))
                return false;
            if (id == UpgradeId.Heal)
                return player.Health.HP < player.Health.MaxHP;
            return true;
        }

        public bool CanAfford(UpgradeId id)
        {
            var gm = GameManager.Instance;
            return IsAvailable(id) && gm != null && gm.LightDrops >= Cost(id);
        }

        public bool TryBuy(UpgradeId id)
        {
            var gm = GameManager.Instance;
            if (!CanAfford(id) || !gm.TrySpend(Cost(id)))
            {
                AudioManager.Play(Sfx.Deny, 0.8f);
                return false;
            }

            switch (id)
            {
                case UpgradeId.Damage: player.Weapon.UpgradeDamage(); break;
                case UpgradeId.FireRate: player.Weapon.UpgradeFireRate(); break;
                case UpgradeId.Spread: player.Weapon.UpgradeSpread(); break;
                case UpgradeId.Magnet: player.Weapon.UpgradeMagnet(); break;
                case UpgradeId.MaxHP: player.Health.IncreaseMax(); break;
                case UpgradeId.Heal: player.Health.Heal(1); break;
            }

            AudioManager.Play(Sfx.Buy, 1f);
            Purchased?.Invoke(id);
            return true;
        }
    }
}
