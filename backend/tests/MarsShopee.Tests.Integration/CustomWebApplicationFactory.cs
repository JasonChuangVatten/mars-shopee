using MarsShopee.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MarsShopee.Tests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string TestDatabaseName = "MarsShopeeTestDb_" + Guid.NewGuid().ToString();
    
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Set environment to Testing
            context.HostingEnvironment.EnvironmentName = "Testing";
            
            // Add Testing configuration
            config.AddJsonFile("appsettings.Testing.json", optional: false, reloadOnChange: true);
        });

        builder.ConfigureServices(services =>
        {
            // Remove existing DbContext registrations
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll(typeof(DbContextOptions));

            // Add DbContext using in-memory database for testing
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase(TestDatabaseName);
                options.EnableSensitiveDataLogging();
            }, ServiceLifetime.Scoped);

            // Suppress logging noise during tests
            services.Configure<LoggerFilterOptions>(options =>
            {
                options.MinLevel = LogLevel.Warning;
            });

            // Increase form limit for testing large file uploads
            services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 10 * 1024 * 1024; // 10MB
            });
        });

        // Configure test server
        builder.UseEnvironment("Testing");
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Seed test data after host is created
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        // Ensure database is created
        db.Database.EnsureCreated();
        
        // Seed test data
        SeedTestData(db);

        return host;
    }

    private static void SeedTestData(ApplicationDbContext db)
    {
        // Clear existing data
        db.Products.RemoveRange(db.Products);
        db.Users.RemoveRange(db.Users);
        db.SaveChanges();

        // Seed default user (mars)
        if (!db.Users.Any(u => u.Username == "mars"))
        {
            var user = new MarsShopee.Core.Entities.User
            {
                Username = "mars",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("!QAZ2wsx"),
                CreatedAt = DateTime.UtcNow
            };
            db.Users.Add(user);
            db.SaveChanges();
        }

        // Seed some test products
        if (!db.Products.Any())
        {
            var products = new[]
            {
                new MarsShopee.Core.Entities.Product
                {
                    Name = "Test Product 1",
                    Description = "Description 1",
                    Stock = 100,
                    Price = 99.99m,
                    ImagePath = "/uploads/products/test1.jpg",
                    StorageLocation = "A-1-1",
                    CreatedAt = DateTime.UtcNow
                },
                new MarsShopee.Core.Entities.Product
                {
                    Name = "Test Product 2",
                    Description = "Description 2",
                    Stock = 50,
                    Price = 149.99m,
                    ImagePath = "/uploads/products/test2.jpg",
                    StorageLocation = "A-1-2",
                    CreatedAt = DateTime.UtcNow
                }
            };
            
            db.Products.AddRange(products);
            db.SaveChanges();
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
    }
}
