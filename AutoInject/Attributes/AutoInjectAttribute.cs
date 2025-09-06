using Microsoft.Extensions.DependencyInjection;

namespace AutoInject.Attributes
{
    /// <summary>
    /// Attribute used to mark classes that should have automatic dependency injection
    /// Replaces the need to inherit from FactoryBase
    /// All dependencies (including logger) must be marked with [Injectable]
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class AutoInjectAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets the service lifetime for dependency injection
        /// </summary>
        public ServiceLifetime Lifetime { get; set; } = ServiceLifetime.Scoped;

        /// <summary>
        /// Initializes a new instance of the AutoInjectAttribute
        /// </summary>
        public AutoInjectAttribute() { }

        /// <summary>
        /// Initializes a new instance of the AutoInjectAttribute with specified lifetime
        /// </summary>
        /// <param name="lifetime">The service lifetime</param>
        public AutoInjectAttribute(ServiceLifetime lifetime)
        {
            Lifetime = lifetime;
        }
    }
}
