using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DomDom
{
    /// <summary>
    /// Toàn bộ giao diện: HUD, banner, màn hình Tiêu đề / Tạm dừng / Kho Trang Bị / Kết thúc,
    /// chớp màn hình và chuyển cảnh mờ dần. Chỉ lắng nghe sự kiện của GameManager, không tự đổi trạng thái game.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("HUD")]
        [SerializeField] CanvasGroup hud;
        [SerializeField] RectTransform heartsRow;
        [SerializeField] TMP_Text waveText;
        [SerializeField] TMP_Text goalText;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] RectTransform dropsGroup;
        [SerializeField] TMP_Text dropsText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] TMP_Text powerText;
        [SerializeField] GameObject bossBar;
        [SerializeField] UnityEngine.UI.Image bossBarFill;
        [SerializeField] TMP_Text bossName;

        [Header("Banner")]
        [SerializeField] CanvasGroup banner;
        [SerializeField] TMP_Text bannerText;

        [Header("Màn hình Tiêu đề")]
        [SerializeField] CanvasGroup titlePanel;
        [SerializeField] TMP_Text gameTitle;
        [SerializeField] TMP_Text promptText;
        [SerializeField] TMP_Text bestText;

        [Header("Tạm dừng")]
        [SerializeField] CanvasGroup pausePanel;
        [SerializeField] UnityEngine.UI.Button resumeButton;
        [SerializeField] UnityEngine.UI.Button restartButton;
        [SerializeField] UnityEngine.UI.Button titleButton;
        [SerializeField] UnityEngine.UI.Slider musicSlider;
        [SerializeField] UnityEngine.UI.Slider sfxSlider;

        [Header("Kho Trang Bị")]
        [SerializeField] CanvasGroup shopPanel;
        [SerializeField] TMP_Text shopSubtitle;
        [SerializeField] TMP_Text shopDropsText;
        [SerializeField] TMP_Text statsText;
        [SerializeField] UnityEngine.UI.Button continueButton;
        [SerializeField] UpgradeCard[] cards;

        [Header("Kết thúc")]
        [SerializeField] CanvasGroup endPanel;
        [SerializeField] TMP_Text endTitle;
        [SerializeField] TMP_Text endSubtitle;
        [SerializeField] TMP_Text endStats;
        [SerializeField] UnityEngine.UI.Button endRestartButton;
        [SerializeField] UnityEngine.UI.Button endTitleButton;

        [Header("Lớp phủ")]
        [SerializeField] UnityEngine.UI.Image flashOverlay;
        [SerializeField] UnityEngine.UI.Image fadeOverlay;

        [Header("Sprite & tham chiếu")]
        [SerializeField] Sprite heartFull;
        [SerializeField] Sprite heartEmpty;
        [SerializeField] UpgradeShop shop;
        [SerializeField] PlayerController player;

        GameManager gm;
        UnityEngine.UI.Image[] hearts;
        float shownScore;
        float shownDrops;
        float shownBossFill = 1f;
        bool transitioning;
        bool lastAutoFire = true;
        string lastPowerText = "?";
        float hintVisibleUntil;
        Coroutine bannerRoutine;
        Coroutine flashRoutine;
        Coroutine dropsPopRoutine;
        readonly Dictionary<CanvasGroup, Coroutine> panelRoutines = new Dictionary<CanvasGroup, Coroutine>();

        public bool IsVisible(CanvasGroup g) => g != null && g.gameObject.activeSelf && g.alpha > 0.01f;
        public CanvasGroup TitlePanel => titlePanel;
        public CanvasGroup PausePanel => pausePanel;
        public CanvasGroup ShopPanel => shopPanel;
        public CanvasGroup EndPanel => endPanel;
        public CanvasGroup Hud => hud;
        public UpgradeCard[] Cards => cards;
        public string ScoreLabel => scoreText != null ? scoreText.text : string.Empty;
        public float ShownBossFill => shownBossFill;

        void Awake()
        {
            Instance = this;
            hearts = heartsRow != null ? heartsRow.GetComponentsInChildren<UnityEngine.UI.Image>(true) : new UnityEngine.UI.Image[0];
            SetAlpha(flashOverlay, 0f);
            SetAlpha(fadeOverlay, 1f);
            HideInstant(hud);
            HideInstant(banner);
            HideInstant(titlePanel);
            HideInstant(pausePanel);
            HideInstant(shopPanel);
            HideInstant(endPanel);
            if (bossBar != null)
                bossBar.SetActive(false);
        }

        void Start()
        {
            gm = GameManager.Instance;
            gm.StateChanged += OnStateChanged;
            gm.WaveStarted += OnWaveStarted;
            gm.WaveCleared += OnWaveCleared;
            gm.DropsChanged += OnDropsChanged;
            player.Health.Changed += OnHealthChanged;
            shop.Purchased += OnPurchased;

            resumeButton.onClick.AddListener(() => { Click(); gm.Resume(); });
            restartButton.onClick.AddListener(() => { Click(); FadeThen(gm.Restart); });
            titleButton.onClick.AddListener(() => { Click(); FadeThen(gm.GoToTitle); });
            continueButton.onClick.AddListener(() => { Click(); gm.NextWave(); });
            endRestartButton.onClick.AddListener(() => { Click(); FadeThen(gm.Restart); });
            endTitleButton.onClick.AddListener(() => { Click(); FadeThen(gm.GoToTitle); });

            for (int i = 0; i < cards.Length; i++)
            {
                var id = (UpgradeId)i;
                cards[i].Setup(id, i);
                cards[i].Button.onClick.AddListener(() => TryBuy(id));
            }

            musicSlider.SetValueWithoutNotify(AudioGain.Music);
            sfxSlider.SetValueWithoutNotify(AudioGain.Effects);
            musicSlider.onValueChanged.AddListener(v => AudioGain.Music = v);
            sfxSlider.onValueChanged.AddListener(v =>
            {
                AudioGain.Effects = v;
                AudioManager.Play(Sfx.Pickup, 0.7f);
            });

            if (goalText != null)
                goalText.text = "Mục tiêu: bảo vệ rừng đèn lồng qua " + GameManager.TotalWaves + " đợt";
            lastAutoFire = !player.AutoFire; // buộc vẽ dòng gợi ý ở khung hình đầu
            OnHealthChanged(player.Health.HP, player.Health.MaxHP);
            StartCoroutine(FadeOverlay(1f, 0f, 0.5f));
        }

        void OnDestroy()
        {
            if (gm != null)
            {
                gm.StateChanged -= OnStateChanged;
                gm.WaveStarted -= OnWaveStarted;
                gm.WaveCleared -= OnWaveCleared;
                gm.DropsChanged -= OnDropsChanged;
            }
            if (player != null && player.Health != null)
                player.Health.Changed -= OnHealthChanged;
            if (shop != null)
                shop.Purchased -= OnPurchased;
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (gm == null)
                return;
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-10f * dt);

            // Số đếm lên dần, không nhảy cóc.
            shownScore = Mathf.Abs(gm.Score - shownScore) < 0.5f ? gm.Score : Mathf.Lerp(shownScore, gm.Score, k);
            shownDrops = Mathf.Abs(gm.LightDrops - shownDrops) < 0.5f ? gm.LightDrops : Mathf.Lerp(shownDrops, gm.LightDrops, k);
            scoreText.text = "ĐIỂM  " + Mathf.RoundToInt(shownScore);
            dropsText.text = Mathf.RoundToInt(shownDrops).ToString();
            waveText.text = gm.Wave > 0 ? "ĐỢT " + gm.Wave + "/" + GameManager.TotalWaves : "ĐỢT -";

            UpdateBossBar(k);
            UpdatePowerText();
            UpdateHint();

            if (gm.State == GameState.Title && promptText != null)
            {
                var c = promptText.color;
                c.a = Mathf.Lerp(0.5f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f));
                promptText.color = c;
            }

            if (gm.State == GameState.Shop)
            {
                int key = InputReader.ShopKeyPressed();
                if (key >= 0 && key < cards.Length)
                    TryBuy((UpgradeId)key);
                if (InputReader.EnterPressed)
                {
                    Click();
                    gm.NextWave();
                }
            }
            else if ((gm.State == GameState.Won || gm.State == GameState.Lost) && InputReader.EnterPressed)
            {
                FadeThen(gm.Restart);
            }
        }

        // ---------- Sự kiện từ GameManager ----------

        void OnStateChanged(GameState from, GameState to)
        {
            Deselect();
            switch (to)
            {
                case GameState.Title:
                    Show(titlePanel);
                    Hide(hud);
                    Hide(pausePanel);
                    Hide(shopPanel);
                    Hide(endPanel);
                    bestText.text = gm.BestScore > 0 ? "Kỷ lục: " + gm.BestScore : "Chưa có kỷ lục – hãy là người đầu tiên!";
                    break;
                case GameState.Playing:
                    Hide(titlePanel);
                    Hide(pausePanel);
                    Hide(shopPanel);
                    Hide(endPanel);
                    Show(hud);
                    break;
                case GameState.Paused:
                    Show(pausePanel);
                    break;
                case GameState.Shop:
                    shopSubtitle.text = "Đã qua đợt " + gm.Wave + " – chuẩn bị cho đợt " + (gm.Wave + 1) + "/" + GameManager.TotalWaves;
                    RefreshShop();
                    Show(shopPanel);
                    break;
                case GameState.Won:
                case GameState.Lost:
                    ShowEnd(to == GameState.Won);
                    break;
            }
        }

        void OnWaveStarted(int wave)
        {
            if (wave >= GameManager.TotalWaves)
                ShowBanner("ĐỢT CUỐI: BƯỚM ĐÊM CHÚA!", Palette.ThornRose);
            else
                ShowBanner("ĐỢT " + wave, Palette.Firefly);
        }

        void OnWaveCleared(int wave)
        {
            if (wave < GameManager.TotalWaves)
                ShowBanner("ĐÃ QUA ĐỢT " + wave + "!  +" + (GameManager.WaveClearBonusPerWave * wave), Palette.Mint);
        }

        void OnDropsChanged()
        {
            if (dropsGroup != null && gameObject.activeInHierarchy)
            {
                if (dropsPopRoutine != null)
                    StopCoroutine(dropsPopRoutine);
                dropsPopRoutine = StartCoroutine(Ease.Tween(0.18f, t => dropsGroup.localScale = Vector3.one * Mathf.LerpUnclamped(1.18f, 1f, t), Ease.OutBack));
            }
            if (gm != null && gm.State == GameState.Shop)
                RefreshShop();
        }

        void OnHealthChanged(int hp, int max)
        {
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].gameObject.SetActive(i < max);
                hearts[i].sprite = i < hp ? heartFull : heartEmpty;
            }
            int changed = Mathf.Clamp(hp, 0, hearts.Length - 1);
            if (hearts.Length > 0 && gameObject.activeInHierarchy)
            {
                var rt = hearts[changed].rectTransform;
                StartCoroutine(Ease.Tween(0.3f, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(1.4f, 1f, t), Ease.OutBack));
            }
            if (gm != null && gm.State == GameState.Shop)
                RefreshShop();
        }

        void OnPurchased(UpgradeId id)
        {
            RefreshShop();
        }

        // ---------- Kho ----------

        void TryBuy(UpgradeId id)
        {
            if (gm.State != GameState.Shop)
                return;
            int i = (int)id;
            if (shop.TryBuy(id))
            {
                cards[i].Pop();
                Flash(Palette.Lantern, 0.12f);
            }
            else
            {
                cards[i].Shake();
            }
        }

        void RefreshShop()
        {
            if (cards == null)
                return;
            foreach (var c in cards)
                c.Refresh(shop, player);
            shopDropsText.text = gm.LightDrops.ToString();
            var w = player.Weapon;
            statsText.text = "Sát thương " + w.Damage.ToString("0.0") + "   ·   Bắn mỗi " + w.FireInterval.ToString("0.00") + " s   ·   "
                + w.Rays + " tia   ·   Nam châm " + w.MagnetRadius.ToString("0.0") + "   ·   Máu " + player.Health.HP + "/" + player.Health.MaxHP;
        }

        // ---------- Kết thúc ----------

        void ShowEnd(bool won)
        {
            Hide(hud);
            Hide(pausePanel);
            Hide(shopPanel);
            if (bossBar != null)
                bossBar.SetActive(false);

            endTitle.text = won ? "CHIẾN THẮNG!" : "ÁNH SÁNG ĐÃ TẮT";
            endTitle.color = won ? Palette.Firefly : Palette.ThornRose;
            endSubtitle.text = won
                ? "Rừng Đèn Lồng đã được bảo vệ. Cảm ơn Lumi!"
                : "Bướm Đêm Bóng Tối đã nuốt mất ánh sáng... Thử lại nhé!";
            endStats.text = "Điểm: " + gm.Score + "\nĐợt: " + gm.Wave + "/" + GameManager.TotalWaves
                + "\nKỷ lục: " + gm.BestScore + (gm.IsNewBest ? "   – KỶ LỤC MỚI!" : string.Empty);

            // Khoảnh khắc: chớp → nhạc → tiêu đề bật ra.
            Flash(won ? Palette.Firefly : Palette.ThornRose, 0.6f);
            if (won)
            {
                for (int i = 0; i < 4; i++)
                    FxManager.Burst(new Vector2(UnityEngine.Random.Range(-5f, 5f), UnityEngine.Random.Range(-1f, 3f)),
                        i % 2 == 0 ? Palette.Firefly : Palette.Mint, 30, 5f, 0.25f);
            }
            Show(endPanel);
            var rt = endTitle.rectTransform;
            rt.localScale = Vector3.zero;
            StartCoroutine(DelayedTween(0.05f, 0.35f, t => rt.localScale = Vector3.one * t, Ease.OutBack));
        }

        // ---------- HUD phụ ----------

        void UpdateBossBar(float k)
        {
            var boss = gm.ActiveBoss;
            bool show = boss != null && gm.State == GameState.Playing;
            if (bossBar.activeSelf != show)
            {
                bossBar.SetActive(show);
                // Thanh máu trùm thế chỗ dòng "ĐỢT" và mục tiêu để không che con trùm.
                waveText.gameObject.SetActive(!show);
                if (goalText != null)
                    goalText.gameObject.SetActive(!show);
            }
            if (boss == null)
            {
                shownBossFill = 1f;
                return;
            }
            shownBossFill = Mathf.Lerp(shownBossFill, boss.HealthFraction, k);
            bossBarFill.fillAmount = shownBossFill;
            bossBarFill.color = boss.InPhaseTwo ? Palette.ThornRose : Palette.MothViolet;
            if (bossName != null)
                bossName.text = boss.InPhaseTwo ? "BƯỚM ĐÊM CHÚA – NỔI GIẬN" : "BƯỚM ĐÊM CHÚA";
        }

        void UpdatePowerText()
        {
            string s = string.Empty;
            if (player.Health.IsShielded)
                s += "Khiên Sáng " + player.Health.ShieldTimeLeft.ToString("0.0") + " s";
            if (player.Weapon.TripleShotTimeLeft > 0f)
                s += (s.Length > 0 ? "   ·   " : string.Empty) + "Đạn Chùm " + player.Weapon.TripleShotTimeLeft.ToString("0.0") + " s";
            if (s != lastPowerText)
            {
                lastPowerText = s;
                powerText.text = s;
            }
        }

        void UpdateHint()
        {
            if (player.AutoFire != lastAutoFire)
            {
                lastAutoFire = player.AutoFire;
                hintText.text = "Di chuyển: WASD / mũi tên   ·   Giữ SPACE / J để bắn   ·   F: tự bắn [" + (lastAutoFire ? "BẬT" : "TẮT") + "]   ·   Esc: tạm dừng";
                if (gm.Wave > 1)
                    hintVisibleUntil = Time.unscaledTime + 3f;
            }
            // Dòng gợi ý chỉ hiện ở đợt đầu (và 3 giây sau khi bấm F), để không đè lên hàng đèn lồng suốt trận.
            bool show = gm.Wave <= 1 || Time.unscaledTime < hintVisibleUntil;
            var c = hintText.color;
            c.a = Mathf.MoveTowards(c.a, show ? 0.85f : 0f, Time.unscaledDeltaTime * 1.5f);
            hintText.color = c;
        }

        // ---------- Banner, chớp, chuyển cảnh ----------

        public void ShowBanner(string text, Color color)
        {
            if (banner == null || !gameObject.activeInHierarchy)
                return;
            bannerText.text = text;
            bannerText.color = color;
            if (bannerRoutine != null)
                StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(BannerRoutine());
        }

        IEnumerator BannerRoutine()
        {
            banner.gameObject.SetActive(true);
            banner.alpha = 1f;
            var rt = (RectTransform)bannerText.transform;
            yield return Ease.Tween(0.35f, t => rt.localScale = Vector3.one * t, Ease.OutBack);
            float hold = 1.1f;
            while (hold > 0f)
            {
                hold -= Time.unscaledDeltaTime;
                yield return null;
            }
            yield return Ease.Tween(0.2f, t => rt.localScale = Vector3.one * (1f - t), Ease.OutCubic);
            banner.gameObject.SetActive(false);
            bannerRoutine = null;
        }

        public void Flash(Color color, float alpha)
        {
            if (flashOverlay == null || !gameObject.activeInHierarchy)
                return;
            if (flashRoutine != null)
                StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Ease.Tween(0.12f, t => flashOverlay.color = Palette.WithAlpha(color, alpha * (1f - t)), Ease.OutCubic));
        }

        void FadeThen(Action action)
        {
            if (transitioning)
                return;
            transitioning = true;
            StartCoroutine(FadeThenRoutine(action));
        }

        IEnumerator FadeThenRoutine(Action action)
        {
            yield return FadeOverlay(fadeOverlay.color.a, 1f, 0.3f);
            action();
        }

        IEnumerator FadeOverlay(float from, float to, float seconds)
        {
            fadeOverlay.raycastTarget = to > 0.5f;
            yield return Ease.Tween(seconds, t => SetAlpha(fadeOverlay, Mathf.Lerp(from, to, t)), Ease.OutCubic);
        }

        IEnumerator DelayedTween(float delay, float seconds, Action<float> apply, Func<float, float> ease)
        {
            while (delay > 0f)
            {
                delay -= Time.unscaledDeltaTime;
                yield return null;
            }
            yield return Ease.Tween(seconds, apply, ease);
        }

        // ---------- Bảng (panel) ----------

        void Show(CanvasGroup g)
        {
            if (g == null)
                return;
            bool wasVisible = g.gameObject.activeSelf && g.alpha > 0.99f;
            g.gameObject.SetActive(true);
            g.interactable = true;
            g.blocksRaycasts = true;
            if (wasVisible)
                return;
            Run(g, PanelRoutine(g, true));
        }

        void Hide(CanvasGroup g)
        {
            if (g == null || !g.gameObject.activeSelf)
                return;
            g.interactable = false;
            g.blocksRaycasts = false;
            Run(g, PanelRoutine(g, false));
        }

        void Run(CanvasGroup g, IEnumerator routine)
        {
            if (panelRoutines.TryGetValue(g, out var r) && r != null)
                StopCoroutine(r);
            panelRoutines[g] = gameObject.activeInHierarchy ? StartCoroutine(routine) : null;
        }

        IEnumerator PanelRoutine(CanvasGroup g, bool show)
        {
            float from = g.alpha;
            float to = show ? 1f : 0f;
            var box = g.transform.Find("Box");
            yield return Ease.Tween(show ? 0.28f : 0.18f, t =>
            {
                g.alpha = Mathf.Lerp(from, to, t);
                if (box != null && show)
                    box.localScale = Vector3.one * Mathf.LerpUnclamped(0.92f, 1f, t);
            }, show ? (Func<float, float>)Ease.OutBack : Ease.OutCubic);
            g.alpha = to;
            if (!show)
                g.gameObject.SetActive(false);
            panelRoutines[g] = null;
        }

        static void HideInstant(CanvasGroup g)
        {
            if (g == null)
                return;
            g.alpha = 0f;
            g.interactable = false;
            g.blocksRaycasts = false;
            g.gameObject.SetActive(false);
        }

        static void SetAlpha(UnityEngine.UI.Image img, float a)
        {
            if (img == null)
                return;
            var c = img.color;
            c.a = a;
            img.color = c;
        }

        static void Deselect()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        static void Click()
        {
            AudioManager.Play(Sfx.UiClick, 0.8f);
        }
    }
}
