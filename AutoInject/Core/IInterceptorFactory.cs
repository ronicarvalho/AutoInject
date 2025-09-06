using System;

namespace AutoInject.Core
{
    /// <summary>
    /// Interface for interceptor factory that manages dependency injection interceptors
    /// </summary>
    public interface IInterceptorFactory
    {
        /// <summary>
        /// Gets an AttributeBasedInterceptor instance
        /// </summary>
        /// <returns>An AttributeBasedInterceptor instance</returns>
        AttributeBasedInterceptor GetAttributeBasedInterceptor();

        /// <summary>
        /// Creates an instance with automatic dependency injection using attributes
        /// </summary>
        /// <typeparam name="T">The type to create</typeparam>
        /// <returns>A new instance with dependencies injected</returns>
        T CreateInstance<T>() where T : class;

        /// <summary>
        /// Creates an instance with automatic dependency injection using attributes
        /// </summary>
        /// <param name="type">The type to create</param>
        /// <returns>A new instance with dependencies injected</returns>
        object CreateInstance(Type type);

        /// <summary>
        /// Processes an existing instance for dependency injection using attributes
        /// </summary>
        /// <typeparam name="T">The type of the instance</typeparam>
        /// <param name="instance">The instance to process</param>
        /// <returns>The processed instance</returns>
        T ProcessInstance<T>(T instance) where T : class;

        /// <summary>
        /// Processes an existing instance for dependency injection using attributes (non-generic)
        /// </summary>
        /// <param name="instance">The instance to process</param>
        /// <returns>The processed instance</returns>
        object ProcessInstance(object instance);

        /// <summary>
        /// Checks if a type has injectable members
        /// </summary>
        /// <param name="type">The type to check</param>
        /// <returns>True if the type has injectable members</returns>
        bool HasInjectableMembers(Type type);

        /// <summary>
        /// Clears all internal caches
        /// </summary>
        void ClearCache();
    }
}