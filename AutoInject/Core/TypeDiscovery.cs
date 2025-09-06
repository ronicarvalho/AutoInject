using System.Collections.Concurrent;
using System.Reflection;

namespace AutoInject.Core
{
    /// <summary>
    /// High-performance type discovery service with caching and thread safety
    /// </summary>
    public class TypeDiscovery : ITypeDiscovery
    {
        private readonly ConcurrentDictionary<Type, Type?> _implementationCache = new();
        private readonly ConcurrentDictionary<Type, IEnumerable<Type>> _allImplementationsCache = new();
        private readonly HashSet<Assembly> _assemblies = new();
        private readonly HashSet<string> _excludedNamespaces = new();
        private readonly object _assembliesLock = new();
        private volatile bool _assembliesChanged = true;

        public TypeDiscovery()
        {
            // Default excluded namespaces
            _excludedNamespaces.Add("System");
            _excludedNamespaces.Add("Microsoft");
            _excludedNamespaces.Add("netstandard");
            _excludedNamespaces.Add("mscorlib");
        }

        public Type? FindImplementation(Type interfaceType)
        {
            if (!interfaceType.IsInterface)
                return null;

            return _implementationCache.GetOrAdd(interfaceType, FindImplementationInternal);
        }

        public IEnumerable<Type> FindAllImplementations(Type interfaceType)
        {
            if (!interfaceType.IsInterface)
                return Enumerable.Empty<Type>();

            return _allImplementationsCache.GetOrAdd(interfaceType, FindAllImplementationsInternal);
        }

        public void RegisterAssemblies(params Assembly[] assemblies)
        {
            lock (_assembliesLock)
            {
                foreach (var assembly in assemblies)
                {
                    if (_assemblies.Add(assembly))
                    {
                        _assembliesChanged = true;
                    }
                }
            }

            if (_assembliesChanged)
            {
                ClearCache();
            }
        }

        public void ExcludeNamespaces(params string[] namespaces)
        {
            lock (_assembliesLock)
            {
                foreach (var ns in namespaces)
                {
                    _excludedNamespaces.Add(ns);
                }
            }
            ClearCache();
        }

        public bool IsCached(Type interfaceType)
        {
            return _implementationCache.ContainsKey(interfaceType);
        }

        public void ClearCache()
        {
            _implementationCache.Clear();
            _allImplementationsCache.Clear();
        }

        private Type? FindImplementationInternal(Type interfaceType)
        {
            var assemblies = GetAssembliesToScan();

            foreach (var assembly in assemblies)
            {
                try
                {
                    var implementation = assembly.GetTypes()
                        .FirstOrDefault(type => IsValidImplementation(type, interfaceType));

                    if (implementation != null)
                        return implementation;
                }
                catch (ReflectionTypeLoadException)
                {
                    // Skip assemblies that can't be loaded
                    continue;
                }
                catch
                {
                    // Skip any other assembly loading errors
                    continue;
                }
            }

            return null;
        }

        private IEnumerable<Type> FindAllImplementationsInternal(Type interfaceType)
        {
            var implementations = new List<Type>();
            var assemblies = GetAssembliesToScan();

            foreach (var assembly in assemblies)
            {
                try
                {
                    var assemblyImplementations = assembly.GetTypes()
                        .Where(type => IsValidImplementation(type, interfaceType));

                    implementations.AddRange(assemblyImplementations);
                }
                catch (ReflectionTypeLoadException)
                {
                    // Skip assemblies that can't be loaded
                    continue;
                }
                catch
                {
                    // Skip any other assembly loading errors
                    continue;
                }
            }

            return implementations;
        }

        private IEnumerable<Assembly> GetAssembliesToScan()
        {
            lock (_assembliesLock)
            {
                if (_assemblies.Any())
                {
                    _assembliesChanged = false;
                    return _assemblies.ToArray();
                }
            }

            // Fallback to loaded assemblies if none explicitly registered
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && ShouldScanAssembly(a))
                .ToArray();
        }

        private bool ShouldScanAssembly(Assembly assembly)
        {
            var assemblyName = assembly.FullName ?? string.Empty;
            return !_excludedNamespaces.Any(ns => assemblyName.StartsWith(ns, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsValidImplementation(Type type, Type interfaceType)
        {
            return type.IsClass &&
                   !type.IsAbstract &&
                   !type.IsInterface &&
                   interfaceType.IsAssignableFrom(type) &&
                   type.GetConstructors().Any(c => c.GetParameters().Length == 0 || 
                                                  c.GetParameters().All(p => p.HasDefaultValue));
        }
    }
}