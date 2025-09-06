using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace AutoInject.Core
{
    /// <summary>
    /// Thread-safe scope manager that handles dependency injection scopes
    /// without relying on static state
    /// </summary>
    public class ScopeManager : IScopeManager
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ConcurrentDictionary<string, IServiceScope> _scopes = new();
        private volatile bool _disposed = false;

        public ScopeManager(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }

        public int ActiveScopeCount => _scopes.Count;

        public IServiceScope GetOrCreateScope()
        {
            var contextId = GetCurrentContextId();
            return GetOrCreateScope(contextId);
        }

        public IServiceScope GetOrCreateScope(string scopeId)
        {
            ThrowIfDisposed();
            
            return _scopes.GetOrAdd(scopeId, _ => _serviceProvider.CreateScope());
        }

        public void DisposeScope(string scopeId)
        {
            if (_scopes.TryRemove(scopeId, out var scope))
            {
                scope.Dispose();
            }
        }

        public void DisposeCurrentScope()
        {
            var contextId = GetCurrentContextId();
            DisposeScope(contextId);
        }

        public string GetCurrentContextId()
        {
            try
            {
                // First option: use Activity.Current if available (for distributed tracing)
                var activity = Activity.Current;
                if (activity?.Id != null)
                {
                    return $"activity-{activity.Id}";
                }
            }
            catch
            {
                // If there is any error, use fallback
            }

            // Fallback: Thread ID (works in all contexts)
            return $"thread-{Environment.CurrentManagedThreadId}";
        }

        public bool HasScope(string scopeId)
        {
            return _scopes.ContainsKey(scopeId);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            // Dispose all active scopes
            var scopes = _scopes.Values.ToArray();
            _scopes.Clear();

            foreach (var scope in scopes)
            {
                try
                {
                    scope.Dispose();
                }
                catch
                {
                    // Ignore disposal errors
                }
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ScopeManager));
            }
        }
    }
}