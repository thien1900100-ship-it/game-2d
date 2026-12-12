using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DomDom
{
    public enum GameState
    {
        Title,
        Playing,
        Shop,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Nơi DUY NHẤT giữ trạng thái lượt chơi. Các hệ thống khác lắng nghe sự kiện của lớp này.
    /// Chạy sau các script khác (execution order 100) để mọi bên đã đăng ký sự kiện trước khi lượt chơi bắt đầu.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class GameManager : MonoBehaviour
    {
        public const int TotalWaves = 8;
        public const int WaveClearBonusPerWave = 100;
        public const int WinBonusPerHeart = 200;
        const string BestScoreKey = "DomDom.BestScore";

        public static GameManager Instance { get; private set; }

        /// <summary>Đặt true trước khi tải lại scene để vào thẳng lượt mới (nút Chơi lại). Được xóa ngay khi dùng.</summary>
        public static bool SkipTitleOnNextLoad;

        [SerializeField] WaveManager waveManager;
        [SerializeField] PlayerController player;
        [SerializeField] float shopDelay = 1.6f;

        public GameState State { get; private set; } = GameState.Title;
        public int Wave { get; private set; }
        public int Score { get; private set; }
        public int LightDrops { get; private set; }
        public int BestScore { get; private set; }
        public bool IsNewBest { get; private set; }
        public bool VacuumPickups { get; private set; }
        public BossEnemy ActiveBoss { get; set; }

        public WaveManager Waves => waveManager;
        public PlayerController Player => player;

        /// <summary>(trạng thái cũ, trạng thái mới)</summary>
        public event Action<GameState, GameState> StateChanged;
        public event Action<int> WaveStarted;
        public event Action<int> WaveCleared;
        public event Action ScoreChanged;
        public event Action DropsChanged;

        Coroutine shopRoutine;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            PhysicsLayers.ApplyCollisionMatrix();
            BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            if (SkipTitleOnNextLoad)
            {
                SkipTitleOnNextLoad = false;
                StartRun();
            }
            else
            {
                StateChanged?.Invoke(GameState.Title, GameState.Title);
            }
        }

        void Update()
        {
            switch (State)
            {
                case GameState.Title:
                    if (InputReader.ConfirmPressed)
                        StartRun();
                    break;
                case GameState.Playing:
                    if (InputReader.PausePressed)
                        Pause();
                    break;
                case GameState.Paused:
                    if (InputReader.PausePressed)
                        Resume();
                    break;
                case GameState.Won:
                case GameState.Lost:
                    if (InputReader.RestartPressed)
                        Restart();
                    break;
            }
        }

        // ---------- Chuyển trạng thái ----------

        public void StartRun()
        {
            if (State != GameState.Title)
                return;
            Wave = 0;
            Score = 0;
            LightDrops = 0;
            IsNewBest = false;
            ActiveBoss = null;
            player.ResetForRun();
            ScoreChanged?.Invoke();
            DropsChanged?.Invoke();
            SetState(GameState.Playing);
            BeginNextWave();
        }

        public void OnWaveCleared()
        {
            if (State != GameState.Playing)
                return;
            AddScore(WaveClearBonusPerWave * Wave);
            WaveCleared?.Invoke(Wave);
            if (Wave >= TotalWaves)
            {
                Win();
                return;
            }
            VacuumPickups = true;
            ClearEnemyBullets();
            if (shopRoutine != null)
                StopCoroutine(shopRoutine);
            shopRoutine = StartCoroutine(OpenShopAfterDelay());
        }

        IEnumerator OpenShopAfterDelay()
        {
            yield return new WaitForSeconds(shopDelay);
            shopRoutine = null;
            if (State == GameState.Playing)
                SetState(GameState.Shop);
        }

        public void NextWave()
        {
            if (State != GameState.Shop)
                return;
            SetState(GameState.Playing);
            BeginNextWave();
        }

        public void Pause()
        {
            if (State != GameState.Playing)
                return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused)
                return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void Win()
        {
            if (State != GameState.Playing)
                return;
            AddScore(WinBonusPerHeart * player.Health.HP);
            SaveBest();
            SetState(GameState.Won);
        }

        public void Lose()
        {
            if (State != GameState.Playing)
                return;
            SaveBest();
            SetState(GameState.Lost);
        }

        public void Restart()
        {
            SkipTitleOnNextLoad = true;
            ReloadScene();
        }

        public void GoToTitle()
        {
            SkipTitleOnNextLoad = false;
            ReloadScene();
        }

        // ---------- Điểm và tiền ----------

        public void AddScore(int amount)
        {
            if (amount == 0)
                return;
            Score += amount;
            ScoreChanged?.Invoke();
        }

        public void AddDrops(int amount)
        {
            LightDrops += amount;
            DropsChanged?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || LightDrops < amount)
                return false;
            LightDrops -= amount;
            DropsChanged?.Invoke();
            return true;
        }

        // ---------- Nội bộ ----------

        void BeginNextWave()
        {
            Wave++;
            VacuumPickups = false;
            waveManager.BeginWave(Wave);
            WaveStarted?.Invoke(Wave);
        }

        void SaveBest()
        {
            if (Score > BestScore)
            {
                BestScore = Score;
                IsNewBest = true;
                PlayerPrefs.SetInt(BestScoreKey, BestScore);
                PlayerPrefs.Save();
            }
        }

        static void ClearEnemyBullets()
        {
            foreach (var b in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            {
                if (!b.FromPlayer)
                    b.Fizzle();
            }
        }

        void SetState(GameState next)
        {
            var previous = State;
            State = next;
            StateChanged?.Invoke(previous, next);
        }

        void ReloadScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
