using System;
using System.Threading;

namespace KFrame.Base
{
    /// <summary>
    /// 通用懒加载多线程安全单例获取器。
    /// 用法：
    ///   1) 定义你的类（可用私有无参构造）：
    ///        sealed class GameConfig
    ///        {
    ///            private GameConfig() { /* ... */ }
    ///            public int Value { get; } = 42;
    ///        }
    ///   2) 通过 Singleton&lt;GameConfig&gt;.Instance 获取单例：
    ///        var cfg = Singleton<GameConfig>.Instance;
    ///        
    /// 特性：
    /// - 懒加载：首次访问 Instance 时才创建
    /// - 线程安全：使用 Lazy<T> 的 ExecutionAndPublication 策略
    /// - 支持私有无参构造：通过反射创建实例（不要求 public 无参构造）
    /// </summary>
    public static class Singleton<T> where T : class
    {
        // 使用反射允许 T 拥有私有无参构造函数；多线程安全发布
        private static readonly Lazy<T> _instance =
            new Lazy<T>(
                () => (T)Activator.CreateInstance(typeof(T), nonPublic: true),
                LazyThreadSafetyMode.ExecutionAndPublication
            );

        /// <summary>
        /// 获取单例实例（首次访问时创建）。
        /// </summary>
        public static T Instance => _instance.Value;

        /// <summary>
        /// 指示单例是否已被创建，而不会触发创建。
        /// 典型用途：
        /// - 避免副作用：在关机、Domain Reload、OnApplicationQuit 等时机，只在已创建时执行清理；未创建则不要访问 Instance 以免误创建。
        /// - 延迟/预热策略：根据是否已创建决定是否在合适时机（如场景加载后）进行异步预热或初始化重资源。
        /// - 监控与测试：用于埋点、诊断或单元测试断言（例如确认早期阶段没有提前触发单例构造）。
        /// </summary>
        public static bool IsValueCreated => _instance.IsValueCreated;
    }
}