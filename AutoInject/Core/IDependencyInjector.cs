using Microsoft.Extensions.Logging;

namespace AutoInject.Core
{
    /// <summary>
    /// Interface for dependency injection services
    /// Replaces the static Factory pattern with a proper service-based approach
    /// </summary>
    public interface IDependencyInjector
    {
        /// <summary>
        /// Injects dependencies into an object instance
        /// </summary>
        /// <param name="instance">The object to inject dependencies into</param>
        void InjectDependencies(object instance);

        /// <summary>
        /// Gets a service of the specified type
        /// </summary>
        /// <typeparam name="T">The service type</typeparam>
        /// <returns>The service instance</returns>
        T? GetService<T>() where T : class;

        /// <summary>
        /// Gets a service of the specified type
        /// </summary>
        /// <param name="serviceType">The service type</param>
        /// <returns>The service instance</returns>
        object? GetService(Type serviceType);

        /// <summary>
        /// Gets a logger for the specified type
        /// </summary>
        /// <typeparam name="T">The type requesting the logger</typeparam>
        /// <returns>A logger instance</returns>
        ILogger<T> GetLogger<T>();

        /// <summary>
        /// Gets a logger for the specified type
        /// </summary>
        /// <param name="type">The type requesting the logger</param>
        /// <returns>A logger instance</returns>
        ILogger GetLogger(Type type);

        /// <summary>
        /// Creates an instance of the specified type with dependency injection
        /// </summary>
        /// <typeparam name="T">The type to create</typeparam>
        /// <returns>The created instance</returns>
        T CreateInstance<T>() where T : class;

        /// <summary>
        /// Creates an instance of the specified type with dependency injection
        /// </summary>
        /// <param name="type">The type to create</param>
        /// <returns>The created instance</returns>
        object CreateInstance(Type type);
    }
}