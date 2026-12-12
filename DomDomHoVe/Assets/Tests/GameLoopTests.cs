using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace DomDom.Tests
{
    /// <summary>
    /// Kiểm thử chế độ chơi (PlayMode) trên scene Game thật: vòng chơi, va chạm vật lý,
    /// kho nâng cấp, thắng/thua, tạm dừng, dữ liệu thiết kế và tài nguyên.
    /// </summary>
    public class GameLoopTests
    {
        const string BestKey = "DomDom.BestScore";
        bool hadBest;
        int savedBest;

        GameManager gm;
        UIManager ui;
        PlayerController player;

        // ------------------------------------------------------------------ Chuẩn bị

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadBest = PlayerPrefs.HasKey(BestKey);
            savedBest = PlayerPrefs.GetInt(BestKey, 0);
            GameManager.SkipTitleOnNextLoad = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            Bind();
            Assert.IsNotNull(gm, "Không có GameManager trong scene");
            Assert.IsNotNull(ui, "Không có UIManager trong scene");
            Assert.IsNotNull(player, "Không có người chơi trong scene");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            GameManager.SkipTitleOnNextLoad = false;
            if (hadBest) PlayerPrefs.SetInt(BestKey, savedBest);
            else PlayerPrefs.DeleteKey(BestKey);
            PlayerPrefs.Save();
            yield return null;
        }

        void Bind()
        {
            gm = GameManager.Instance;
            ui = UIManager.Instance;
            player = PlayerController.Instance;
        }

        static IEnumerator Until(Func<bool> condition, float timeoutSeconds, string what)
        {
            float t = 0f;
            while (!condition())
            {
                t += Time.unscaledDeltaTime;
                if (t > timeoutSeconds)
                    Assert.Fail("Hết thời gian chờ: " + what);
                yield return null;
            }
        }

        IEnumerator StartPlaying(bool autoFire = false)
        {
            gm.StartRun();
            player.AutoFire = autoFire;
            Assert.AreEqual(GameState.Playing, gm.State);
            yield return null;
        }

        void KillAllEnemies()
        {
            foreach (var e in gm.Waves.Alive.ToArray())
                if (e != null && e.IsAlive)
                    e.TakeDamage(e.MaxHP * 10f + 100f);
        }

        static GameObject PrivateRef(object target, string field)
        {
            var f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            return f.GetValue(target) as GameObject;
        }

        // ------------------------------------------------------------------ Vòng chơi

        [UnityTest]
        public IEnumerator Boot_ShowsTitleScreen()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(GameState.Title, gm.State);
            Assert.IsTrue(ui.IsVisible(ui.TitlePanel), "Màn hình tiêu đề phải hiện");
            Assert.IsFalse(ui.IsVisible(ui.Hud), "HUD phải ẩn ở màn hình tiêu đề");
            Assert.AreEqual(0, gm.Waves.AliveCount);
        }

        [UnityTest]
        public IEnumerator StartRun_SpawnsFirstWave()
        {
            yield return StartPlaying();
            Assert.AreEqual(1, gm.Wave);
            yield return Until(() => gm.Waves.PendingSpawns == 0 && gm.Waves.AliveCount > 0, 15f, "quái đợt 1 xuất hiện");
            Assert.AreEqual(WaveManager.EnemyCount(1), gm.Waves.AliveCount, "Đợt 1 phải có đủ số quái theo thiết kế");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(ui.IsVisible(ui.Hud), "HUD phải hiện khi chơi");
            Assert.IsFalse(ui.IsVisible(ui.TitlePanel));
            foreach (var e in gm.Waves.Alive)
                Assert.AreEqual(EnemyKind.AshMoth, e.Data.kind, "Đợt 1 chỉ có Bướm Tro");
        }

        [UnityTest]
        public IEnumerator ClearingWave_OpensShop_BuyDeny_ThenNextWave()
        {
            yield return StartPlaying();
            int scoreBefore = gm.Score;
            yield return Until(() =>
            {
                KillAllEnemies();
                return gm.State != GameState.Playing || (!gm.Waves.WaveActive && gm.Waves.AliveCount == 0);
            }, 20f, "dọn sạch đợt 1");
            yield return Until(() => gm.State == GameState.Shop, 5f, "mở Kho Trang Bị");
            Assert.GreaterOrEqual(gm.Score - scoreBefore, WaveManager.EnemyCount(1) * 10 + GameManager.WaveClearBonusPerWave);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(ui.IsVisible(ui.ShopPanel), "Bảng Kho phải hiện");

            var shop = Object.FindFirstObjectByType<UpgradeShop>();
            gm.AddDrops(60);
            int drops = gm.LightDrops;
            Assert.IsTrue(shop.TryBuy(UpgradeId.Damage), "Đủ Giọt Sáng thì phải mua được");
            Assert.AreEqual(drops - UpgradeShop.Costs[(int)UpgradeId.Damage][0], gm.LightDrops);
            Assert.AreEqual(1, player.Weapon.DamageLevel);
            Assert.AreEqual(1.5f, player.Weapon.Damage, 1e-4f);
            yield return null;
            Assert.AreEqual(UpgradeShop.Costs[(int)UpgradeId.Damage][1] + " Giọt Sáng", ui.Cards[(int)UpgradeId.Damage].CostLabel, "Thẻ phải cập nhật giá cấp kế");

            Assert.IsTrue(gm.TrySpend(gm.LightDrops));
            Assert.IsFalse(shop.TryBuy(UpgradeId.Spread), "Không đủ Giọt Sáng thì không mua được");
            Assert.AreEqual(0, player.Weapon.SpreadLevel);
            Assert.IsFalse(shop.IsAvailable(UpgradeId.Heal), "Đầy máu thì không bán Hồi Máu");

            gm.NextWave();
            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.AreEqual(2, gm.Wave);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(ui.IsVisible(ui.ShopPanel));
        }

        [UnityTest]
        public IEnumerator TakeHit_HasInvulnerabilityFrames()
        {
            yield return StartPlaying();
            var h = player.Health;
            Assert.AreEqual(PlayerHealth.BaseMaxHP, h.HP);
            Assert.IsTrue(h.TakeHit());
            Assert.AreEqual(PlayerHealth.BaseMaxHP - 1, h.HP);
            Assert.IsFalse(h.TakeHit(), "Trong thời gian bất tử không được mất máu");
            Assert.AreEqual(PlayerHealth.BaseMaxHP - 1, h.HP);
            yield return new WaitForSeconds(PlayerHealth.InvulnerableTime + 0.15f);
            Assert.IsTrue(h.TakeHit());
            Assert.AreEqual(PlayerHealth.BaseMaxHP - 2, h.HP);
        }

        [UnityTest]
        public IEnumerator LosingAllLight_ShowsEnd_AndRestartGivesCleanRun()
        {
            yield return StartPlaying();
            gm.AddScore(123);
            for (int i = 0; i < PlayerHealth.BaseMaxHP; i++)
                player.Health.LoseLight();
            Assert.AreEqual(GameState.Lost, gm.State);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsTrue(ui.IsVisible(ui.EndPanel), "Màn hình kết thúc phải hiện");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Hit-stop phải trả lại tốc độ thời gian");

            var old = gm;
            gm.Restart();
            yield return Until(() => GameManager.Instance != null && GameManager.Instance != old, 5f, "tải lại scene");
            Bind();
            yield return Until(() => gm.State == GameState.Playing, 3f, "vào thẳng lượt mới");
            Assert.AreEqual(1, gm.Wave);
            Assert.AreEqual(0, gm.Score);
            Assert.AreEqual(0, gm.LightDrops);
            Assert.AreEqual(PlayerHealth.BaseMaxHP, player.Health.HP);
            Assert.IsFalse(GameManager.SkipTitleOnNextLoad, "Cờ bỏ qua tiêu đề phải được xóa sau khi dùng");
        }

        [UnityTest]
        public IEnumerator PauseAndResume_ControlsTime()
        {
            yield return StartPlaying();
            yield return new WaitForSeconds(0.3f);
            gm.Pause();
            Assert.AreEqual(GameState.Paused, gm.State);
            Assert.AreEqual(0f, Time.timeScale);
            yield return new WaitForSecondsRealtime(0.45f);
            Assert.IsTrue(ui.IsVisible(ui.PausePanel));
            gm.Resume();
            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(ui.IsVisible(ui.PausePanel));
        }

        [UnityTest]
        public IEnumerator FullRun_ReachesBoss_AndWins()
        {
            yield return StartPlaying();
            player.Health.ActivateShield(100000f);
            bool sawBoss = false;
            yield return Until(() =>
            {
                if (gm.State == GameState.Playing)
                {
                    Time.timeScale = 6f;
                    if (gm.ActiveBoss != null)
                        sawBoss = true;
                    KillAllEnemies();
                }
                else if (gm.State == GameState.Shop)
                {
                    gm.NextWave();
                }
                return gm.State == GameState.Won || gm.State == GameState.Lost;
            }, 150f, "chơi hết 8 đợt");
            Time.timeScale = 1f;
            Assert.AreEqual(GameState.Won, gm.State, "Phải thắng sau khi hạ Bướm Đêm Chúa");
            Assert.IsTrue(sawBoss, "Đợt 8 phải có trùm");
            Assert.AreEqual(GameManager.TotalWaves, gm.Wave);
            Assert.Greater(gm.Score, 1000);
            Assert.GreaterOrEqual(PlayerPrefs.GetInt(BestKey, 0), gm.Score, "Kỷ lục phải được lưu");
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsTrue(ui.IsVisible(ui.EndPanel));
        }

        // ------------------------------------------------------------------ Va chạm vật lý thật

        [UnityTest]
        public IEnumerator PlayerBullet_DamagesEnemy_ThroughPhysics()
        {
            yield return StartPlaying();
            yield return Until(() => gm.Waves.Alive.Any(e => e.IsPatrolling), 10f, "quái vào vị trí tuần tra");
            var enemy = gm.Waves.Alive.First(e => e.IsPatrolling);
            float hp = enemy.HP;
            var prefab = PrivateRef(player.Weapon, "bulletPrefab");
            BulletPatterns.Fire(prefab, (Vector2)enemy.transform.position + Vector2.down * 0.3f, Vector2.up, 14f, 1f);
            yield return Until(() => !enemy.IsAlive || enemy.HP < hp, 2f, "đạn người chơi trúng quái");
        }

        [UnityTest]
        public IEnumerator EnemyBullet_HitsPlayer_ThroughPhysics()
        {
            yield return StartPlaying();
            yield return new WaitForSeconds(0.2f);
            int hp = player.Health.HP;
            BulletPatterns.Fire(gm.Waves.EnemyBulletPrefab, (Vector2)player.transform.position + Vector2.up * 0.8f, Vector2.down, 5f, 1f);
            yield return Until(() => player.Health.HP < hp, 2f, "đạn quái trúng người chơi");
            Assert.AreEqual(hp - 1, player.Health.HP);
        }

        [UnityTest]
        public IEnumerator Pickups_AreCollected_ThroughPhysics()
        {
            yield return StartPlaying();
            yield return new WaitForSeconds(0.2f);
            int drops = gm.LightDrops;
            DropSystem.Instance.Spawn(PickupType.LightDrop, (Vector2)player.transform.position + Vector2.up * 0.6f, Vector2.zero);
            yield return Until(() => gm.LightDrops == drops + 1, 3f, "nhặt Giọt Sáng");

            player.Health.LoseLight();
            int hp = player.Health.HP;
            DropSystem.Instance.Spawn(PickupType.Heart, (Vector2)player.transform.position + Vector2.up * 0.4f, Vector2.zero);
            yield return Until(() => player.Health.HP == hp + 1, 3f, "nhặt Trái Tim");

            DropSystem.Instance.Spawn(PickupType.Shield, (Vector2)player.transform.position + Vector2.up * 0.4f, Vector2.zero);
            yield return Until(() => player.Health.IsShielded, 3f, "nhặt Khiên Sáng");

            DropSystem.Instance.Spawn(PickupType.TripleShot, (Vector2)player.transform.position + Vector2.up * 0.4f, Vector2.zero);
            yield return Until(() => player.Weapon.TripleShotTimeLeft > 0f, 3f, "nhặt Đạn Chùm");
            Assert.AreEqual(3, player.Weapon.Rays, "Đạn Chùm cộng thêm 2 tia");
        }

        [UnityTest]
        public IEnumerator PlayerMovement_StaysInPlayArea()
        {
            yield return StartPlaying();
            player.MoveOverride = new Vector2(1f, 1f);
            yield return new WaitForSeconds(2f);
            Assert.LessOrEqual(player.transform.position.y, PlayerController.TopLimitY + 0.01f, "Không được bay quá nửa dưới màn hình");
            Assert.LessOrEqual(player.transform.position.x, CameraBounds.HalfWidth, "Không được ra khỏi màn hình");
            player.MoveOverride = new Vector2(-1f, -1f);
            yield return new WaitForSeconds(2f);
            Assert.GreaterOrEqual(player.transform.position.x, -CameraBounds.HalfWidth);
            Assert.GreaterOrEqual(player.transform.position.y, -CameraBounds.HalfHeight);
            player.MoveOverride = null;
        }

        // ------------------------------------------------------------------ Dữ liệu thiết kế

        [Test]
        public void Design_WaveCompositionAndCosts()
        {
            int[] expected = { 8, 10, 12, 14, 16, 19, 22, 1 };
            for (int w = 1; w <= GameManager.TotalWaves; w++)
                Assert.AreEqual(expected[w - 1], WaveManager.EnemyCount(w), "Số quái đợt " + w);
            Assert.AreEqual(EnemyKind.MothQueen, WaveManager.Composition(8)[0].kind);

            CollectionAssert.AreEqual(new[] { 10, 20, 35, 55, 80 }, UpgradeShop.Costs[(int)UpgradeId.Damage]);
            CollectionAssert.AreEqual(new[] { 10, 18, 30, 45, 65 }, UpgradeShop.Costs[(int)UpgradeId.FireRate]);
            CollectionAssert.AreEqual(new[] { 25, 50, 90 }, UpgradeShop.Costs[(int)UpgradeId.Spread]);
            CollectionAssert.AreEqual(new[] { 8, 16, 28 }, UpgradeShop.Costs[(int)UpgradeId.Magnet]);
            CollectionAssert.AreEqual(new[] { 20, 40, 65 }, UpgradeShop.Costs[(int)UpgradeId.MaxHP]);
            Assert.AreEqual(8, UpgradeShop.HealCost);
            Assert.AreEqual(PlayerWeapon.MaxDamageLevel, UpgradeShop.MaxLevel(UpgradeId.Damage));
            Assert.AreEqual(PlayerHealth.MaxHPCap - PlayerHealth.BaseMaxHP, UpgradeShop.MaxLevel(UpgradeId.MaxHP));
        }

        // ------------------------------------------------------------------ Tài nguyên & hiệu năng

        [UnityTest]
        public IEnumerator Scene_HasNoBrokenMaterials_AudioReady_AndGlyphs()
        {
            yield return null;
            string[] defaults = { "Default-Material", "Sprites-Default", "Default-ParticleSystem", "Default-Line" };
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Assert.IsNotNull(r.sharedMaterial, r.name + " thiếu vật liệu");
                Assert.IsFalse(defaults.Contains(r.sharedMaterial.name), r.name + " dùng vật liệu mặc định " + r.sharedMaterial.name);
                Assert.IsFalse(r.sharedMaterial.shader.name.Contains("InternalError"), r.name + " lỗi shader");
            }

            var audio = AudioManager.Instance;
            Assert.IsNotNull(audio);
            foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
            {
                var clip = audio.Clip(id);
                Assert.IsNotNull(clip, "Thiếu âm thanh " + id);
                Assert.Greater(clip.length, 0.01f, "Âm thanh rỗng " + id);
            }
            Assert.IsNotNull(audio.MusicSource.clip, "Thiếu nhạc nền");
            Assert.IsTrue(audio.MusicSource.isPlaying, "Nhạc nền phải đang phát");

            // Mọi chữ tiếng Việt trên giao diện đều phải có glyph (tìm cả trong phông dự phòng).
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (string.IsNullOrEmpty(t.text))
                    continue;
                bool ok = t.font.HasCharacters(t.text, out uint[] missing, true, true);
                Assert.IsTrue(ok || missing == null || missing.Length == 0,
                    "Chữ '" + t.text + "' trên " + t.name + " thiếu glyph: " + (missing == null ? "" : string.Join(",", missing.Select(m => "U+" + m.ToString("X4")))));
            }
        }

        [UnityTest]
        public IEnumerator Pool_ReusesInstances()
        {
            yield return null;
            var prefab = gm.Waves.EnemyBulletPrefab;
            var spawned = new GameObject[6];
            for (int i = 0; i < spawned.Length; i++)
                spawned[i] = PoolManager.Spawn(prefab, new Vector3(i, 0f, 0f), Quaternion.identity);
            int created = PoolManager.Instance.CountAll(prefab);
            foreach (var go in spawned)
                PoolManager.Despawn(go);
            Assert.AreEqual(0, PoolManager.Instance.CountActive(prefab));
            for (int i = 0; i < spawned.Length; i++)
                spawned[i] = PoolManager.Spawn(prefab, new Vector3(i, 0f, 0f), Quaternion.identity);
            Assert.AreEqual(created, PoolManager.Instance.CountAll(prefab), "Pool phải dùng lại đối tượng cũ");
            foreach (var go in spawned)
                PoolManager.Despawn(go);
        }

        // ------------------------------------------------------------------ Ảnh chụp (chỉ khi đặt DOMDOM_SHOTS)

        [UnityTest]
        public IEnumerator Screenshots_ForReview()
        {
            string dir = Environment.GetEnvironmentVariable("DOMDOM_SHOTS");
            if (string.IsNullOrEmpty(dir))
            {
                Assert.Pass("Bỏ qua: chưa đặt DOMDOM_SHOTS");
                yield break;
            }
            Directory.CreateDirectory(dir);
            yield return new WaitForSecondsRealtime(1.2f);
            Capture(Path.Combine(dir, "1_title.png"));

            gm.StartRun();
            yield return new WaitForSecondsRealtime(4.5f);
            Capture(Path.Combine(dir, "2_wave1.png"));

            // Nhảy tới đợt 6 để thấy đủ loại quái và đạn.
            player.Health.ActivateShield(100000f);
            yield return Until(() =>
            {
                if (gm.State == GameState.Playing) { Time.timeScale = 6f; KillAllEnemies(); }
                else if (gm.State == GameState.Shop && gm.Wave < 5) gm.NextWave();
                return gm.State == GameState.Shop && gm.Wave == 5;
            }, 90f, "tới kho sau đợt 5");
            Time.timeScale = 1f;
            gm.AddDrops(90);
            yield return new WaitForSecondsRealtime(0.8f);
            Capture(Path.Combine(dir, "3_shop.png"));

            gm.NextWave();
            player.Health.ActivateShield(0.01f);
            yield return new WaitForSecondsRealtime(7f);
            Capture(Path.Combine(dir, "4_wave6.png"));

            gm.Pause();
            yield return new WaitForSecondsRealtime(0.6f);
            Capture(Path.Combine(dir, "5_pause.png"));
            gm.Resume();

            player.Health.ActivateShield(100000f);
            yield return Until(() =>
            {
                if (gm.State == GameState.Playing)
                {
                    Time.timeScale = 6f;
                    if (gm.ActiveBoss == null) KillAllEnemies();
                }
                else if (gm.State == GameState.Shop) gm.NextWave();
                return gm.ActiveBoss != null && gm.ActiveBoss.HasArrived;
            }, 90f, "trùm xuất hiện");
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(3f);
            Capture(Path.Combine(dir, "6_boss.png"));

            yield return Until(() =>
            {
                if (gm.State == GameState.Playing) KillAllEnemies();
                return gm.State == GameState.Won;
            }, 20f, "thắng");
            yield return new WaitForSecondsRealtime(1f);
            Capture(Path.Combine(dir, "7_win.png"));

            var old = gm;
            gm.GoToTitle();
            yield return Until(() => GameManager.Instance != null && GameManager.Instance != old, 5f, "về màn hình chính");
            Bind();
            yield return new WaitForSecondsRealtime(1.5f);
            Capture(Path.Combine(dir, "8_title_again.png"));
        }

        static void Capture(string path)
        {
            var cam = Camera.main;
            var canvas = Object.FindFirstObjectByType<Canvas>();
            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var mode = canvas.renderMode;
            int order = canvas.sortingOrder;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 1000;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            canvas.renderMode = mode;
            canvas.sortingOrder = order;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
            Debug.Log("[DomDom] Đã chụp " + path);
        }
    }
}
