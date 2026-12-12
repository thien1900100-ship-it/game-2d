using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DomDom.EditorTools
{
    /// <summary>
    /// Dựng lại toàn bộ game bằng một lệnh: vẽ sprite, tạo vật liệu, dữ liệu quái, prefab,
    /// hậu kỳ, scene Game và giao diện. Chạy từ menu "Dom Dom" hoặc dòng lệnh (-executeMethod).
    /// </summary>
    public static partial class GameBuilder
    {
        const string ArtDir = "Assets/Art/Generated";
        const string PrefabDir = "Assets/Prefabs";
        const string DataDir = "Assets/Data/Enemies";
        const string MatDir = "Assets/Materials";
        const string FontDir = "Assets/Fonts";
        const string SettingsDir = "Assets/Settings/Game";
        public const string ScenePath = "Assets/Scenes/Game.unity";

        const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
        const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Material litMat;
        static Material unlitMat;
        static Material particleMat;
        static TMP_FontAsset font;
        static Material fontMat;

        // ================================================================== Bước 1

        [MenuItem("Dom Dom/1. Nhập TMP Essential Resources")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.Log("[DomDom] TMP Essential Resources đã có sẵn.");
                return;
            }
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            if (info == null)
                throw new Exception("Không tìm thấy package com.unity.ugui");
            string pkg = Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(pkg, false);
            AssetDatabase.Refresh();
            Debug.Log("[DomDom] Đã nhập TMP Essential Resources từ " + pkg);
        }

        // ================================================================== Bước 2

        [MenuItem("Dom Dom/2. Dựng lại toàn bộ game")]
        public static void BuildAll()
        {
            sprites.Clear();
            // Mở scene trống TRƯỚC khi tạo tài nguyên: đổi scene sau đó sẽ dỡ các asset vừa tạo khỏi bộ nhớ.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureFolders();
            SetupProjectSettings();
            GenerateSprites();
            CreateMaterials();
            SetupFont();
            var data = CreateEnemyData();
            var prefabs = CreatePrefabs(data);
            var profile = CreateVolumeProfile();
            BuildScene(scene, data, prefabs, profile);
            AssetDatabase.SaveAssets();
            Debug.Log("[DomDom] Dựng game xong: " + ScenePath);
        }

        // ================================================================== Thư mục & cài đặt

        static void EnsureFolders()
        {
            foreach (var dir in new[] { ArtDir, PrefabDir, DataDir, MatDir, FontDir, SettingsDir, "Assets/Scenes" })
            {
                var parts = dir.Split('/');
                string cur = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = cur + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(cur, parts[i]);
                    cur = next;
                }
            }
        }

        static void SetupProjectSettings()
        {
            // Layer cho va chạm (mục 5.6).
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < PhysicsLayers.Indices.Length; i++)
                layers.GetArrayElementAtIndex(PhysicsLayers.Indices[i]).stringValue = PhysicsLayers.Names[i];
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            PhysicsLayers.ApplyCollisionMatrix();

            PlayerSettings.productName = "Đom Đóm Hộ Vệ";
            PlayerSettings.companyName = "DomDom Studio";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
        }

        // ================================================================== Sprite

        static void GenerateSprites()
        {
            var jobs = new List<(string name, Func<SpriteCanvas> draw, float ppu, Vector4 border, bool silhouette)>
            {
                ("player", SpriteLibrary.Player, 140f, Vector4.zero, false),
                ("player_shield", SpriteLibrary.ShieldBubble, 100f, Vector4.zero, false),
                ("enemy_ash", SpriteLibrary.AshMoth, 128f, Vector4.zero, true),
                ("enemy_thorn", SpriteLibrary.ThornMoth, 120f, Vector4.zero, true),
                ("enemy_beetle", SpriteLibrary.TarBeetle, 112f, Vector4.zero, true),
                ("boss_queen", SpriteLibrary.MothQueen, 76f, Vector4.zero, true),
                ("bullet_player", SpriteLibrary.PlayerBullet, 133f, Vector4.zero, false),
                ("bullet_enemy", () => SpriteLibrary.Orb(Palette.ThornRose, 40), 125f, Vector4.zero, false),
                ("bullet_boss", () => SpriteLibrary.Orb(Palette.MothViolet, 48), 125f, Vector4.zero, false),
                ("pickup_drop", SpriteLibrary.LightDrop, 133f, Vector4.zero, false),
                ("pickup_heart", () => SpriteLibrary.Heart(true), 128f, Vector4.zero, false),
                ("pickup_shield", SpriteLibrary.Shield, 128f, Vector4.zero, false),
                ("pickup_triple", SpriteLibrary.TripleShot, 128f, Vector4.zero, false),
                ("ui_heart_full", () => SpriteLibrary.Heart(false), 100f, Vector4.zero, false),
                ("ui_heart_empty", SpriteLibrary.HeartEmpty, 100f, Vector4.zero, false),
                ("ui_panel", SpriteLibrary.RoundedPanel, 100f, new Vector4(32, 32, 32, 32), false),
                ("ui_pixel", SpriteLibrary.WhitePixel, 100f, Vector4.zero, false),
                ("fx_softdot", SpriteLibrary.SoftDot, 100f, Vector4.zero, false),
                ("bg_sky", SpriteLibrary.SkyGradient, 256f / 11f, Vector4.zero, false),
                ("bg_moon", SpriteLibrary.Moon, 64f, Vector4.zero, false),
                ("bg_stars", () => SpriteLibrary.Stars(5), 25.6f, Vector4.zero, false),
                ("bg_far", SpriteLibrary.FarForest, 50f, Vector4.zero, false),
                ("bg_mist", SpriteLibrary.Mist, 50f, Vector4.zero, false),
                ("bg_near", SpriteLibrary.NearForest, 80f, Vector4.zero, false),
                ("lantern_lit", () => SpriteLibrary.Lantern(true), 80f, Vector4.zero, false),
                ("lantern_unlit", () => SpriteLibrary.Lantern(false), 80f, Vector4.zero, false),
            };

            var written = new List<(string path, float ppu, Vector4 border)>();
            foreach (var job in jobs)
            {
                var canvas = job.draw();
                written.Add((WritePng(job.name, canvas), job.ppu, job.border));
                if (job.silhouette)
                    written.Add((WritePng(job.name + "_flash", canvas.Silhouette(Palette.Paper)), job.ppu, Vector4.zero));
            }
            AssetDatabase.Refresh();

            foreach (var w in written)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(w.path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = w.ppu;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.sRGBTexture = true;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.filterMode = FilterMode.Bilinear;
                ti.wrapMode = TextureWrapMode.Clamp;
                var settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spriteBorder = w.border;
                ti.SetTextureSettings(settings);
                ti.SaveAndReimport();

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(w.path);
                if (sprite == null)
                    throw new Exception("Không nạp được sprite " + w.path);
                sprites[Path.GetFileNameWithoutExtension(w.path)] = sprite;
            }
        }

        static string WritePng(string name, SpriteCanvas canvas)
        {
            string path = ArtDir + "/" + name + ".png";
            File.WriteAllBytes(path, canvas.EncodePng());
            return path;
        }

        static Sprite S(string name)
        {
            if (!sprites.TryGetValue(name, out var s) || s == null)
                throw new Exception("Thiếu sprite " + name);
            return s;
        }

        // ================================================================== Vật liệu & phông chữ

        static void CreateMaterials()
        {
            litMat = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
            unlitMat = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            if (litMat == null || unlitMat == null)
                throw new Exception("Không tìm thấy vật liệu Sprite-Lit/Unlit-Default của URP");

            string path = MatDir + "/FX_Particle.mat";
            particleMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (particleMat == null)
            {
                particleMat = new Material(unlitMat.shader);
                AssetDatabase.CreateAsset(particleMat, path);
            }
            particleMat.shader = unlitMat.shader;
            particleMat.mainTexture = S("fx_softdot").texture;
            EditorUtility.SetDirty(particleMat);
        }

        static void SetupFont()
        {
            font = TMP_Settings.defaultFontAsset;
            if (font == null)
                throw new Exception("Chưa có phông TMP mặc định – hãy chạy bước 1 (Nhập TMP Essential Resources)");

            string path = FontDir + "/DomDom Text Outline.mat";
            fontMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (fontMat == null)
            {
                fontMat = new Material(font.material);
                AssetDatabase.CreateAsset(fontMat, path);
            }
            fontMat.CopyPropertiesFromMaterial(font.material);
            fontMat.shaderKeywords = font.material.shaderKeywords;
            fontMat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            fontMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.18f);
            fontMat.SetColor(ShaderUtilities.ID_OutlineColor, Palette.Abyss);
            fontMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            fontMat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            fontMat.SetColor(ShaderUtilities.ID_UnderlayColor, Palette.WithAlpha(Palette.Abyss, 0.75f));
            fontMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.35f);
            fontMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.45f);
            fontMat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
            EditorUtility.SetDirty(fontMat);

            // Kiểm tra phông có đủ chữ tiếng Việt (tìm cả trong phông dự phòng, tự thêm ký tự nếu là phông động).
            const string vietnamese = "ĐđÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴ"
                + "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵ–·";
            bool ok = font.HasCharacters(vietnamese, out uint[] missing, true, true);
            if (!ok && missing != null && missing.Length > 0)
                Debug.LogWarning("[DomDom] Phông thiếu " + missing.Length + " ký tự tiếng Việt: "
                    + new string(missing.Select(u => (char)u).ToArray()));
            else
                Debug.Log("[DomDom] Phông " + font.name + " có đủ ký tự tiếng Việt.");
        }

        // ================================================================== Dữ liệu quái

        public class EnemySet
        {
            public EnemyData ash, thorn, beetle, queen;
        }

        static EnemySet CreateEnemyData()
        {
            var set = new EnemySet
            {
                ash = Data("AshMoth", d =>
                {
                    d.kind = EnemyKind.AshMoth;
                    d.displayName = "Bướm Tro";
                    d.maxHP = 2f;
                    d.patrolSpeed = new Vector2(1.6f, 2.4f);
                    d.descendSpeed = 0.10f;
                    d.movePattern = MovePattern.PingPong;
                    d.shotPattern = ShotPattern.Straight;
                    d.firstShootingWave = 2;
                    d.upgradedWeaponWave = 6;
                    d.fireInterval = 2.8f;
                    d.bulletSpeed = 4.5f;
                    d.score = 10;
                    d.drops = new Vector2Int(1, 2);
                    d.burstColor = Palette.MothViolet;
                    d.explosionSize = 1f;
                }),
                thorn = Data("ThornMoth", d =>
                {
                    d.kind = EnemyKind.ThornMoth;
                    d.displayName = "Bướm Gai";
                    d.maxHP = 3f;
                    d.patrolSpeed = new Vector2(3.6f, 4.6f);
                    d.descendSpeed = 0.14f;
                    d.movePattern = MovePattern.Zigzag;
                    d.zigzagAmplitude = 0.45f;
                    d.zigzagFrequency = 3f;
                    d.canDive = true;
                    d.firstDiveWave = 4;
                    d.diveSpeed = 7f;
                    d.shotPattern = ShotPattern.Aimed;
                    d.firstShootingWave = 3;
                    d.upgradedWeaponWave = 7;
                    d.fireInterval = 2.4f;
                    d.bulletSpeed = 5.5f;
                    d.score = 20;
                    d.drops = new Vector2Int(2, 3);
                    d.burstColor = Palette.ThornRose;
                    d.explosionSize = 0.9f;
                }),
                beetle = Data("TarBeetle", d =>
                {
                    d.kind = EnemyKind.TarBeetle;
                    d.displayName = "Bọ Hắc Ín";
                    d.maxHP = 8f;
                    d.patrolSpeed = new Vector2(0.9f, 1.3f);
                    d.descendSpeed = 0.07f;
                    d.movePattern = MovePattern.PingPong;
                    d.shotPattern = ShotPattern.Spread3;
                    d.firstShootingWave = 5;
                    d.upgradedWeaponWave = 99;
                    d.fireInterval = 3.2f;
                    d.bulletSpeed = 4f;
                    d.score = 40;
                    d.drops = new Vector2Int(4, 6);
                    d.burstColor = Palette.Mix(Palette.TarSlate, Palette.Paper, 0.3f);
                    d.explosionSize = 1.3f;
                }),
                queen = Data("MothQueen", d =>
                {
                    d.kind = EnemyKind.MothQueen;
                    d.displayName = "Bướm Đêm Chúa";
                    d.maxHP = 300f;
                    d.scalesWithWave = false;
                    d.contactSelfDamage = 0f;
                    d.shotPattern = ShotPattern.None;
                    d.score = 1000;
                    d.drops = new Vector2Int(0, 0);
                    d.burstColor = Palette.MothViolet;
                    d.explosionSize = 2.5f;
                })
            };
            return set;
        }

        static EnemyData Data(string file, Action<EnemyData> setup)
        {
            string path = DataDir + "/" + file + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (d == null)
            {
                d = ScriptableObject.CreateInstance<EnemyData>();
                AssetDatabase.CreateAsset(d, path);
            }
            setup(d);
            EditorUtility.SetDirty(d);
            return d;
        }

        // ================================================================== Hậu kỳ

        static VolumeProfile CreateVolumeProfile()
        {
            string path = SettingsDir + "/GamePostFX.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.82f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.62f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(Palette.Abyss);

            foreach (var c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ================================================================== Tiện ích tham chiếu

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null)
                throw new Exception("Không có trường '" + field + "' trên " + target.GetType().Name);
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetValue(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null)
                throw new Exception("Không có trường '" + field + "' trên " + target.GetType().Name);
            switch (value)
            {
                case float f: p.floatValue = f; break;
                case int i:
                    if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i;
                    else p.intValue = i;
                    break;
                case bool b: p.boolValue = b; break;
                case Color c: p.colorValue = c; break;
                case Enum e: p.enumValueIndex = Convert.ToInt32(e); break;
                default: throw new Exception("Kiểu chưa hỗ trợ: " + value.GetType());
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null || !p.isArray)
                throw new Exception("Không có mảng '" + field + "' trên " + target.GetType().Name);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Gán tự động: trường "scoreText" ↔ đối tượng con tên "ScoreText".</summary>
        static void AutoBind(Component target, Transform root)
        {
            var so = new SerializedObject(target);
            var it = so.GetIterator();
            bool enter = true;
            while (it.NextVisible(enter))
            {
                enter = false;
                if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue != null || it.name == "m_Script")
                    continue;
                var fi = FindField(target.GetType(), it.name);
                if (fi == null)
                    continue;
                string childName = char.ToUpperInvariant(it.name[0]) + it.name.Substring(1);
                var child = FindDeep(root, childName);
                if (child == null)
                    continue;
                Object value = fi.FieldType == typeof(GameObject) ? child.gameObject : (Object)child.GetComponent(fi.FieldType);
                if (value != null)
                    it.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Báo lỗi nếu còn tham chiếu nào bị bỏ trống.</summary>
        static void RequireAllRefs(Component target)
        {
            var so = new SerializedObject(target);
            var it = so.GetIterator();
            bool enter = true;
            var missing = new List<string>();
            while (it.NextVisible(enter))
            {
                enter = true;
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.name != "m_Script" && it.objectReferenceValue == null)
                    missing.Add(it.propertyPath);
                if (it.propertyType == SerializedPropertyType.String)
                    enter = false;
            }
            if (missing.Count > 0)
                throw new Exception(target.GetType().Name + " trên '" + target.name + "' còn thiếu tham chiếu: " + string.Join(", ", missing));
        }

        static FieldInfo FindField(Type t, string name)
        {
            while (t != null)
            {
                var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                    return f;
                t = t.BaseType;
            }
            return null;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
                return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null)
                    return r;
            }
            return null;
        }

        // ================================================================== Đối tượng cơ bản

        static GameObject SpriteObject(string name, Transform parent, Sprite sprite, bool lit, int order, Color? color = null)
        {
            var go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = lit ? litMat : unlitMat;
            sr.sortingOrder = order;
            sr.color = color ?? Color.white; // tint trung tính: màu đã vẽ sẵn trong sprite
            return go;
        }

        static Light2D PointLight(Transform parent, Color color, float radius, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.15f;
            l.falloffIntensity = 0.6f;
            return l;
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform)
                SetLayerRecursive(c.gameObject, layer);
        }

        static GameObject SavePrefab(GameObject go)
        {
            string path = PrefabDir + "/" + go.name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path, out bool ok);
            Object.DestroyImmediate(go);
            if (!ok || prefab == null)
                throw new Exception("Không lưu được prefab " + path);
            return prefab;
        }
    }
}
