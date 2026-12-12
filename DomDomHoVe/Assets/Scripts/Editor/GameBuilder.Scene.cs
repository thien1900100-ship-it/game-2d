using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DomDom.EditorTools
{
    public static partial class GameBuilder
    {
        static void BuildScene(UnityEngine.SceneManagement.Scene scene, EnemySet data, PrefabSet prefabs, VolumeProfile profile)
        {

            // ---------- Camera, ánh sáng, hậu kỳ ----------
            var rig = new GameObject("CameraRig");
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rig.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.NightSky;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            var shake = camGo.AddComponent<CameraShake>();

            var globalLightGo = new GameObject("Global Light 2D");
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = Palette.Moonlight;
            globalLight.intensity = 1f;

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;

            BuildBackground();
            BuildLanterns();

            // ---------- Quản lý ----------
            var managers = new GameObject("Managers");
            var gm = managers.AddComponent<GameManager>();
            var waves = managers.AddComponent<WaveManager>();
            var shop = managers.AddComponent<UpgradeShop>();
            var drops = managers.AddComponent<DropSystem>();
            managers.AddComponent<PoolManager>();
            managers.AddComponent<AudioManager>();
            var fx = managers.AddComponent<FxManager>();
            var burst = BuildBurstSystem(managers.transform);

            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.player);
            playerGo.transform.position = PlayerController.SpawnPosition;
            var player = playerGo.GetComponent<PlayerController>();

            SetRef(gm, "waveManager", waves);
            SetRef(gm, "player", player);
            SetRef(waves, "ashMoth", data.ash);
            SetRef(waves, "thornMoth", data.thorn);
            SetRef(waves, "tarBeetle", data.beetle);
            SetRef(waves, "mothQueen", data.queen);
            SetRef(waves, "enemyBulletPrefab", prefabs.enemyBullet);
            SetRef(waves, "bossBulletPrefab", prefabs.bossBullet);
            SetRef(shop, "player", player);
            SetRef(drops, "lightDropPrefab", prefabs.drop);
            SetRef(drops, "heartPrefab", prefabs.heart);
            SetRef(drops, "shieldPrefab", prefabs.shield);
            SetRef(drops, "tripleShotPrefab", prefabs.triple);
            SetRef(fx, "burstSystem", burst);
            SetRef(fx, "floatingTextPrefab", prefabs.floatingText);
            SetRef(fx, "cameraShake", shake);

            foreach (var c in new Component[] { gm, waves, shop, drops, fx })
                RequireAllRefs(c);

            BuildUI(shop, player);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.Exception("Không lưu được scene " + ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ================================================================== Nền

        static void BuildBackground()
        {
            var bg = new GameObject("Background").transform;

            var sky = SpriteObject("Sky", bg, S("bg_sky"), false, -100);
            sky.transform.localScale = new Vector3(70f, 1f, 1f);

            ParallaxStrip(bg, "Stars", S("bg_stars"), 0f, -95, false, 0.05f, 0f, 0f);
            var moon = SpriteObject("Moon", bg, S("bg_moon"), false, -85);
            moon.transform.localPosition = new Vector3(6.2f, 3.4f, 0f);
            ParallaxStrip(bg, "FarForest", S("bg_far"), -3.2f, -80, true, 0.12f, 0f, 0f);
            ParallaxStrip(bg, "Mist", S("bg_mist"), -3.0f, -70, false, 0.3f, 0.08f, 0.4f);
            ParallaxStrip(bg, "NearForest", S("bg_near"), -3.8f, -60, true, 0.5f, 0f, 0f);

            // Đom đóm nhỏ trôi lơ lửng (chỉ trang trí).
            var motes = new GameObject("Motes");
            motes.transform.SetParent(bg, false);
            var ps = motes.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Firefly, Palette.Mint);
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 8f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(20f, 10f, 0.1f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.2f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(FadeInOut());
            var r = motes.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMat;
            r.sortingOrder = -55;
        }

        static void ParallaxStrip(Transform parent, string name, Sprite sprite, float y, int order, bool lit, float speed, float bob, float bobSpeed)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent, false);
            layer.transform.localPosition = new Vector3(0f, y, 0f);
            float w = sprite.bounds.size.x;
            for (int k = -2; k <= 2; k++)
            {
                var tile = SpriteObject(name + "_" + (k + 2), layer.transform, sprite, lit, order);
                tile.transform.localPosition = new Vector3(k * w, 0f, 0f);
            }
            var p = layer.AddComponent<ParallaxLayer>();
            SetValue(p, "speed", speed);
            SetValue(p, "tileWidth", w);
            SetValue(p, "bobAmplitude", bob);
            SetValue(p, "bobSpeed", bobSpeed);
        }

        static Gradient FadeInOut()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // ================================================================== Đèn lồng

        static void BuildLanterns()
        {
            var rowGo = new GameObject("Lanterns");
            var row = rowGo.AddComponent<LanternRow>();
            var rope = SpriteObject("Rope", rowGo.transform, S("ui_pixel"), false, 3, Palette.Mix(Palette.NightLeaf, Palette.Abyss, 0.3f));
            rope.transform.localPosition = new Vector3(0f, -4.3f, 0f);
            rope.transform.localScale = new Vector3(260f, 0.45f, 1f);

            var srs = new List<Object>();
            var lights = new List<Object>();
            for (int i = 0; i < 9; i++)
            {
                var lantern = SpriteObject("Lantern_" + (i + 1), rowGo.transform, S("lantern_lit"), false, 4);
                lantern.transform.localPosition = new Vector3(-8f + 2f * i, -4.85f, 0f);
                var light = PointLight(lantern.transform, Palette.Lantern, 2.1f, 1.1f);
                srs.Add(lantern.GetComponent<SpriteRenderer>());
                lights.Add(light);
            }
            SetArray(row, "lanterns", srs.ToArray());
            SetArray(row, "lights", lights.ToArray());
            SetRef(row, "litSprite", S("lantern_lit"));
            SetRef(row, "unlitSprite", S("lantern_unlit"));
            RequireAllRefs(row);
        }

        // ================================================================== Hạt nổ

        static ParticleSystem BuildBurstSystem(Transform parent)
        {
            var go = new GameObject("BurstFx");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 0.5f;
            main.startSpeed = 0f;
            main.startSize = 0.2f;
            main.maxParticles = 3000;
            main.gravityModifier = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(g);

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = new ParticleSystem.MinMaxCurve(100f);
            limit.drag = new ParticleSystem.MinMaxCurve(3f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = 60;
            return ps;
        }

        // ================================================================== Giao diện

        static readonly Color PanelColor = Palette.WithAlpha(Palette.Mix(Palette.FarForest, Palette.Abyss, 0.35f), 0.96f);
        static readonly Color ButtonColor = Palette.Mix(Palette.FarForest, Palette.MothViolet, 0.45f);

        static void BuildUI(UpgradeShop shop, PlayerController player)
        {
            var canvasGo = new GameObject("UI", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = canvasGo.transform;

            BuildHud(root);
            BuildBanner(root);
            BuildTitle(root);
            BuildPause(root);
            var cards = BuildShop(root);
            BuildEnd(root);

            var flash = Img(Stretch("FlashOverlay", root), S("ui_pixel"), Palette.WithAlpha(Palette.Paper, 0f));
            flash.raycastTarget = false;
            var fade = Img(Stretch("FadeOverlay", root), S("ui_pixel"), Palette.Abyss);
            fade.raycastTarget = true;

            var ui = canvasGo.AddComponent<UIManager>();
            AutoBind(ui, root);
            SetArray(ui, "cards", cards);
            SetRef(ui, "heartFull", S("ui_heart_full"));
            SetRef(ui, "heartEmpty", S("ui_heart_empty"));
            SetRef(ui, "shop", shop);
            SetRef(ui, "player", player);
            RequireAllRefs(ui);
        }

        static void BuildHud(Transform root)
        {
            var hud = Group("Hud", root, null);

            var hearts = Rect("HeartsRow", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(560f, 60f));
            var h = hearts.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = false;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            for (int i = 0; i < PlayerHealth.MaxHPCap; i++)
            {
                var heart = Img(Rect("Heart" + (i + 1), hearts, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(58f, 58f)), S("ui_heart_full"), Color.white);
                heart.preserveAspect = true;
            }

            var dropsGroup = Rect("DropsGroup", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -98f), new Vector2(240f, 56f));
            var icon = Img(Rect("DropIcon", dropsGroup, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(52f, 52f)), S("pickup_drop"), Color.white);
            icon.preserveAspect = true;
            Text("DropsText", dropsGroup, "0", 42, Palette.Firefly, TextAlignmentOptions.Left, new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(170f, 56f));

            Text("WaveText", hud, "ĐỢT 1/8", 48, Palette.Firefly, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(700f, 64f));
            Text("GoalText", hud, "Mục tiêu", 24, Palette.WithAlpha(Palette.Paper, 0.75f), TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(1000f, 36f));
            Text("ScoreText", hud, "ĐIỂM  0", 44, Palette.Paper, TextAlignmentOptions.Right, new Vector2(1f, 1f), new Vector2(-36f, -26f), new Vector2(560f, 60f));
            Text("PowerText", hud, "", 26, Palette.Mint, TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(38f, -162f), new Vector2(760f, 40f));
            Text("HintText", hud, "", 22, Palette.WithAlpha(Palette.Paper, 0.8f), TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(1600f, 34f));

            var bossBar = Rect("BossBar", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(920f, 42f));
            var back = Img(StretchIn("Back", bossBar, 0f), S("ui_panel"), Palette.WithAlpha(Palette.Abyss, 0.8f), sliced: true, ppuMultiplier: 3f);
            back.raycastTarget = false;
            var fill = Img(StretchIn("BossBarFill", bossBar, 6f), S("ui_pixel"), Palette.MothViolet);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            Text("BossName", bossBar, "BƯỚM ĐÊM CHÚA", 24, Palette.Paper, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 42f));
        }

        static void BuildBanner(Transform root)
        {
            var banner = Group("Banner", root, null);
            banner.GetComponent<CanvasGroup>().blocksRaycasts = false;
            Text("BannerText", banner, "ĐỢT 1", 104, Palette.Firefly, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(1700f, 170f));
        }

        static void BuildTitle(Transform root)
        {
            var panel = Group("TitlePanel", root, Palette.WithAlpha(Palette.Abyss, 0.45f));
            var box = Rect("Box", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 860f));

            var lumi = Img(Rect("Lumi", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(230f, 230f)), S("player"), Color.white);
            lumi.preserveAspect = true;
            lumi.raycastTarget = false;
            Text("GameTitle", box, "ĐOM ĐÓM HỘ VỆ", 136, Palette.Firefly, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1500f, 170f));
            Text("Tagline", box, "Giúp Lumi bảo vệ Rừng Đèn Lồng khỏi bầy Bướm Đêm Bóng Tối qua 8 đợt", 34, Palette.WithAlpha(Palette.Paper, 0.9f),
                TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1400f, 50f));
            Text("PromptText", box, "Nhấn ENTER hoặc SPACE để bắt đầu", 46, Palette.Paper, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -95f), new Vector2(1400f, 64f));
            Text("BestText", box, "", 30, Palette.Lantern, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(1400f, 44f));
            Text("Controls", box, "WASD / mũi tên: di chuyển   ·   SPACE / J: bắn   ·   F: bật/tắt tự bắn   ·   Esc: tạm dừng", 24,
                Palette.WithAlpha(Palette.Paper, 0.7f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -225f), new Vector2(1400f, 40f));
        }

        static void BuildPause(Transform root)
        {
            var panel = Group("PausePanel", root, Palette.WithAlpha(Palette.Abyss, 0.6f));
            var box = Rect("Box", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 720f));
            Img(box, S("ui_panel"), PanelColor, sliced: true);

            Text("Heading", box, "TẠM DỪNG", 66, Palette.Firefly, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 280f), new Vector2(700f, 90f));
            MakeButton("ResumeButton", box, "Tiếp tục  (Esc)", new Vector2(0f, 160f), new Vector2(480f, 84f));
            MakeButton("RestartButton", box, "Chơi lại", new Vector2(0f, 60f), new Vector2(480f, 84f));
            MakeButton("TitleButton", box, "Về màn hình chính", new Vector2(0f, -40f), new Vector2(480f, 84f));

            Text("MusicLabel", box, "Nhạc", 30, Palette.Paper, TextAlignmentOptions.Right, new Vector2(0.5f, 0.5f), new Vector2(-170f, -160f), new Vector2(200f, 44f));
            MakeSlider("MusicSlider", box, new Vector2(110f, -160f), 360f);
            Text("SfxLabel", box, "Hiệu ứng", 30, Palette.Paper, TextAlignmentOptions.Right, new Vector2(0.5f, 0.5f), new Vector2(-170f, -245f), new Vector2(200f, 44f));
            MakeSlider("SfxSlider", box, new Vector2(110f, -245f), 360f);
        }

        static Object[] BuildShop(Transform root)
        {
            var panel = Group("ShopPanel", root, Palette.WithAlpha(Palette.Abyss, 0.6f));
            var box = Rect("Box", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1580f, 920f));
            Img(box, S("ui_panel"), PanelColor, sliced: true);

            Text("Heading", box, "KHO TRANG BỊ", 68, Palette.Firefly, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 395f), new Vector2(1400f, 90f));
            Text("ShopSubtitle", box, "", 30, Palette.WithAlpha(Palette.Paper, 0.85f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1400f, 44f));

            Text("DropsLabel", box, "Giọt Sáng đang có:", 32, Palette.Paper, TextAlignmentOptions.Right, new Vector2(0.5f, 0.5f), new Vector2(-120f, 282f), new Vector2(400f, 56f));
            var icon = Img(Rect("ShopDropIcon", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(115f, 282f), new Vector2(54f, 54f)), S("pickup_drop"), Color.white);
            icon.preserveAspect = true;
            Text("ShopDropsText", box, "0", 46, Palette.Firefly, TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f), new Vector2(255f, 282f), new Vector2(220f, 60f));

            var grid = Rect("Cards", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(1460f, 460f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(465f, 220f);
            layout.spacing = new Vector2(30f, 20f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.childAlignment = TextAnchor.MiddleCenter;

            var cards = new List<Object>();
            for (int i = 0; i < UpgradeShop.UpgradeCount; i++)
                cards.Add(MakeCard(grid, i));

            Text("StatsText", box, "", 26, Palette.Mint, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -284f), new Vector2(1450f, 40f));
            MakeButton("ContinueButton", box, "TIẾP TỤC  (Enter)", new Vector2(0f, -370f), new Vector2(540f, 88f), Palette.Mix(Palette.Lantern, Palette.ThornRose, 0.25f));
            Text("ShopHint", box, "Bấm vào thẻ hoặc phím 1–6 để mua", 22, Palette.WithAlpha(Palette.Paper, 0.6f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -432f), new Vector2(1000f, 32f));
            return cards.ToArray();
        }

        static UpgradeCard MakeCard(RectTransform parent, int index)
        {
            var rt = Rect("Card" + (index + 1), parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(465f, 220f));
            var bg = Img(rt, S("ui_panel"), ButtonColor, sliced: true, ppuMultiplier: 1.4f);
            bg.raycastTarget = true;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.colors = ButtonColors();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var card = rt.gameObject.AddComponent<UpgradeCard>();

            var badge = Img(Rect("KeyBadge", rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(50f, 50f)), S("ui_panel"), Palette.Lantern, sliced: true, ppuMultiplier: 2.2f);
            badge.raycastTarget = false;
            Text("KeyText", badge.transform, (index + 1).ToString(), 30, Palette.Abyss, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 50f), outline: false);

            Text("TitleText", rt, UpgradeShop.Title((UpgradeId)index), 32, Palette.Paper, TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(82f, -20f), new Vector2(250f, 50f));
            Text("LevelText", rt, "Cấp 0/5", 24, Palette.Mint, TextAlignmentOptions.Right, new Vector2(1f, 1f), new Vector2(-20f, -26f), new Vector2(150f, 40f));
            var desc = Text("DescriptionText", rt, UpgradeShop.Description((UpgradeId)index), 22, Palette.WithAlpha(Palette.Paper, 0.85f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(420f, 80f), outline: false);
            desc.textWrappingMode = TextWrappingModes.Normal;
            Text("CostText", rt, "10 Giọt Sáng", 30, Palette.Lantern, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(420f, 44f));

            SetValue(card, "upgrade", index);
            SetRef(card, "button", button);
            SetRef(card, "background", bg);
            AutoBind(card, rt);
            RequireAllRefs(card);
            return card;
        }

        static void BuildEnd(Transform root)
        {
            var panel = Group("EndPanel", root, Palette.WithAlpha(Palette.Abyss, 0.65f));
            var box = Rect("Box", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 700f));
            Img(box, S("ui_panel"), PanelColor, sliced: true);

            Text("EndTitle", box, "CHIẾN THẮNG!", 112, Palette.Firefly, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 225f), new Vector2(1000f, 140f));
            var sub = Text("EndSubtitle", box, "", 32, Palette.Paper, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 115f), new Vector2(940f, 80f));
            sub.textWrappingMode = TextWrappingModes.Normal;
            var stats = Text("EndStats", box, "", 36, Palette.Paper, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -35f), new Vector2(940f, 170f));
            stats.textWrappingMode = TextWrappingModes.Normal;
            stats.lineSpacing = 12f;
            MakeButton("EndRestartButton", box, "Chơi lại  (Enter)", new Vector2(-215f, -245f), new Vector2(390f, 88f), Palette.Mix(Palette.Lantern, Palette.ThornRose, 0.25f));
            MakeButton("EndTitleButton", box, "Màn hình chính", new Vector2(215f, -245f), new Vector2(390f, 88f));
        }

        // ================================================================== Tiện ích UI

        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Stretch(string name, Transform parent) => StretchIn(name, parent, 0f);

        static RectTransform StretchIn(string name, Transform parent, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        static RectTransform Group(string name, Transform parent, Color? dim)
        {
            var rt = Stretch(name, parent);
            rt.gameObject.AddComponent<CanvasGroup>();
            if (dim.HasValue)
                Img(rt, S("ui_pixel"), dim.Value).raycastTarget = true;
            return rt;
        }

        static Image Img(RectTransform rt, Sprite sprite, Color color, bool sliced = false, float ppuMultiplier = 1f)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = ppuMultiplier;
            }
            return img;
        }

        static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align,
            Vector2 anchor, Vector2 pos, Vector2 box, bool outline = true)
        {
            var rt = Rect(name, parent, anchor, Pivot(anchor), pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSharedMaterial = outline ? fontMat : font.material;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyles.Bold;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Vector2 Pivot(Vector2 anchor) => anchor;

        static ColorBlock ButtonColors()
        {
            var cb = ColorBlock.defaultColorBlock;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.93f, 0.75f, 1f);
            cb.selectedColor = new Color(1f, 0.96f, 0.85f, 1f);
            cb.pressedColor = new Color(0.8f, 0.75f, 0.7f, 1f);
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            return cb;
        }

        static Button MakeButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color? color = null)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var img = Img(rt, S("ui_panel"), color ?? ButtonColor, sliced: true, ppuMultiplier: 1.6f);
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.colors = ButtonColors();
            Text("Label", rt, label, 34, Palette.Paper, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return b;
        }

        static Slider MakeSlider(string name, Transform parent, Vector2 pos, float width)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(width, 30f));
            var back = Img(StretchIn("Background", rt, 0f), S("ui_panel"), Palette.WithAlpha(Palette.Abyss, 0.85f), sliced: true, ppuMultiplier: 3f);
            back.raycastTarget = true;

            var fillArea = StretchIn("Fill Area", rt, 0f);
            fillArea.offsetMin = new Vector2(6f, 6f);
            fillArea.offsetMax = new Vector2(-6f, -6f);
            var fill = Img(StretchIn("Fill", fillArea, 0f), S("ui_panel"), Palette.Firefly, sliced: true, ppuMultiplier: 4f);

            var handleArea = StretchIn("Handle Slide Area", rt, 0f);
            handleArea.offsetMin = new Vector2(16f, 0f);
            handleArea.offsetMax = new Vector2(-16f, 0f);
            var handleRt = StretchIn("Handle", handleArea, 0f);
            handleRt.sizeDelta = new Vector2(46f, 24f);
            var handle = Img(handleRt, S("pickup_drop"), Color.white);
            handle.preserveAspect = true;
            handle.raycastTarget = true;

            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handleRt;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = 0.8f;
            s.colors = ButtonColors();
            return s;
        }
    }
}
