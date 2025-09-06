using AutoInject.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using Microsoft.AspNetCore.Http;
using Moq;

namespace AutoInject.Tests
{
    public class ModernAutoInjectTests
    {
        [Fact]
        public void DependencyInjector_Should_Inject_Dependencies_Without_Static_State()
        {
            // Arrange
            var services = new ServiceCollection();
            services.AddSingleton<ITestRepository, TestRepository>();
            services.AddLogging();
            
            var serviceProvider = services.BuildServiceProvider();
            var scopeManager = new ScopeManager(serviceProvider);
            var typeDiscovery = new TypeDiscovery();
            var injector = new DependencyInjector(serviceProvider, scopeManager, typeDiscovery);
            
            var testClass = new ModernTestClass();
            
            // Act
            injector.InjectDependencies(testClass);
            
            // Assert
            Assert.NotNull(testClass.Repository);
            Assert.IsType<TestRepository>(testClass.Repository);
        }
        
        [Fact]
        public void ScopeManager_Should_Create_Unique_Scopes_Per_Context()
        {
            // Arrange
            var services = new ServiceCollection();
            services.AddScoped<ITestRepository, TestRepository>();
            var serviceProvider = services.BuildServiceProvider();
            var scopeManager = new ScopeManager(serviceProvider);
            
            // Act
            var scope1 = scopeManager.GetOrCreateScope("context1");
            var scope2 = scopeManager.GetOrCreateScope("context2");
            var scope1Again = scopeManager.GetOrCreateScope("context1");
            
            // Assert
            Assert.NotSame(scope1, scope2);
            Assert.Same(scope1, scope1Again);
            Assert.Equal(2, scopeManager.ActiveScopeCount);
        }
        
        [Fact]
        public void TypeDiscovery_Should_Find_Implementations_With_Caching()
        {
            // Arrange
            var typeDiscovery = new TypeDiscovery();
            typeDiscovery.RegisterAssemblies(typeof(ModernAutoInjectTests).Assembly);
            
            // Act
            var implementation1 = typeDiscovery.FindImplementation(typeof(ITestRepository));
            var implementation2 = typeDiscovery.FindImplementation(typeof(ITestRepository)); // Should use cache
            
            // Assert
            Assert.NotNull(implementation1);
            Assert.Equal(typeof(TestRepository), implementation1);
            Assert.Same(implementation1, implementation2); // Cached result
            Assert.True(typeDiscovery.IsCached(typeof(ITestRepository)));
        }
        
        [Fact]
        public void ModernAutoInjectInterceptor_Should_Process_Instances_With_Attribute()
        {
            // Arrange
            var services = new ServiceCollection();
            services.AddSingleton<ITestRepository, TestRepository>();
            services.AddLogging();
            
            var serviceProvider = services.BuildServiceProvider();
            var scopeManager = new ScopeManager(serviceProvider);
            var typeDiscovery = new TypeDiscovery();
            var injector = new DependencyInjector(serviceProvider, scopeManager, typeDiscovery);
            
            ModernAutoInjectInterceptor.Configure(injector);
            
            var testClass = new ModernInterceptTestClass();
            
            // Act
            var processedInstance = ModernAutoInjectInterceptor.ProcessInstance(testClass);
            
            // Assert
            Assert.Same(testClass, processedInstance);
            Assert.NotNull(testClass.Repository);
        }
        
        [Fact]
        public void ModernAutoInjectExtensions_Should_Register_Services_Correctly()
        {
            // Arrange
            var services = new ServiceCollection();
            services.AddLogging();
            
            // Act
            services.AddModernAutoInject(typeof(ModernAutoInjectTests).Assembly);
            var serviceProvider = services.BuildServiceProvider();
            
            // Assert
            var injector = serviceProvider.GetService<IDependencyInjector>();
            var scopeManager = serviceProvider.GetService<IScopeManager>();
            var typeDiscovery = serviceProvider.GetService<ITypeDiscovery>();
            
            Assert.NotNull(injector);
            Assert.NotNull(scopeManager);
            Assert.NotNull(typeDiscovery);
        }
        
        [Fact]
        public void ScopeManager_Should_Dispose_Scopes_Properly()
        {
            // Arrange
            var services = new ServiceCollection();
            services.AddScoped<ITestRepository, TestRepository>();
            var serviceProvider = services.BuildServiceProvider();
            var scopeManager = new ScopeManager(serviceProvider);
            
            var scope = scopeManager.GetOrCreateScope("test");
            Assert.Equal(1, scopeManager.ActiveScopeCount);
            
            // Act
            scopeManager.DisposeScope("test");
            
            // Assert
            Assert.Equal(0, scopeManager.ActiveScopeCount);
            Assert.False(scopeManager.HasScope("test"));
        }
        
        [Fact]
        public void DependencyInjector_Should_Create_Instances_With_Dependencies()
        {
            // Arrange
            var services = new ServiceCollection();
            services.AddSingleton<ITestRepository, TestRepository>();
            services.AddLogging();
            
            var serviceProvider = services.BuildServiceProvider();
            var scopeManager = new ScopeManager(serviceProvider);
            var typeDiscovery = new TypeDiscovery();
            var injector = new DependencyInjector(serviceProvider, scopeManager, typeDiscovery);
            
            // Act
            var instance = injector.CreateInstance<ModernTestClass>();
            
            // Assert
            Assert.NotNull(instance);
            Assert.NotNull(instance.Repository);
        }
        
        [Fact]
        public void TypeDiscovery_Should_Exclude_System_Namespaces()
        {
            // Arrange
            var typeDiscovery = new TypeDiscovery();
            typeDiscovery.RegisterAssemblies(typeof(string).Assembly); // System assembly
            
            // Act
            var implementation = typeDiscovery.FindImplementation(typeof(IDisposable));
            
            // Assert - Should not find implementations from excluded namespaces
            Assert.Null(implementation);
        }
    }
    
    // Test classes
    public class ModernTestClass
    {
        [Injectable]
        public ITestRepository? Repository { get; set; }
    }
    
    [AutoInjectIntercept]
    public class ModernInterceptTestClass
    {
        [Injectable]
        public ITestRepository? Repository { get; set; }
    }
    
    public interface ITestRepository
    {
        void Save();
    }
    
    public class TestRepository : ITestRepository
    {
        public void Save()
        {
            // Implementation
        }
    }
}