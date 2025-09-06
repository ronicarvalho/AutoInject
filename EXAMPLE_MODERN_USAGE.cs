using AutoInject.Attributes;
using AutoInject.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AutoInject.Examples;

// ===== INTERFACES =====
public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
}

public interface IUserRepository
{
    Task<User> GetUserByIdAsync(int id);
    Task SaveUserAsync(User user);
}

public interface INotificationService
{
    Task NotifyUserAsync(int userId, string message);
}

// ===== MODELS =====
public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

// ===== IMPLEMENTAÇÕES COM NOVA API (SEM HERANÇA) =====

// Serviço simples com injeção automática
[AutoInject(ServiceLifetime.Scoped)]
public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;

    public EmailService(ILogger<EmailService> logger)
    {
        _logger = logger;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        _logger.LogInformation("Enviando email para {To} com assunto: {Subject}", to, subject);
        // Simular envio de email
        await Task.Delay(100);
        _logger.LogInformation("Email enviado com sucesso!");
    }
}

// Repository com interceptação avançada
[AutoInjectIntercept(
    InjectOnConstruction = true,
    EnableLogging = true,
    Scope = "UserOperations",
    HandleExceptions = true
)]
public class UserRepository : IUserRepository
{
    private readonly ILogger<UserRepository> _logger;
    private readonly List<User> _users; // Simulando banco de dados

    public UserRepository(ILogger<UserRepository> logger)
    {
        _logger = logger;
        _users = new List<User>
        {
            new() { Id = 1, Name = "João Silva", Email = "joao@email.com" },
            new() { Id = 2, Name = "Maria Santos", Email = "maria@email.com" }
        };
    }

    public async Task<User> GetUserByIdAsync(int id)
    {
        _logger.LogInformation("Buscando usuário com ID: {UserId}", id);
        await Task.Delay(50); // Simular acesso ao banco
        
        var user = _users.FirstOrDefault(u => u.Id == id);
        if (user == null)
        {
            _logger.LogWarning("Usuário com ID {UserId} não encontrado", id);
            throw new ArgumentException($"Usuário com ID {id} não encontrado");
        }
        
        return user;
    }

    public async Task SaveUserAsync(User user)
    {
        _logger.LogInformation("Salvando usuário: {UserName}", user.Name);
        await Task.Delay(100); // Simular salvamento
        
        var existingUser = _users.FirstOrDefault(u => u.Id == user.Id);
        if (existingUser != null)
        {
            existingUser.Name = user.Name;
            existingUser.Email = user.Email;
        }
        else
        {
            user.Id = _users.Count + 1;
            _users.Add(user);
        }
        
        _logger.LogInformation("Usuário salvo com sucesso!");
    }
}

// Serviço composto que usa outros serviços
[AutoInject(ServiceLifetime.Scoped)]
public class NotificationService : INotificationService
{
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IUserRepository userRepository,
        IEmailService emailService,
        ILogger<NotificationService> logger)
    {
        _userRepository = userRepository;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task NotifyUserAsync(int userId, string message)
    {
        try
        {
            _logger.LogInformation("Iniciando notificação para usuário {UserId}", userId);
            
            var user = await _userRepository.GetUserByIdAsync(userId);
            
            await _emailService.SendEmailAsync(
                user.Email,
                "Notificação do Sistema",
                $"Olá {user.Name},\n\n{message}\n\nAtenciosamente,\nEquipe do Sistema"
            );
            
            _logger.LogInformation("Notificação enviada com sucesso para {UserName}", user.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao enviar notificação para usuário {UserId}", userId);
            throw;
        }
    }
}

// ===== CONFIGURAÇÃO E USO =====

public class Program
{
    public static async Task Main(string[] args)
    {
        // Configuração do Host com a nova API
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
            {
                // Registrar a nova API do AutoInject
                services.AddModernAutoInject(options =>
                {
                    // Escanear assemblies automaticamente
                    options.ScanCurrentAssembly();
                    
                    // Excluir namespaces do sistema
                    options.ExcludeSystemNamespaces();
                    
                    // Configurações avançadas
                    options.EnableSourceGeneration = true;
                    options.EnablePerformanceLogging = true;
                });
                
                // Configurar logging
                services.AddLogging(builder =>
                {
                    builder.AddConsole();
                    builder.SetMinimumLevel(LogLevel.Information);
                });
            })
            .Build();

        // Usar os serviços
        using var scope = host.Services.CreateScope();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        
        try
        {
            Console.WriteLine("=== Exemplo de Uso da Nova API AutoInject ===");
            Console.WriteLine("✅ Sem herança de classe base");
            Console.WriteLine("✅ Apenas anotações/atributos");
            Console.WriteLine("✅ Thread-safe e performático");
            Console.WriteLine("✅ Source generation para melhor performance");
            Console.WriteLine();
            
            // Testar notificação
            await notificationService.NotifyUserAsync(1, "Bem-vindo ao novo sistema!");
            
            Console.WriteLine();
            Console.WriteLine("✅ Exemplo executado com sucesso!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erro: {ex.Message}");
        }
    }
}

// ===== EXEMPLO DE MIDDLEWARE (ASP.NET Core) =====

/*
public class Startup
{
    public void ConfigureServices(IServiceCollection services)
    {
        // Registrar AutoInject moderno
        services.AddModernAutoInject(options =>
        {
            options.ScanCurrentAssembly();
            options.ExcludeSystemNamespaces();
            options.EnableSourceGeneration = true;
        });
        
        // Outros serviços...
        services.AddControllers();
    }
    
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        // Usar middleware do AutoInject moderno
        app.UseModernAutoInject();
        
        // Outros middlewares...
        app.UseRouting();
        app.UseEndpoints(endpoints => endpoints.MapControllers());
    }
}
*/

// ===== EXEMPLO DE CONTROLLER (ASP.NET Core) =====

/*
[ApiController]
[Route("api/[controller]")]
[AutoInjectIntercept(EnableLogging = true, Scope = "WebAPI")]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepository;
    private readonly INotificationService _notificationService;
    
    public UsersController(
        IUserRepository userRepository,
        INotificationService notificationService)
    {
        _userRepository = userRepository;
        _notificationService = notificationService;
    }
    
    [HttpGet("{id}")]
    public async Task<ActionResult<User>> GetUser(int id)
    {
        var user = await _userRepository.GetUserByIdAsync(id);
        return Ok(user);
    }
    
    [HttpPost("{id}/notify")]
    public async Task<IActionResult> NotifyUser(int id, [FromBody] string message)
    {
        await _notificationService.NotifyUserAsync(id, message);
        return Ok(new { success = true });
    }
}
*/