using AutoInject.Core;
using System.Reflection;
using System.Collections.Concurrent;

namespace AutoInject
{
    /// <summary>
    /// Modern interceptor that handles automatic dependency injection
    /// without requiring inheritance from base classes
    /// </summary>
    public static class ModernAutoInjectInterceptor
    {
        private static readonly ConcurrentDictionary<Type, AutoInjectInterceptAttribute?> _attributeCache = new();
        private static IDependencyInjector? _injector;
        private static readonly object _lock = new object();

        /// <summary>
        /// Configures the interceptor with a dependency injector
        /// </summary>
        /// <param name="injector">The dependency injector to use</param>
        public static void Configure(IDependencyInjector injector)
        {
            _injector = injector ?? throw new ArgumentNullException(nameof(injector));
        }

        /// <summary>
        /// Processes an instance for automatic dependency injection
        /// This method should be called after object construction
        /// </summary>
        /// <param name="instance">The instance to process</param>
        /// <returns>The processed instance</returns>
        public static T ProcessInstance<T>(T instance) where T : class
        {
            if (instance == null || _injector == null)
                return instance;

            var instanceType = instance.GetType();
            var attribute = GetAutoInjectAttribute(instanceType);

            if (attribute != null && attribute.InjectOnConstruction)
            {
                try
                {
                    _injector.InjectDependencies(instance);
                }
                catch when (!attribute.ThrowOnResolutionFailure)
                {
                    // Silent failure if configured
                }
            }
            
            // Also try the new attribute-based interceptor
            try
            {
                var interceptorFactory = _injector.GetService<IInterceptorFactory>();
                if (interceptorFactory != null)
                {
                    interceptorFactory.ProcessInstance(instance);
                }
            }
            catch
            {
                // Silent failure for attribute-based injection
            }

            return instance;
        }

        /// <summary>
        /// Processes an instance for automatic dependency injection (non-generic version)
        /// </summary>
        /// <param name="instance">The instance to process</param>
        /// <returns>The processed instance</returns>
        public static object ProcessInstance(object instance)
        {
            if (instance == null || _injector == null)
                return instance;

            var instanceType = instance.GetType();
            var attribute = GetAutoInjectAttribute(instanceType);

            if (attribute != null && attribute.InjectOnConstruction)
            {
                try
                {
                    _injector.InjectDependencies(instance);
                }
                catch when (!attribute.ThrowOnResolutionFailure)
                {
                    // Silent failure if configured
                }
            }
            
            // Also try the new attribute-based interceptor
            try
            {
                var interceptorFactory = _injector.GetService<IInterceptorFactory>();
                if (interceptorFactory != null)
                {
                    interceptorFactory.ProcessInstance(instance);
                }
            }
            catch
            {
                // Silent failure for attribute-based injection
            }

            return instance;
        }

        /// <summary>
        /// Creates and processes an instance with automatic dependency injection
        /// </summary>
        /// <typeparam name="T">The type to create</typeparam>
        /// <returns>A new instance with dependencies injected</returns>
        public static T CreateInstance<T>() where T : class
        {
            if (_injector == null)
                throw new InvalidOperationException("ModernAutoInjectInterceptor not configured. Call Configure() first.");

            var instance = _injector.CreateInstance<T>();
            return ProcessInstance(instance);
        }

        /// <summary>
        /// Creates and processes an instance with automatic dependency injection
        /// </summary>
        /// <param name="type">The type to create</param>
        /// <returns>A new instance with dependencies injected</returns>
        public static object CreateInstance(Type type)
        {
            if (_injector == null)
                throw new InvalidOperationException("ModernAutoInjectInterceptor not configured. Call Configure() first.");

            var instance = _injector.CreateInstance(type);
            return ProcessInstance(instance);
        }

        /// <summary>
        /// Checks if a type should be processed for automatic injection
        /// </summary>
        /// <param name="type">The type to check</param>
        /// <returns>True if the type should be processed</returns>
        public static bool ShouldProcess(Type type)
        {
            var attribute = GetAutoInjectAttribute(type);
            return attribute != null;
        }

        /// <summary>
        /// Gets the AutoInjectIntercept attribute for a type (cached)
        /// </summary>
        /// <param name="type">The type to check</param>
        /// <returns>The attribute if present, null otherwise</returns>
        private static AutoInjectInterceptAttribute? GetAutoInjectAttribute(Type type)
        {
            return _attributeCache.GetOrAdd(type, t => 
                t.GetCustomAttribute<AutoInjectInterceptAttribute>(inherit: true));
        }

        /// <summary>
        /// Clears the internal caches (useful for testing)
        /// </summary>
        public static void ClearCache()
        {
            _attributeCache.Clear();
        }

        /// <summary>
        /// Gets the current dependency injector
        /// </summary>
        public static IDependencyInjector? CurrentInjector => _injector;
    }
}