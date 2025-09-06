using System;
using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AutoInject.Core
{
    /// <summary>
    /// Factory for creating and managing interceptors
    /// Replaces static interceptor pattern with a proper service-based approach
    /// </summary>
    public class InterceptorFactory : IInterceptorFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ConcurrentDictionary<Type, object> _interceptorCache = new();
        private readonly ILogger<InterceptorFactory> _logger;

        public InterceptorFactory(IServiceProvider serviceProvider, ILogger<InterceptorFactory> logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets or creates an AttributeBasedInterceptor
        /// </summary>
        /// <returns>An AttributeBasedInterceptor instance</returns>
        public AttributeBasedInterceptor GetAttributeBasedInterceptor()
        {
            return (AttributeBasedInterceptor)_interceptorCache.GetOrAdd(typeof(AttributeBasedInterceptor), _ =>
            {
                var injector = _serviceProvider.GetRequiredService<IDependencyInjector>();
                return new AttributeBasedInterceptor(injector);
            });
        }

        /// <summary>
        /// Creates an instance with automatic dependency injection using attributes
        /// </summary>
        /// <typeparam name="T">The type to create</typeparam>
        /// <returns>A new instance with dependencies injected</returns>
        public T CreateInstance<T>() where T : class
        {
            try
            {
                var interceptor = GetAttributeBasedInterceptor();
                return interceptor.CreateInstance<T>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create instance of type {TypeName}", typeof(T).Name);
                throw;
            }
        }

        /// <summary>
        /// Creates an instance with automatic dependency injection using attributes
        /// </summary>
        /// <param name="type">The type to create</param>
        /// <returns>A new instance with dependencies injected</returns>
        public object CreateInstance(Type type)
        {
            try
            {
                var interceptor = GetAttributeBasedInterceptor();
                return interceptor.CreateInstance(type);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create instance of type {TypeName}", type.Name);
                throw;
            }
        }

        /// <summary>
        /// Processes an existing instance for dependency injection using attributes
        /// </summary>
        /// <typeparam name="T">The type of the instance</typeparam>
        /// <param name="instance">The instance to process</param>
        /// <returns>The processed instance</returns>
        public T ProcessInstance<T>(T instance) where T : class
        {
            if (instance == null) return instance;

            try
            {
                var interceptor = GetAttributeBasedInterceptor();
                return interceptor.ProcessInstance(instance);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process instance of type {TypeName}", typeof(T).Name);
                throw;
            }
        }

        /// <summary>
        /// Processes an existing instance for dependency injection using attributes (non-generic)
        /// </summary>
        /// <param name="instance">The instance to process</param>
        /// <returns>The processed instance</returns>
        public object ProcessInstance(object instance)
        {
            if (instance == null) return instance;

            try
            {
                var interceptor = GetAttributeBasedInterceptor();
                // Use reflection to call the generic ProcessInstance method
                var method = typeof(AttributeBasedInterceptor).GetMethod(nameof(AttributeBasedInterceptor.ProcessInstance), new[] { instance.GetType() });
                if (method != null)
                {
                    var genericMethod = method.MakeGenericMethod(instance.GetType());
                    return genericMethod.Invoke(interceptor, new[] { instance }) ?? instance;
                }
                return instance;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process instance of type {TypeName}", instance.GetType().Name);
                throw;
            }
        }

        /// <summary>
        /// Checks if a type has injectable members
        /// </summary>
        /// <param name="type">The type to check</param>
        /// <returns>True if the type has injectable members</returns>
        public bool HasInjectableMembers(Type type)
        {
            var interceptor = GetAttributeBasedInterceptor();
            return interceptor.HasInjectableMembers(type);
        }

        /// <summary>
        /// Clears all internal caches
        /// </summary>
        public void ClearCache()
        {
            _interceptorCache.Clear();
            foreach (var interceptor in _interceptorCache.Values)
            {
                if (interceptor is AttributeBasedInterceptor attrInterceptor)
                {
                    attrInterceptor.ClearCache();
                }
            }
        }
    }
}