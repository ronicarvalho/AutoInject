using Microsoft.Extensions.DependencyInjection;

namespace AutoInject.Core
{
    /// <summary>
    /// Interface for managing dependency injection scopes
    /// Provides thread-safe scope management without static state
    /// </summary>
    public interface IScopeManager : IDisposable
    {
        /// <summary>
        /// Gets or creates a scope for the current context
        /// </summary>
        /// <returns>A service scope</returns>
        IServiceScope GetOrCreateScope();

        /// <summary>
        /// Gets or creates a scope with a specific identifier
        /// </summary>
        /// <param name="scopeId">The scope identifier</param>
        /// <returns>A service scope</returns>
        IServiceScope GetOrCreateScope(string scopeId);

        /// <summary>
        /// Disposes a specific scope
        /// </summary>
        /// <param name="scopeId">The scope identifier</param>
        void DisposeScope(string scopeId);

        /// <summary>
        /// Disposes the current context scope
        /// </summary>
        void DisposeCurrentScope();

        /// <summary>
        /// Gets the current context identifier
        /// </summary>
        /// <returns>The context identifier</returns>
        string GetCurrentContextId();

        /// <summary>
        /// Checks if a scope exists for the given identifier
        /// </summary>
        /// <param name="scopeId">The scope identifier</param>
        /// <returns>True if scope exists, false otherwise</returns>
        bool HasScope(string scopeId);

        /// <summary>
        /// Gets the count of active scopes
        /// </summary>
        int ActiveScopeCount { get; }
    }
}