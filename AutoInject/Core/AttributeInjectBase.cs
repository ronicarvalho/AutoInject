using Microsoft.Extensions.Logging;
using AutoInject.Attributes;
using AutoInject.Core;

namespace AutoInject
{
    /// <summary>
    /// Modern base class that uses attribute-based dependency injection
    /// instead of constructor-based injection from the static Factory
    /// This provides a migration path from the old InjectBase while using the new system
    /// </summary>
    public abstract class AttributeInjectBase
    {
        [Injectable]
        protected ILogger? _logger;

        [Injectable]
        protected IInterceptorFactory? _interceptorFactory;

        /// <summary>
        /// Initializes a new instance of AttributeInjectBase
        /// Dependencies are injected via attributes rather than constructor
        /// </summary>
        protected AttributeInjectBase()
        {
            // Dependencies will be injected by the AttributeBasedInterceptor
            // when this instance is processed by the DI container
        }

        /// <summary>
        /// Gets a typed logger for this specific class
        /// </summary>
        /// <returns>A logger instance</returns>
        protected ILogger<T> GetLogger<T>() where T : class
        {
            if (_interceptorFactory == null)
                throw new InvalidOperationException("Dependencies not injected. Ensure this instance was created through the DI container.");

            var interceptor = _interceptorFactory.GetAttributeBasedInterceptor();
            var injector = GetInjectorFromInterceptor(interceptor);
            return injector.GetLogger<T>();
        }

        /// <summary>
        /// Gets a service of the specified type
        /// </summary>
        /// <typeparam name="T">The service type</typeparam>
        /// <returns>The service instance</returns>
        protected T? GetService<T>() where T : class
        {
            if (_interceptorFactory == null)
                throw new InvalidOperationException("Dependencies not injected. Ensure this instance was created through the DI container.");

            var interceptor = _interceptorFactory.GetAttributeBasedInterceptor();
            var injector = GetInjectorFromInterceptor(interceptor);
            return injector.GetService<T>();
        }

        /// <summary>
        /// Gets a service of the specified type
        /// </summary>
        /// <param name="serviceType">The service type</param>
        /// <returns>The service instance</returns>
        protected object? GetService(Type serviceType)
        {
            if (_interceptorFactory == null)
                throw new InvalidOperationException("Dependencies not injected. Ensure this instance was created through the DI container.");

            var interceptor = _interceptorFactory.GetAttributeBasedInterceptor();
            var injector = GetInjectorFromInterceptor(interceptor);
            return injector.GetService(serviceType);
        }

        /// <summary>
        /// Helper method to access the private _injector field via reflection
        /// This is a temporary solution until we can refactor the architecture
        /// </summary>
        /// <param name="interceptor">The AttributeBasedInterceptor instance</param>
        /// <returns>The IDependencyInjector instance</returns>
        private IDependencyInjector GetInjectorFromInterceptor(AttributeBasedInterceptor interceptor)
        {
            var field = typeof(AttributeBasedInterceptor).GetField("_injector", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (field?.GetValue(interceptor) is IDependencyInjector injector)
                return injector;
            
            throw new InvalidOperationException("Could not access dependency injector from interceptor.");
        }

        /// <summary>
        /// Creates an instance of the specified type with dependency injection
        /// </summary>
        /// <typeparam name="T">The type to create</typeparam>
        /// <returns>The created instance</returns>
        protected T CreateInstance<T>() where T : class
        {
            if (_interceptorFactory == null)
                throw new InvalidOperationException("Dependencies not injected. Ensure this instance was created through the DI container.");

            return _interceptorFactory.CreateInstance<T>();
        }

        /// <summary>
        /// Creates an instance of the specified type with dependency injection
        /// </summary>
        /// <param name="type">The type to create</param>
        /// <returns>The created instance</returns>
        protected object CreateInstance(Type type)
        {
            if (_interceptorFactory == null)
                throw new InvalidOperationException("Dependencies not injected. Ensure this instance was created through the DI container.");

            return _interceptorFactory.CreateInstance(type);
        }
    }
}