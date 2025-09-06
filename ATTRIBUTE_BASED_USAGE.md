# Attribute-Based Dependency Injection Usage

This document demonstrates how to use the new attribute-based dependency injection system that doesn't require base class inheritance.

## Overview

The new attribute-based system provides dependency injection through field and property attributes, eliminating the need to inherit from base classes like `InjectBase`.

## Basic Usage

### 1. Mark Dependencies with [Injectable] Attribute

```csharp
using AutoInject.Attributes;
using Microsoft.Extensions.Logging;

public class UserService
{
    [Injectable]
    private ILogger<UserService>? _logger;
    
    [Injectable]
    private IUserRepository? _userRepository;
    
    [Injectable(optional: true)]
    private ICacheService? _cacheService; // Optional dependency
    
    public async Task<User> GetUserAsync(int id)
    {
        _logger?.LogInformation("Getting user with ID: {UserId}", id);
        
        // Try cache first if available
        if (_cacheService != null)
        {
            var cached = await _cacheService.GetAsync<User>($"user:{id}");
            if (cached != null) return cached;
        }
        
        var user = await _userRepository!.GetByIdAsync(id);
        
        // Cache the result if cache service is available
        _cacheService?.SetAsync($"user:{id}", user, TimeSpan.FromMinutes(5));
        
        return user;
    }
}
```

### 2. Register Services and Configure AutoInject

```csharp
using AutoInject.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

// Register your services
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ICacheService, RedisCacheService>();

// Configure AutoInject with attribute-based interception
builder.Services.AddModernAutoInject(options =>
{
    options.ScanCallingAssembly();
    // The system will automatically detect classes with [Injectable] attributes
});

var app = builder.Build();
```

### 3. Create Instances Through DI Container

```csharp
// The DI container will automatically inject dependencies
var userService = serviceProvider.GetRequiredService<UserService>();

// Or use the InterceptorFactory for manual creation
var interceptorFactory = serviceProvider.GetRequiredService<IInterceptorFactory>();
var manualUserService = interceptorFactory.CreateInstance<UserService>();
```

## Advanced Usage

### Named Services

```csharp
public class PaymentService
{
    [Injectable("primary")]
    private IPaymentGateway? _primaryGateway;
    
    [Injectable("backup")]
    private IPaymentGateway? _backupGateway;
    
    public async Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request)
    {
        try
        {
            return await _primaryGateway!.ProcessAsync(request);
        }
        catch (PaymentGatewayException)
        {
            _logger?.LogWarning("Primary gateway failed, trying backup");
            return await _backupGateway!.ProcessAsync(request);
        }
    }
}
```

### Property Injection

```csharp
public class OrderService
{
    [Injectable]
    public ILogger<OrderService> Logger { get; set; } = null!;
    
    [Injectable]
    public IOrderRepository Repository { get; set; } = null!;
    
    [Injectable(optional: true)]
    public INotificationService? NotificationService { get; set; }
    
    public async Task CreateOrderAsync(Order order)
    {
        Logger.LogInformation("Creating order: {OrderId}", order.Id);
        
        await Repository.SaveAsync(order);
        
        // Send notification if service is available
        if (NotificationService != null)
        {
            await NotificationService.SendOrderConfirmationAsync(order);
        }
    }
}
```

### Migration from InjectBase

If you're migrating from the old `InjectBase` system, you can use `AttributeInjectBase` as a transitional approach:

```csharp
// Old way (deprecated)
public class OldService : InjectBase
{
    public void DoSomething()
    {
        _logger.LogInformation("Doing something");
    }
}

// New way with AttributeInjectBase (transitional)
public class TransitionalService : AttributeInjectBase
{
    public void DoSomething()
    {
        var logger = GetLogger<TransitionalService>();
        logger.LogInformation("Doing something");
    }
}

// Best way (pure attribute-based)
public class ModernService
{
    [Injectable]
    private ILogger<ModernService>? _logger;
    
    public void DoSomething()
    {
        _logger?.LogInformation("Doing something");
    }
}
```

## Benefits

1. **No Base Class Inheritance**: Classes don't need to inherit from any base class
2. **Flexible Dependency Declaration**: Use fields or properties as needed
3. **Optional Dependencies**: Mark dependencies as optional to avoid exceptions
4. **Named Services**: Support for named service resolution
5. **Better Testability**: Easier to mock dependencies in unit tests
6. **Performance**: Cached reflection for better runtime performance
7. **Thread Safe**: All operations are thread-safe

## Best Practices

1. **Use Private Fields**: Prefer private fields over public properties for dependencies
2. **Mark Optional Dependencies**: Use `optional: true` for non-critical dependencies
3. **Null Checks**: Always check for null when using optional dependencies
4. **Logging**: Use typed loggers (`ILogger<T>`) for better categorization
5. **Service Registration**: Ensure all dependencies are properly registered in the DI container

## Error Handling

The system provides clear error messages for common issues:

```csharp
// If a required dependency cannot be resolved
// Exception: "Failed to inject dependencies for type UserService"

// If trying to use dependencies before injection
// Exception: "Dependencies not injected. Ensure this instance was created through the DI container."
```

## Performance Considerations

- Reflection metadata is cached for better performance
- Only types with `[Injectable]` attributes are processed
- Minimal overhead compared to constructor injection
- Thread-safe operations with concurrent collections