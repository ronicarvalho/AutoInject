using AutoInject.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Reflection;

namespace AutoInject.Core
{
    /// <summary>
    /// Main dependency injector implementation that replaces the static Factory
    /// Provides thread-safe, non-static dependency injection capabilities
    /// </summary>
    public class DependencyInjector : IDependencyInjector
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IScopeManager _scopeManager;
        private readonly ITypeDiscovery _typeDiscovery;
        private readonly ConcurrentDictionary<Type, PropertyInfo[]> _injectablePropertiesCache = new();
        private readonly ConcurrentDictionary<Type, FieldInfo[]> _injectableFieldsCache = new();
        private volatile bool _disposed = false;

        public DependencyInjector(
            IServiceProvider serviceProvider,
            IScopeManager scopeManager,
            ITypeDiscovery typeDiscovery)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _scopeManager = scopeManager ?? throw new ArgumentNullException(nameof(scopeManager));
            _typeDiscovery = typeDiscovery ?? throw new ArgumentNullException(nameof(typeDiscovery));
        }

        public void InjectDependencies(object instance)
        {
            ThrowIfDisposed();
            
            if (instance == null)
                return;

            // Try to use generated metadata first (compile-time optimization)
            if (TryUseGeneratedInjection(instance))
                return;

            // Fallback to reflection-based injection
            var instanceType = instance.GetType();
            
            // Inject into properties
            var properties = GetInjectableProperties(instanceType);
            foreach (var property in properties)
            {
                if (property.GetValue(instance) == null) // Only inject if not already set
                {
                    var service = GetService(property.PropertyType);
                    if (service != null)
                    {
                        property.SetValue(instance, service);
                    }
                }
            }

            // Inject into fields
            var fields = GetInjectableFields(instanceType);
            foreach (var field in fields)
            {
                if (field.GetValue(instance) == null) // Only inject if not already set
                {
                    var service = GetService(field.FieldType);
                    if (service != null)
                    {
                        field.SetValue(instance, service);
                    }
                }
            }
        }

        public T? GetService<T>() where T : class
        {
            return _serviceProvider.GetService<T>();
        }

        public object? GetService(Type serviceType)
        {
            ThrowIfDisposed();
            
            try
            {
                // First try to get from DI container
                var scope = _scopeManager.GetOrCreateScope();
                var service = scope.ServiceProvider.GetService(serviceType);
                
                if (service != null)
                    return service;

                // If not found in container, try to find implementation and create instance
                if (serviceType.IsInterface)
                {
                    var implementationType = _typeDiscovery.FindImplementation(serviceType);
                    if (implementationType != null)
                    {
                        return CreateInstance(implementationType);
                    }
                }
                else if (serviceType.IsClass && !serviceType.IsAbstract)
                {
                    return CreateInstance(serviceType);
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        public ILogger<T> GetLogger<T>()
        {
            var loggerFactory = GetService<ILoggerFactory>();
            return loggerFactory?.CreateLogger<T>() ?? 
                   throw new InvalidOperationException("ILoggerFactory not registered in DI container");
        }

        public ILogger GetLogger(Type type)
        {
            var loggerFactory = GetService<ILoggerFactory>();
            return loggerFactory?.CreateLogger(type) ?? 
                   throw new InvalidOperationException("ILoggerFactory not registered in DI container");
        }

        public T CreateInstance<T>() where T : class
        {
            return (T)CreateInstance(typeof(T));
        }

        public object CreateInstance(Type type)
        {
            ThrowIfDisposed();
            
            try
            {
                // Try to create using DI container first
                var scope = _scopeManager.GetOrCreateScope();
                var instance = ActivatorUtilities.CreateInstance(scope.ServiceProvider, type);
                
                // Inject dependencies into the created instance
                InjectDependencies(instance);
                
                return instance;
            }
            catch
            {
                // Fallback to Activator.CreateInstance
                var instance = Activator.CreateInstance(type);
                if (instance != null)
                {
                    InjectDependencies(instance);
                    return instance;
                }
                
                throw new InvalidOperationException($"Cannot create instance of type {type.Name}");
            }
        }

        private PropertyInfo[] GetInjectableProperties(Type type)
        {
            return _injectablePropertiesCache.GetOrAdd(type, t =>
                t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                 .Where(p => p.CanWrite && p.GetCustomAttribute<InjectableAttribute>() != null)
                 .ToArray());
        }

        private FieldInfo[] GetInjectableFields(Type type)
        {
            return _injectableFieldsCache.GetOrAdd(type, t =>
                t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                 .Where(f => f.GetCustomAttribute<InjectableAttribute>() != null)
                 .ToArray());
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            
            _scopeManager?.Dispose();
            _injectablePropertiesCache.Clear();
            _injectableFieldsCache.Clear();
        }

        private bool TryUseGeneratedInjection(object instance)
        {
            try
            {
                // Try to use the generated metadata if available
                var metadataType = Type.GetType("AutoInject.Generated.AutoInjectMetadata, " + GetType().Assembly.FullName);
                if (metadataType != null)
                {
                    var tryInjectMethod = metadataType.GetMethod("TryInject", BindingFlags.Public | BindingFlags.Static);
                    if (tryInjectMethod != null)
                    {
                        var result = tryInjectMethod.Invoke(null, new object[] { instance, this });
                        return result is bool success && success;
                    }
                }
            }
            catch
            {
                // If generated code fails, fall back to reflection
            }
            
            return false;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(DependencyInjector));
            }
        }
    }
}