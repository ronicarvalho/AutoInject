using AutoInject;
using AutoInject.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AttributeBasedExample;

// Example interfaces
public interface IUserRepository
{
    Task<User> GetByIdAsync(int id);
    Task SaveAsync(User user);
}

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan expiration);
}

// Example models
public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

// Example implementations
public class InMemoryUserRepository : IUserRepository
{
    private readonly List<User> _users = new()
    {
        new User { Id = 1, Name = "John Doe", Email = "john@example.com" },
        new User { Id = 2, Name = "Jane Smith", Email = "jane@example.com" }
    };

    public Task<User> GetByIdAsync(int id)
    {
        var user = _users.FirstOrDefault(u => u.Id == id) 
            ?? throw new ArgumentException($"User with ID {id} not found");
        return Task.FromResult(user);
    }

    public Task SaveAsync(User user)
    {
        var existing = _users.FirstOrDefault(u => u.Id == user.Id);
        if (existing != null)
        {
            existing.Name = user.Name;
            existing.Email = user.Email;
        }
        else
        {
            _users.Add(user);
        }
        return Task.CompletedTask;
    }
}

public class ConsoleEmailService : IEmailService
{
    public Task SendEmailAsync(string to, string subject, string body)
    {
        Console.WriteLine($"📧 Email sent to: {to}");
        Console.WriteLine($"   Subject: {subject}");
        Console.WriteLine($"   Body: {body}");
        return Task.CompletedTask;
    }
}

public class InMemoryCacheService : ICacheService
{
    private readonly Dictionary<string, (object Value, DateTime Expiration)> _cache = new();

    public Task<T?> GetAsync<T>(string key)
    {
        if (_cache.TryGetValue(key, out var cached) && cached.Expiration > DateTime.UtcNow)
        {
            Console.WriteLine($"🎯 Cache hit for key: {key}");
            return Task.FromResult((T?)cached.Value);
        }
        
        Console.WriteLine($"❌ Cache miss for key: {key}");
        return Task.FromResult(default(T));
    }

    public Task SetAsync<T>(string key, T value, TimeSpan expiration)
    {
        _cache[key] = (value!, DateTime.UtcNow.Add(expiration));
        Console.WriteLine($"💾 Cached value for key: {key}");
        return Task.CompletedTask;
    }
}

// Service using attribute-based dependency injection
[AutoInjectIntercept]
public class UserService
{
    [Injectable]
    private ILogger<UserService>? _logger;
    
    [Injectable]
    private IUserRepository? _userRepository;
    
    [Injectable]
    private IEmailService? _emailService;
    
    [Injectable(optional: true)]
    private ICacheService? _cacheService;

    public async Task<User> GetUserAsync(int id)
    {
        _logger?.LogInformation("🔍 Getting user with ID: {UserId}", id);
        
        // Try cache first if available
        if (_cacheService != null)
        {
            var cached = await _cacheService.GetAsync<User>($"user:{id}");
            if (cached != null)
            {
                _logger?.LogInformation("✅ User found in cache");
                return cached;
            }
        }
        
        _logger?.LogInformation("🔎 Fetching user from repository");
        var user = await _userRepository!.GetByIdAsync(id);
        
        // Cache the result if cache service is available
        if (_cacheService != null)
        {
            await _cacheService.SetAsync($"user:{id}", user, TimeSpan.FromMinutes(5));
        }
        
        return user;
    }

    public async Task UpdateUserEmailAsync(int id, string newEmail)
    {
        _logger?.LogInformation("📝 Updating email for user {UserId} to {Email}", id, newEmail);
        
        var user = await GetUserAsync(id);
        var oldEmail = user.Email;
        user.Email = newEmail;
        
        await _userRepository!.SaveAsync(user);
        
        // Send notification email
        await _emailService!.SendEmailAsync(
            newEmail, 
            "Email Updated", 
            $"Your email has been updated from {oldEmail} to {newEmail}");
        
        _logger?.LogInformation("✅ User email updated successfully");
    }
}

// Example of a service that processes multiple users
[AutoInjectIntercept]
public class UserBatchProcessor
{
    [Injectable]
    private ILogger<UserBatchProcessor>? _logger;
    
    [Injectable]
    private UserService? _userService;

    public async Task ProcessUsersAsync(int[] userIds)
    {
        _logger?.LogInformation("🚀 Starting batch processing for {Count} users", userIds.Length);
        
        foreach (var userId in userIds)
        {
            try
            {
                var user = await _userService!.GetUserAsync(userId);
                _logger?.LogInformation("✅ Processed user: {UserName} ({UserId})", user.Name, user.Id);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "❌ Failed to process user {UserId}", userId);
            }
        }
        
        _logger?.LogInformation("🏁 Batch processing completed");
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("🚀 AutoInject Attribute-Based Example");
        Console.WriteLine("=====================================\n");
        
        // Create host with dependency injection
        var builder = Host.CreateApplicationBuilder(args);
        
        // Configure logging
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        
        // Register infrastructure services
        builder.Services.AddScoped<IUserRepository, InMemoryUserRepository>();
        builder.Services.AddScoped<IEmailService, ConsoleEmailService>();
        builder.Services.AddScoped<ICacheService, InMemoryCacheService>();
        
        // Services with [AutoInjectIntercept] are registered automatically
        
        // Configure AutoInject with attribute-based interception
        builder.Services.AddModernAutoInject(options =>
        {
            options.ScanCallingAssembly();
        });
        
        var app = builder.Build();
        
        // Configure the interceptor
        app.Services.UseModernAutoInject();
        
        // Get services from DI container
        using var scope = app.Services.CreateScope();
        var userService = scope.ServiceProvider.GetRequiredService<UserService>();
        var batchProcessor = scope.ServiceProvider.GetRequiredService<UserBatchProcessor>();
        
        try
        {
            Console.WriteLine("📋 Demo 1: Get user (cache miss)");
            var user1 = await userService.GetUserAsync(1);
            Console.WriteLine($"   Retrieved: {user1.Name} ({user1.Email})\n");
            
            Console.WriteLine("📋 Demo 2: Get same user (cache hit)");
            var user1Again = await userService.GetUserAsync(1);
            Console.WriteLine($"   Retrieved: {user1Again.Name} ({user1Again.Email})\n");
            
            Console.WriteLine("📋 Demo 3: Update user email");
            await userService.UpdateUserEmailAsync(1, "john.doe@newdomain.com");
            Console.WriteLine();
            
            Console.WriteLine("📋 Demo 4: Batch processing");
            await batchProcessor.ProcessUsersAsync(new[] { 1, 2, 999 }); // 999 doesn't exist
            Console.WriteLine();
            
            Console.WriteLine("✅ All demos completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error: {ex.Message}");
        }
        
        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}