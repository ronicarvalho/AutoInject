namespace AutoInject.Attributes
{
    /// <summary>
    /// Attribute used to mark properties and fields that should receive dependency injection
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public class InjectableAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets whether the injection is optional
        /// If true, no exception will be thrown if the dependency cannot be resolved
        /// Default is false
        /// </summary>
        public bool Optional { get; set; } = false;

        /// <summary>
        /// Gets or sets the service key for named services
        /// Default is null (uses type-based resolution)
        /// </summary>
        public string? ServiceKey { get; set; }

        /// <summary>
        /// Gets or sets whether to inject a logger specifically for the containing type
        /// Only applicable for ILogger and ILogger<T> fields/properties
        /// Default is true
        /// </summary>
        public bool UseTypedLogger { get; set; } = true;

        /// <summary>
        /// Initializes a new instance of the InjectableAttribute
        /// </summary>
        public InjectableAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the InjectableAttribute with optional flag
        /// </summary>
        /// <param name="optional">Whether the injection is optional</param>
        public InjectableAttribute(bool optional)
        {
            Optional = optional;
        }

        /// <summary>
        /// Initializes a new instance of the InjectableAttribute with service key
        /// </summary>
        /// <param name="serviceKey">The service key for named services</param>
        public InjectableAttribute(string serviceKey)
        {
            ServiceKey = serviceKey;
        }
    }
}
