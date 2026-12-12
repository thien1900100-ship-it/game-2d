using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DomDom
{
    /// <summary>
    /// Đọc bảng đợt quái (mục 3.1), sinh quái lần lượt kèm đường tuần tra
    /// (điểm khởi đầu → điểm kết thúc), đếm quái còn sống và báo hết đợt cho GameManager.
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        [Header("Dữ liệu quái")]
        [SerializeField] EnemyData ashMoth;
        [SerializeField] EnemyData thornMoth;
        [SerializeField] EnemyData tarBeetle;
        [SerializeField] EnemyData mothQueen;

        [Header("Đạn quái")]
        [SerializeField] GameObject enemyBulletPrefab;
        [SerializeField] GameObject bossBulletPrefab;

        [Header("Nhịp sinh quái")]
        [SerializeField] float firstSpawnDelay = 1.4f;
        [SerializeField] float spawnInterval = 0.7f;

        readonly List<Enemy> alive = new List<Enemy>();
        Coroutine spawnRoutine;

        public GameObject EnemyBulletPrefab => enemyBulletPrefab;
        public GameObject BossBulletPrefab => bossBulletPrefab;
        public IReadOnlyList<Enemy> Alive => alive;
        public int AliveCount => alive.Count;
        public int PendingSpawns { get; private set; }
        public bool WaveActive { get; private set; }
        public int CurrentWave { get; private set; }

        public struct SpawnGroup
        {
            public EnemyKind kind;
            public int count;

            public SpawnGroup(EnemyKind kind, int count)
            {
                this.kind = kind;
                this.count = count;
            }
        }

        /// <summary>Thành phần quái của từng đợt (bảng 3.1).</summary>
        public static SpawnGroup[] Composition(int wave)
        {
            switch (wave)
            {
                case 1: return new[] { new SpawnGroup(EnemyKind.AshMoth, 8) };
                case 2: return new[] { new SpawnGroup(EnemyKind.AshMoth, 10) };
                case 3: return new[] { new SpawnGroup(EnemyKind.AshMoth, 8), new SpawnGroup(EnemyKind.ThornMoth, 4) };
                case 4: return new[] { new SpawnGroup(EnemyKind.AshMoth, 8), new SpawnGroup(EnemyKind.ThornMoth, 6) };
                case 5: return new[] { new SpawnGroup(EnemyKind.AshMoth, 8), new SpawnGroup(EnemyKind.ThornMoth, 6), new SpawnGroup(EnemyKind.TarBeetle, 2) };
                case 6: return new[] { new SpawnGroup(EnemyKind.AshMoth, 8), new SpawnGroup(EnemyKind.ThornMoth, 8), new SpawnGroup(EnemyKind.TarBeetle, 3) };
                case 7: return new[] { new SpawnGroup(EnemyKind.AshMoth, 10), new SpawnGroup(EnemyKind.ThornMoth, 8), new SpawnGroup(EnemyKind.TarBeetle, 4) };
                default: return new[] { new SpawnGroup(EnemyKind.MothQueen, 1) };
            }
        }

        public static int EnemyCount(int wave)
        {
            int n = 0;
            foreach (var g in Composition(wave))
                n += g.count;
            return n;
        }

        public EnemyData DataFor(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.AshMoth: return ashMoth;
                case EnemyKind.ThornMoth: return thornMoth;
                case EnemyKind.TarBeetle: return tarBeetle;
                default: return mothQueen;
            }
        }

        public void BeginWave(int wave)
        {
            StopWave();
            CurrentWave = wave;

            var list = new List<EnemyData>();
            foreach (var g in Composition(wave))
            {
                var data = DataFor(g.kind);
                for (int i = 0; i < g.count; i++)
                    list.Add(data);
            }
            Shuffle(list);

            PendingSpawns = list.Count;
            WaveActive = true;
            spawnRoutine = StartCoroutine(SpawnRoutine(list, wave));
        }

        public void StopWave()
        {
            if (spawnRoutine != null)
                StopCoroutine(spawnRoutine);
            spawnRoutine = null;
            PendingSpawns = 0;
            WaveActive = false;
        }

        IEnumerator SpawnRoutine(List<EnemyData> list, int wave)
        {
            yield return new WaitForSeconds(firstSpawnDelay);
            foreach (var data in list)
            {
                SpawnEnemy(data, wave);
                PendingSpawns--;
                yield return new WaitForSeconds(spawnInterval);
            }
            spawnRoutine = null;
        }

        /// <summary>Sinh một con quái với đường tuần tra ngẫu nhiên (điểm khởi đầu, điểm kết thúc).</summary>
        public Enemy SpawnEnemy(EnemyData data, int wave, Vector2? entry = null, float minY = 1.4f, float maxY = 4.3f)
        {
            MakePatrolPath(minY, maxY, out var start, out var end);
            var enemy = PoolManager.Spawn<Enemy>(data.prefab, entry ?? new Vector2(start.x, Enemy.EntryY));
            enemy.Init(data, wave, start, end, this, entry);
            alive.Add(enemy);
            return enemy;
        }

        public Enemy SpawnSummon(Vector2 at)
        {
            return SpawnEnemy(thornMoth, Mathf.Max(CurrentWave, 4), at, 1.6f, 3.2f);
        }

        public static void MakePatrolPath(float minY, float maxY, out Vector2 start, out Vector2 end)
        {
            float hw = CameraBounds.HalfWidth;
            float y = Random.Range(minY, maxY);
            float left = Random.Range(-hw + 1f, -0.6f);
            float right = Random.Range(0.6f, hw - 1f);
            if (Random.value < 0.5f)
            {
                start = new Vector2(left, y);
                end = new Vector2(right, y);
            }
            else
            {
                start = new Vector2(right, y);
                end = new Vector2(left, y);
            }
        }

        public void NotifyRemoved(Enemy enemy)
        {
            alive.Remove(enemy);
        }

        /// <summary>Gỡ mọi quái trừ một con (dùng khi trùm chết).</summary>
        public void RemoveAllExcept(Enemy keep)
        {
            StopWave();
            WaveActive = true;
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (i < alive.Count && alive[i] != keep && alive[i] != null)
                    alive[i].RemoveSilently();
            }
        }

        void Update()
        {
            if (!WaveActive || PendingSpawns > 0 || alive.Count > 0)
                return;
            WaveActive = false;
            var gm = GameManager.Instance;
            if (gm != null)
                gm.OnWaveCleared();
        }

        static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
