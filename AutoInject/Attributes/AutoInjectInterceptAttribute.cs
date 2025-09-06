using System;

namespace AutoInject
{
    /// <summary>
    /// Marks a class for automatic dependency injection interception
    /// This attribute enables dependency injection without requiring inheritance from InjectBase
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public class AutoInjectInterceptAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets whether to inject dependencies automatically on construction
        /// Default is true
        /// </summary>
        public bool InjectOnConstruction { get; set; } = true;

        /// <summary>
        /// Gets or sets whether to enable automatic logger injection
        /// Default is true
        /// </summary>
        public bool EnableLogging { get; set; } = true;

        /// <summary>
        /// Gets or sets the scope for dependency resolution
        /// Default is "Auto" which uses the current context scope
        /// </summary>
        public string Scope { get; set; } = "Auto";

        /// <summary>
        /// Gets or sets whether to throw exceptions if dependencies cannot be resolved
        /// Default is false (silent failure)
        /// </summary>
        public bool ThrowOnResolutionFailure { get; set; } = false;

        /// <summary>
        /// Initializes a new instance of the AutoInjectInterceptAttribute
        /// </summary>
        public AutoInjectInterceptAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the AutoInjectInterceptAttribute with specific options
        /// </summary>
        /// <param name="injectOnConstruction">Whether to inject on construction</param>
        /// <param name="enableLogging">Whether to enable logging</param>
        public AutoInjectInterceptAttribute(bool injectOnConstruction, bool enableLogging = true)
        {
            InjectOnConstruction = injectOnConstruction;
            EnableLogging = enableLogging;
        }
    }
}