using AutoInject.Attributes;
using AutoInject.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;

namespace AutoInject
{
    /// <summary>
    /// Modern extension methods for configuring AutoInject without static dependencies
    /// </summary>
    public static class ModernAutoInjectExtensions
    {
        /// <summary>
        /// Adds modern AutoInject services to the DI container
        /// </summary>
        /// <param name="services">The service collection</param>
        /// <param name="assemblies">Assemblies to scan for auto-inject classes</param>
        /// <returns>The service collection for chaining</returns>
        public static IServiceCollection AddModernAutoInject(this IServiceCollection services, params Assembly[] assemblies)
        {
            return services.AddModernAutoInject(options => 
            {
                if (assemblies?.Length > 0)
                {
                    options.ScanAssemblies(assemblies);
                }
                else
                {
                    options.ScanCallingAssembly();
                }
            });
        }

        /// <summary>
        /// Adds modern AutoInject services to the DI container with configuration
        /// </summary>
        /// <param name="services">The service collection</param>
        /// <param name="configure">Configuration action</param>
        /// <returns>The service collection for chaining</returns>
        public static IServiceCollection AddModernAutoInject(this IServiceCollection services, Action<ModernAutoInjectOptions> configure)
        {
            var options = new ModernAutoInjectOptions();
            configure(options);

            // Register core services
            services.TryAddSingleton<ITypeDiscovery>(provider =>
            {
                var typeDiscovery = new TypeDiscovery();
                typeDiscovery.RegisterAssemblies(options.AssembliesToScan.ToArray());
                
                if (options.ExcludedNamespaces.Any())
                {
                    typeDiscovery.ExcludeNamespaces(options.ExcludedNamespaces.ToArray());
                }
                
                return typeDiscovery;
            });

            services.TryAddScoped<IScopeManager>(provider =>
            {
                return new ScopeManager(provider);
            });

            services.TryAddScoped<IDependencyInjector>(provider =>
            {
                var scopeManager = provider.GetRequiredService<IScopeManager>();
                var typeDiscovery = provider.GetRequiredService<ITypeDiscovery>();
                return new DependencyInjector(provider, scopeManager, typeDiscovery);
            });

            // Register new attribute-based interceptor services
            services.TryAddScoped<IInterceptorFactory, InterceptorFactory>();
            services.TryAddScoped<AttributeBasedInterceptor>(provider =>
            {
                var injector = provider.GetRequiredService<IDependencyInjector>();
                return new AttributeBasedInterceptor(injector);
            });

            // HttpContextAccessor registration moved to ASP.NET Core specific package

            // Auto-register classes with [AutoInject] attribute
            RegisterAutoInjectClasses(services, options);

            // Auto-register classes with [AutoInjectIntercept] attribute
            RegisterAutoInjectInterceptClasses(services, options);

            return services;
        }

        /// <summary>
        /// Configures the modern AutoInject interceptor
        /// This should be called after the DI container is built
        /// </summary>
        /// <param name="serviceProvider">The service provider</param>
        /// <returns>The service provider for chaining</returns>
        public static IServiceProvider UseModernAutoInject(this IServiceProvider serviceProvider)
        {
            var injector = serviceProvider.GetRequiredService<IDependencyInjector>();
            ModernAutoInjectInterceptor.Configure(injector);
            return serviceProvider;
        }

        private static void RegisterAutoInjectClasses(IServiceCollection services, ModernAutoInjectOptions options)
        {
            foreach (var assembly in options.AssembliesToScan)
            {
                try
                {
                    var autoInjectTypes = assembly.GetTypes()
                        .Where(type => type.IsClass && 
                               !type.IsAbstract && 
                               type.GetCustomAttribute<AutoInjectAttribute>() != null)
                        .ToList();

                    foreach (var type in autoInjectTypes)
                    {
                        var attribute = type.GetCustomAttribute<AutoInjectAttribute>();
                        var lifetime = GetServiceLifetime(attribute?.Lifetime);

                        // Register the class itself
                        services.Add(new ServiceDescriptor(type, type, lifetime));

                        // Register interfaces implemented by the class
                        var interfaces = type.GetInterfaces()
                            .Where(i => !i.IsGenericTypeDefinition && 
                                       i != typeof(IDisposable) &&
                                       !i.Namespace?.StartsWith("System") == true)
                            .ToList();

                        foreach (var interfaceType in interfaces)
                        {
                            services.Add(new ServiceDescriptor(interfaceType, provider => provider.GetRequiredService(type), lifetime));
                        }
                    }
                }
                catch (ReflectionTypeLoadException)
                {
                    // Skip assemblies that can't be loaded
                    continue;
                }
            }
        }

        private static void RegisterAutoInjectInterceptClasses(IServiceCollection services, ModernAutoInjectOptions options)
        {
            foreach (var assembly in options.AssembliesToScan)
            {
                try
                {
                    var interceptTypes = assembly.GetTypes()
                        .Where(type => type.IsClass && 
                               !type.IsAbstract && 
                               type.GetCustomAttribute<AutoInjectInterceptAttribute>() != null)
                        .ToList();

                    foreach (var type in interceptTypes)
                    {
                        // Register the concrete type with interceptor processing
                        services.AddScoped(type, provider => 
                        {
                            var instance = Activator.CreateInstance(type) ?? throw new InvalidOperationException($"Could not create instance of {type.Name}");
                            return ModernAutoInjectInterceptor.ProcessInstance(instance);
                        });

                        // Register interfaces
                        var interfaces = type.GetInterfaces()
                            .Where(i => !i.IsGenericTypeDefinition && 
                                       i != typeof(IDisposable) &&
                                       !i.Namespace?.StartsWith("System") == true)
                            .ToList();

                        foreach (var interfaceType in interfaces)
                        {
                            services.AddScoped(interfaceType, provider => 
                            {
                                return provider.GetRequiredService(type);
                            });
                        }
                    }
                }
                catch (ReflectionTypeLoadException)
                {
                    // Skip assemblies that can't be loaded
                    continue;
                }
            }
        }

        private static ServiceLifetime GetServiceLifetime(ServiceLifetime? lifetime)
        {
            return lifetime ?? ServiceLifetime.Scoped;
        }
    }

    /// <summary>
    /// Configuration options for modern AutoInject
    /// </summary>
    public class ModernAutoInjectOptions
    {
        internal List<Assembly> AssembliesToScan { get; } = new();
        internal HashSet<string> ExcludedNamespaces { get; } = new();

        /// <summary>
        /// Adds assemblies to scan for auto-inject classes
        /// </summary>
        /// <param name="assemblies">Assemblies to scan</param>
        /// <returns>This options instance for chaining</returns>
        public ModernAutoInjectOptions ScanAssemblies(params Assembly[] assemblies)
        {
            AssembliesToScan.AddRange(assemblies);
            return this;
        }

        /// <summary>
        /// Scans the calling assembly
        /// </summary>
        /// <returns>This options instance for chaining</returns>
        public ModernAutoInjectOptions ScanCallingAssembly()
        {
            AssembliesToScan.Add(Assembly.GetCallingAssembly());
            return this;
        }

        /// <summary>
        /// Excludes namespaces from type discovery
        /// </summary>
        /// <param name="namespaces">Namespaces to exclude</param>
        /// <returns>This options instance for chaining</returns>
        public ModernAutoInjectOptions ExcludeNamespaces(params string[] namespaces)
        {
            foreach (var ns in namespaces)
            {
                ExcludedNamespaces.Add(ns);
            }
            return this;
        }
    }
}