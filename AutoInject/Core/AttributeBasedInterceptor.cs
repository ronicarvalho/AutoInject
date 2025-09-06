using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Extensions.Logging;
using AutoInject.Attributes;

namespace AutoInject.Core
{
    /// <summary>
    /// Advanced attribute-based interceptor that provides dependency injection
    /// without requiring base class inheritance
    /// </summary>
    public class AttributeBasedInterceptor
    {
        private readonly IDependencyInjector _injector;
        private readonly ConcurrentDictionary<Type, InjectableFieldInfo[]> _fieldCache = new();
        private readonly ConcurrentDictionary<Type, InjectablePropertyInfo[]> _propertyCache = new();
        private readonly ConcurrentDictionary<Type, bool> _hasInjectableCache = new();

        public AttributeBasedInterceptor(IDependencyInjector injector)
        {
            _injector = injector ?? throw new ArgumentNullException(nameof(injector));
        }

        /// <summary>
        /// Processes an instance for attribute-based dependency injection
        /// </summary>
        /// <param name="instance">The instance to process</param>
        /// <returns>The processed instance</returns>
        public T ProcessInstance<T>(T instance) where T : class
        {
            if (instance == null) return instance;

            var type = instance.GetType();
            if (!HasInjectableMembers(type)) return instance;

            try
            {
                InjectFields(instance, type);
                InjectProperties(instance, type);
            }
            catch (Exception ex)
            {
                var logger = _injector.GetLogger<AttributeBasedInterceptor>();
                logger.LogError(ex, "Failed to inject dependencies for type {TypeName}", type.Name);
                throw;
            }

            return instance;
        }

        /// <summary>
        /// Creates and processes an instance with dependency injection
        /// </summary>
        /// <typeparam name="T">The type to create</typeparam>
        /// <returns>A new instance with dependencies injected</returns>
        public T CreateInstance<T>() where T : class
        {
            var instance = _injector.CreateInstance<T>();
            return ProcessInstance(instance);
        }

        /// <summary>
        /// Creates and processes an instance with dependency injection
        /// </summary>
        /// <param name="type">The type to create</param>
        /// <returns>A new instance with dependencies injected</returns>
        public object CreateInstance(Type type)
        {
            var instance = _injector.CreateInstance(type);
            return ProcessInstance(instance);
        }

        /// <summary>
        /// Checks if a type has any injectable members
        /// </summary>
        /// <param name="type">The type to check</param>
        /// <returns>True if the type has injectable members</returns>
        public bool HasInjectableMembers(Type type)
        {
            return _hasInjectableCache.GetOrAdd(type, t =>
            {
                var fields = GetInjectableFields(t);
                var properties = GetInjectableProperties(t);
                return fields.Length > 0 || properties.Length > 0;
            });
        }

        private void InjectFields(object instance, Type type)
        {
            var fields = GetInjectableFields(type);
            foreach (var fieldInfo in fields)
            {
                try
                {
                    var service = _injector.GetService(fieldInfo.FieldType);
                    if (service != null || !fieldInfo.IsOptional)
                    {
                        fieldInfo.Field.SetValue(instance, service);
                    }
                }
                catch (Exception ex) when (fieldInfo.IsOptional)
                {
                    var logger = _injector.GetLogger<AttributeBasedInterceptor>();
                    logger.LogWarning(ex, "Optional field injection failed for {FieldName} in {TypeName}", 
                        fieldInfo.Field.Name, type.Name);
                }
            }
        }

        private void InjectProperties(object instance, Type type)
        {
            var properties = GetInjectableProperties(type);
            foreach (var propertyInfo in properties)
            {
                try
                {
                    var service = _injector.GetService(propertyInfo.PropertyType);
                    if (service != null || !propertyInfo.IsOptional)
                    {
                        propertyInfo.Property.SetValue(instance, service);
                    }
                }
                catch (Exception ex) when (propertyInfo.IsOptional)
                {
                    var logger = _injector.GetLogger<AttributeBasedInterceptor>();
                    logger.LogWarning(ex, "Optional property injection failed for {PropertyName} in {TypeName}", 
                        propertyInfo.Property.Name, type.Name);
                }
            }
        }

        private InjectableFieldInfo[] GetInjectableFields(Type type)
        {
            return _fieldCache.GetOrAdd(type, t =>
            {
                var fields = t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                var injectableFields = new List<InjectableFieldInfo>();

                foreach (var field in fields)
                {
                    var attribute = field.GetCustomAttribute<InjectableAttribute>();
                    if (attribute != null)
                    {
                        injectableFields.Add(new InjectableFieldInfo
                        {
                            Field = field,
                            FieldType = field.FieldType,
                            IsOptional = attribute.Optional
                        });
                    }
                }

                return injectableFields.ToArray();
            });
        }

        private InjectablePropertyInfo[] GetInjectableProperties(Type type)
        {
            return _propertyCache.GetOrAdd(type, t =>
            {
                var properties = t.GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                var injectableProperties = new List<InjectablePropertyInfo>();

                foreach (var property in properties)
                {
                    var attribute = property.GetCustomAttribute<InjectableAttribute>();
                    if (attribute != null && property.CanWrite)
                    {
                        injectableProperties.Add(new InjectablePropertyInfo
                        {
                            Property = property,
                            PropertyType = property.PropertyType,
                            IsOptional = attribute.Optional
                        });
                    }
                }

                return injectableProperties.ToArray();
            });
        }

        /// <summary>
        /// Clears internal caches (useful for testing)
        /// </summary>
        public void ClearCache()
        {
            _fieldCache.Clear();
            _propertyCache.Clear();
            _hasInjectableCache.Clear();
        }

        private struct InjectableFieldInfo
        {
            public FieldInfo Field { get; set; }
            public Type FieldType { get; set; }
            public bool IsOptional { get; set; }
        }

        private struct InjectablePropertyInfo
        {
            public PropertyInfo Property { get; set; }
            public Type PropertyType { get; set; }
            public bool IsOptional { get; set; }
        }
    }
}