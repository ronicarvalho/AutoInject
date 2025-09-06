using System.Reflection;

namespace AutoInject.Core
{
    /// <summary>
    /// Interface for automatic type discovery and registration
    /// Separates the concern of finding implementations from dependency injection
    /// </summary>
    public interface ITypeDiscovery
    {
        /// <summary>
        /// Finds the first implementation of an interface type
        /// </summary>
        /// <param name="interfaceType">The interface type to find an implementation for</param>
        /// <returns>The implementation type, or null if not found</returns>
        Type? FindImplementation(Type interfaceType);

        /// <summary>
        /// Finds all implementations of an interface type
        /// </summary>
        /// <param name="interfaceType">The interface type to find implementations for</param>
        /// <returns>Collection of implementation types</returns>
        IEnumerable<Type> FindAllImplementations(Type interfaceType);

        /// <summary>
        /// Registers assemblies to be scanned for implementations
        /// </summary>
        /// <param name="assemblies">Assemblies to scan</param>
        void RegisterAssemblies(params Assembly[] assemblies);

        /// <summary>
        /// Excludes namespaces from scanning
        /// </summary>
        /// <param name="namespaces">Namespaces to exclude</param>
        void ExcludeNamespaces(params string[] namespaces);

        /// <summary>
        /// Checks if a type has been cached
        /// </summary>
        /// <param name="interfaceType">The interface type</param>
        /// <returns>True if cached, false otherwise</returns>
        bool IsCached(Type interfaceType);

        /// <summary>
        /// Clears the type cache
        /// </summary>
        void ClearCache();
    }
}