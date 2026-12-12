using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace DomDom
{
    /// <summary>
    /// Object Pool cho mọi prefab sinh ra liên tục (đạn, quái, vật phẩm, chữ bay).
    /// Dùng UnityEngine.Pool.ObjectPool, mỗi prefab một pool.
    /// </summary>
    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        readonly Dictionary<GameObject, PrefabPool> pools = new Dictionary<GameObject, PrefabPool>();

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (Instance == null)
                return Object.Instantiate(prefab, position, rotation);
            return Instance.GetPool(prefab).Get(position, rotation);
        }

        public static T Spawn<T>(GameObject prefab, Vector3 position) where T : Component
        {
            return Spawn(prefab, position, Quaternion.identity).GetComponent<T>();
        }

        public static void Despawn(GameObject go)
        {
            if (go == null)
                return;
            var p = go.GetComponent<Poolable>();
            if (p != null && p.Owner != null)
                p.Owner.Release(go);
            else
                Object.Destroy(go);
        }

        /// <summary>Số đối tượng đang được dùng của một prefab (để kiểm thử pool).</summary>
        public int CountActive(GameObject prefab)
        {
            return pools.TryGetValue(prefab, out var p) ? p.CountActive : 0;
        }

        public int CountAll(GameObject prefab)
        {
            return pools.TryGetValue(prefab, out var p) ? p.CountAll : 0;
        }

        PrefabPool GetPool(GameObject prefab)
        {
            if (!pools.TryGetValue(prefab, out var pool))
            {
                var root = new GameObject("Pool_" + prefab.name).transform;
                root.SetParent(transform, false);
                pool = new PrefabPool(prefab, root);
                pools.Add(prefab, pool);
            }
            return pool;
        }

        public class PrefabPool
        {
            readonly GameObject prefab;
            readonly Transform root;
            readonly ObjectPool<GameObject> pool;
            Vector3 pendingPosition;
            Quaternion pendingRotation;

            public int CountActive => pool.CountActive;
            public int CountAll => pool.CountAll;

            public PrefabPool(GameObject prefab, Transform root)
            {
                this.prefab = prefab;
                this.root = root;
                pool = new ObjectPool<GameObject>(Create, OnGet, OnRelease, OnDestroyItem, true, 16, 512);
            }

            public GameObject Get(Vector3 position, Quaternion rotation)
            {
                pendingPosition = position;
                pendingRotation = rotation;
                var go = pool.Get();
                go.GetComponent<Poolable>().InPool = false;
                return go;
            }

            public void Release(GameObject go)
            {
                var p = go.GetComponent<Poolable>();
                if (p.InPool)
                    return;
                p.InPool = true;
                pool.Release(go);
            }

            GameObject Create()
            {
                var go = Object.Instantiate(prefab, pendingPosition, pendingRotation, root);
                go.name = prefab.name;
                var p = go.GetComponent<Poolable>();
                if (p == null)
                    p = go.AddComponent<Poolable>();
                p.Owner = this;
                return go;
            }

            void OnGet(GameObject go)
            {
                if (!go.activeSelf)
                {
                    go.transform.SetPositionAndRotation(pendingPosition, pendingRotation);
                    go.SetActive(true);
                }
            }

            static void OnRelease(GameObject go)
            {
                go.SetActive(false);
            }

            static void OnDestroyItem(GameObject go)
            {
                if (go != null)
                    Object.Destroy(go);
            }
        }
    }

    /// <summary>Đánh dấu đối tượng thuộc pool nào.</summary>
    public class Poolable : MonoBehaviour
    {
        public PoolManager.PrefabPool Owner { get; set; }
        public bool InPool { get; set; }
    }
}
