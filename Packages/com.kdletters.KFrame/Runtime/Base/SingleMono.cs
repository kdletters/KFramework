using UnityEngine;

namespace KFrame.Base
{
    /// <summary>
    /// 基于 MonoBehaviour 的通用单例基类。
    /// 用法：
    ///   - 继承：class AudioManager : SingleMono<AudioManager> { }
    ///   - 访问：AudioManager.Instance
    /// 特性：
    ///   - 懒加载：若场景中不存在则自动创建一个 GameObject 并挂载自身
    ///   - 线程安全（获取器加锁）：避免竞态，但请在主线程调用以创建 Unity 对象
    ///   - 跨场景常驻：可通过重写 ShouldPersistAcrossScenes 控制
    ///   - 重复实例处理：保留首个，其他自动销毁
    ///   - 提供 TryGet 不触发创建的查询方式
    /// </summary>
    public abstract class SingleMono<T> : MonoBehaviour where T : SingleMono<T>
    {
        private static readonly object _lock = new object();
        // 使用 volatile 确保双重检查锁的正确性，避免指令重排及可见性问题
        private static volatile T _instance;
        // 退出标志在多线程环境下也可能被访问，标记为 volatile 提升可见性
        private static volatile bool _applicationQuitting;

        /// <summary>
        /// 是否已初始化（不会触发创建）。
        /// </summary>
        public static bool IsInitialized => _instance != null;

        /// <summary>
        /// 单例实例。若不存在则在场景中查找，不存在时自动创建。
        /// 注意：Unity 对象的创建/销毁需在主线程调用。
        /// </summary>
        public static T Instance
        {
            get
            {
                if (_applicationQuitting)
                {
                    Debug.LogWarning($"[SingleMono<{typeof(T).Name}>] 应用正在退出，返回 null，避免在退出阶段重新创建。");
                    return null;
                }

                // 本地缓存，避免对 volatile 字段的多次读取
                var inst = _instance;
                if (inst != null) return inst;

                lock (_lock)
                {
                    inst = _instance;
                    if (inst != null) return inst;

                    // 1) 场景中查找
#if UNITY_6000_2_OR_NEWER
                    var found = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#elif UNITY_2020_1_OR_NEWER
                    var found = Object.FindObjectsOfType<T>(true);
#else
                    var found = Object.FindObjectsOfType<T>();
#endif
                    if (found != null && found.Length > 0)
                    {
                        if (found.Length > 1)
                        {
                            Debug.LogWarning($"[SingleMono<{typeof(T).Name}>] 发现多个实例，将保留首个并销毁其余。数量={found.Length}");
                            for (int i = 1; i < found.Length; i++)
                            {
                                if (found[i] != null && found[i] != found[0])
                                {
                                    Destroy(found[i].gameObject);
                                }
                            }
                        }

                        inst = found[0];
                        _instance = inst;
                        if (inst.ShouldPersistAcrossScenes)
                            DontDestroyOnLoad(inst.gameObject);

                        inst.OnSingletonInit();
                        return inst;
                    }

                    // 2) 自动创建
                    var go = new GameObject($"[{typeof(T).Name}] (Singleton)");
                    inst = go.AddComponent<T>();
                    _instance = inst;
                    if (inst.ShouldPersistAcrossScenes)
                        DontDestroyOnLoad(go);

                    inst.OnSingletonInit();
                    return inst;
                }
            }
        }

        /// <summary>
        /// 不触发创建地尝试获取实例。
        /// </summary>
        public static bool TryGet(out T inst)
        {
            inst = _instance;
            return inst != null;
        }

        /// <summary>
        /// 是否在创建后跨场景常驻（默认 true）。
        /// 子类可重写返回 false。
        /// </summary>
        protected virtual bool ShouldPersistAcrossScenes => true;

        /// <summary>
        /// 单例首次就绪回调（包括场景中找到或自动创建的首次实例）。
        /// </summary>
        protected virtual void OnSingletonInit() { }

        protected virtual void Awake()
        {
            // 抢占为单例实例
            if (_instance == null)
            {
                _instance = (T)this;
                if (ShouldPersistAcrossScenes)
                    DontDestroyOnLoad(gameObject);

                OnSingletonInit();
            }
            else if (_instance != this)
            {
                Debug.LogWarning($"[SingleMono<{typeof(T).Name}>] 检测到重复实例，销毁当前对象：{name}");
                Destroy(gameObject);
            }
        }

        protected virtual void OnApplicationQuit()
        {
            _applicationQuitting = true;
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
    }
}