using UnityEngine;

namespace DomDom
{
    public enum EnemyKind
    {
        AshMoth,
        ThornMoth,
        TarBeetle,
        MothQueen
    }

    public enum MovePattern
    {
        PingPong,
        Zigzag
    }

    public enum ShotPattern
    {
        None,
        Straight,
        Aimed,
        Spread3
    }

    /// <summary>Dữ liệu một loại quái (ScriptableObject) – xem bảng 3.2 trong tài liệu thiết kế.</summary>
    [CreateAssetMenu(menuName = "Dom Dom/Enemy Data", fileName = "EnemyData")]
    public class EnemyData : ScriptableObject
    {
        [Header("Nhận dạng")]
        public EnemyKind kind;
        public string displayName = "Quái";
        public GameObject prefab;

        [Header("Máu")]
        public float maxHP = 2f;
        public bool scalesWithWave = true;
        [Tooltip("Sát thương quái tự nhận khi đâm vào người chơi")]
        public float contactSelfDamage = 5f;

        [Header("Di chuyển")]
        public Vector2 patrolSpeed = new Vector2(1.6f, 2.4f);
        public float descendSpeed = 0.1f;
        public MovePattern movePattern = MovePattern.PingPong;
        public float zigzagAmplitude = 0.45f;
        public float zigzagFrequency = 3f;
        public bool canDive;
        public int firstDiveWave = 4;
        public float diveSpeed = 7f;

        [Header("Vũ khí")]
        public ShotPattern shotPattern = ShotPattern.Straight;
        public int firstShootingWave = 2;
        [Tooltip("Từ đợt này vũ khí được nâng cấp (bom đôi / liên thanh)")]
        public int upgradedWeaponWave = 99;
        public float fireInterval = 2.8f;
        public float bulletSpeed = 4.5f;

        [Header("Phần thưởng")]
        public int score = 10;
        public Vector2Int drops = new Vector2Int(1, 2);

        [Header("Hiệu ứng")]
        public Color burstColor = Palette.Paper;
        public float explosionSize = 1f;
    }

    /// <summary>Hệ số tăng sức mạnh quái theo đợt.</summary>
    public static class WaveScaling
    {
        public static float Hp(int wave) => 1f + 0.12f * (wave - 1);
        public static float FireInterval(int wave) => Mathf.Max(0.55f, 1f - 0.06f * (wave - 1));
        public static float BulletSpeed(int wave) => 1f + 0.04f * (wave - 1);
    }
}
