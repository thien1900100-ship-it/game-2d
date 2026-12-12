using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DomDom.EditorTools
{
    public static partial class GameBuilder
    {
        public class PrefabSet
        {
            public GameObject player, ash, thorn, beetle, queen;
            public GameObject playerBullet, enemyBullet, bossBullet;
            public GameObject drop, heart, shield, triple;
            public GameObject floatingText;
        }

        static PrefabSet CreatePrefabs(EnemySet data)
        {
            var set = new PrefabSet
            {
                playerBullet = MakeBullet("PlayerBullet", S("bullet_player"), true, PhysicsLayers.PlayerBullet, 25, 4f, Palette.Mint, capsule: new Vector2(0.12f, 0.42f)),
                enemyBullet = MakeBullet("EnemyBullet", S("bullet_enemy"), false, PhysicsLayers.EnemyBullet, 30, 6f, Palette.ThornRose, radius: 0.1f),
                bossBullet = MakeBullet("BossBullet", S("bullet_boss"), false, PhysicsLayers.EnemyBullet, 31, 6f, Palette.MothViolet, radius: 0.12f),

                drop = MakePickup("Pickup_LightDrop", PickupType.LightDrop, S("pickup_drop"), 0.22f),
                heart = MakePickup("Pickup_Heart", PickupType.Heart, S("pickup_heart"), 0.28f),
                shield = MakePickup("Pickup_Shield", PickupType.Shield, S("pickup_shield"), 0.28f),
                triple = MakePickup("Pickup_TripleShot", PickupType.TripleShot, S("pickup_triple"), 0.28f),

                floatingText = MakeFloatingText(),
            };

            set.ash = MakeEnemy<Enemy>("Enemy_AshMoth", "enemy_ash", 0.42f, null, Palette.MothViolet);
            set.thorn = MakeEnemy<Enemy>("Enemy_ThornMoth", "enemy_thorn", 0.36f, null, Palette.ThornRose);
            set.beetle = MakeEnemy<Enemy>("Enemy_TarBeetle", "enemy_beetle", 0.55f, null, Palette.TarSlate);
            set.queen = MakeEnemy<BossEnemy>("Boss_MothQueen", "boss_queen", 0f, new Vector2(3.4f, 1.6f), Palette.MothViolet);

            data.ash.prefab = set.ash;
            data.thorn.prefab = set.thorn;
            data.beetle.prefab = set.beetle;
            data.queen.prefab = set.queen;
            foreach (var d in new[] { data.ash, data.thorn, data.beetle, data.queen })
                EditorUtility.SetDirty(d);

            set.player = MakePlayer(set.playerBullet);
            AssetDatabase.SaveAssets();
            return set;
        }

        // ------------------------------------------------------------------ Người chơi

        static GameObject MakePlayer(GameObject bulletPrefab)
        {
            var root = new GameObject("Player");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.22f;

            var controller = root.AddComponent<PlayerController>();
            var health = root.GetComponent<PlayerHealth>();
            var weapon = root.GetComponent<PlayerWeapon>();

            var visual = SpriteObject("Visual", root.transform, S("player"), false, 20);
            var glow = PointLight(visual.transform, Palette.Firefly, 3.2f, 0.9f);
            glow.name = "Glow";

            var shieldGo = SpriteObject("Shield", root.transform, S("player_shield"), false, 21);
            shieldGo.SetActive(false);

            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.55f, 0f);

            SetRef(controller, "visual", visual.transform);
            SetRef(health, "visualRenderer", visual.GetComponent<SpriteRenderer>());
            SetRef(health, "shieldBubble", shieldGo);
            SetRef(weapon, "bulletPrefab", bulletPrefab);
            SetRef(weapon, "muzzle", muzzle.transform);

            SetLayerRecursive(root, PhysicsLayers.Player);
            return SavePrefab(root);
        }

        // ------------------------------------------------------------------ Quái

        static GameObject MakeEnemy<T>(string name, string spriteName, float radius, Vector2? capsule, Color glowColor) where T : Enemy
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

            if (capsule.HasValue)
            {
                var c = root.AddComponent<CapsuleCollider2D>();
                c.direction = CapsuleDirection2D.Horizontal;
                c.size = capsule.Value;
                c.isTrigger = true;
            }
            else
            {
                var c = root.AddComponent<CircleCollider2D>();
                c.radius = radius;
                c.isTrigger = true;
            }

            var enemy = root.AddComponent<T>();
            var body = SpriteObject("Visual", root.transform, S(spriteName), true, 10);
            var flash = SpriteObject("Flash", body.transform, S(spriteName + "_flash"), false, 11);
            flash.GetComponent<SpriteRenderer>().enabled = false;

            if (typeof(T) == typeof(BossEnemy))
            {
                var l = PointLight(root.transform, glowColor, 5.5f, 1.2f);
                l.name = "Aura";
            }

            SetRef(enemy, "body", body.GetComponent<SpriteRenderer>());
            SetRef(enemy, "flash", flash.GetComponent<SpriteRenderer>());
            SetLayerRecursive(root, PhysicsLayers.Enemy);
            return SavePrefab(root);
        }

        // ------------------------------------------------------------------ Đạn

        static GameObject MakeBullet(string name, Sprite sprite, bool fromPlayer, int layer, int order, float lifetime, Color spark,
            float radius = 0f, Vector2? capsule = null)
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.None;

            if (capsule.HasValue)
            {
                var c = root.AddComponent<CapsuleCollider2D>();
                c.direction = CapsuleDirection2D.Vertical;
                c.size = capsule.Value;
                c.isTrigger = true;
            }
            else
            {
                var c = root.AddComponent<CircleCollider2D>();
                c.radius = radius;
                c.isTrigger = true;
            }

            var bullet = root.AddComponent<Bullet>();
            SetValue(bullet, "fromPlayer", fromPlayer);
            SetValue(bullet, "lifetime", lifetime);
            SetValue(bullet, "sparkColor", spark);
            SpriteObject("Visual", root.transform, sprite, false, order);
            SetLayerRecursive(root, layer);
            return SavePrefab(root);
        }

        // ------------------------------------------------------------------ Vật phẩm

        static GameObject MakePickup(string name, PickupType type, Sprite sprite, float radius)
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var c = root.AddComponent<CircleCollider2D>();
            c.radius = radius;
            c.isTrigger = true;

            var pickup = root.AddComponent<Pickup>();
            var visual = SpriteObject("Visual", root.transform, sprite, false, type == PickupType.LightDrop ? 5 : 6);
            SetValue(pickup, "type", (int)type);
            SetRef(pickup, "visual", visual.transform);
            SetLayerRecursive(root, PhysicsLayers.Pickup);
            return SavePrefab(root);
        }

        // ------------------------------------------------------------------ Chữ bay

        static GameObject MakeFloatingText()
        {
            var root = new GameObject("FloatingText");
            var tmp = root.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.fontSharedMaterial = fontMat;
            tmp.fontSize = 3.4f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = Palette.Paper;
            tmp.text = "+10";
            tmp.sortingOrder = 70;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 1f);
            root.AddComponent<FloatingText>();
            return SavePrefab(root);
        }
    }
}
