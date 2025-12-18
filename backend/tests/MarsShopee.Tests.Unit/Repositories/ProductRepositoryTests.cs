using MarsShopee.Core.Entities;
using MarsShopee.Infrastructure.Data;
using MarsShopee.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MarsShopee.Tests.Unit.Repositories;

public class ProductRepositoryTests
{
    private ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task GetPagedAsync_WithoutSearchTerm_ShouldReturnAllProducts()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new ProductRepository(context);

        var products = new List<Product>
        {
            new Product { Name = "Product 1", Stock = 10, Price = 99.99m, ImagePath = "/test1.jpg", CreatedAt = DateTime.UtcNow.AddDays(-2) },
            new Product { Name = "Product 2", Stock = 20, Price = 199.99m, ImagePath = "/test2.jpg", CreatedAt = DateTime.UtcNow.AddDays(-1) },
            new Product { Name = "Product 3", Stock = 30, Price = 299.99m, ImagePath = "/test3.jpg", CreatedAt = DateTime.UtcNow }
        };

        foreach (var product in products)
        {
            await context.Products.AddAsync(product);
        }
        await context.SaveChangesAsync();

        // Act
        var result = await repository.GetPagedAsync(1, 10, null);

        // Assert
        Assert.Equal(3, result.Count());
        Assert.Equal("Product 3", result.First().Name); // Newest first
    }

    [Fact]
    public async Task GetPagedAsync_WithSearchTerm_ShouldReturnFilteredProducts()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new ProductRepository(context);

        var products = new List<Product>
        {
            new Product { Name = "iPhone 15", Stock = 10, Price = 29999m, ImagePath = "/test1.jpg", CreatedAt = DateTime.UtcNow },
            new Product { Name = "Samsung Galaxy", Stock = 20, Price = 24999m, ImagePath = "/test2.jpg", CreatedAt = DateTime.UtcNow },
            new Product { Name = "iPhone 14", Stock = 30, Price = 24999m, ImagePath = "/test3.jpg", CreatedAt = DateTime.UtcNow }
        };

        foreach (var product in products)
        {
            await context.Products.AddAsync(product);
        }
        await context.SaveChangesAsync();

        // Act
        var result = await repository.GetPagedAsync(1, 10, "iPhone");

        // Assert
        Assert.Equal(2, result.Count());
        Assert.All(result, p => Assert.Contains("iPhone", p.Name));
    }

    [Fact]
    public async Task GetPagedAsync_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new ProductRepository(context);

        for (int i = 1; i <= 30; i++)
        {
            await context.Products.AddAsync(new Product
            {
                Name = $"Product {i}",
                Stock = 10,
                Price = 99.99m,
                ImagePath = $"/test{i}.jpg",
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            });
        }
        await context.SaveChangesAsync();

        // Act
        var page1 = await repository.GetPagedAsync(1, 10, null);
        var page2 = await repository.GetPagedAsync(2, 10, null);

        // Assert
        Assert.Equal(10, page1.Count());
        Assert.Equal(10, page2.Count());
        Assert.NotEqual(page1.First().Id, page2.First().Id);
    }

    [Fact]
    public async Task GetTotalCountAsync_WithoutSearchTerm_ShouldReturnTotalCount()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new ProductRepository(context);

        for (int i = 1; i <= 5; i++)
        {
            await context.Products.AddAsync(new Product
            {
                Name = $"Product {i}",
                Stock = 10,
                Price = 99.99m,
                ImagePath = $"/test{i}.jpg",
                CreatedAt = DateTime.UtcNow
            });
        }
        await context.SaveChangesAsync();

        // Act
        var count = await repository.GetTotalCountAsync(null);

        // Assert
        Assert.Equal(5, count);
    }

    [Fact]
    public async Task GetTotalCountAsync_WithSearchTerm_ShouldReturnFilteredCount()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new ProductRepository(context);

        var products = new List<Product>
        {
            new Product { Name = "iPhone 15", Stock = 10, Price = 29999m, ImagePath = "/test1.jpg", CreatedAt = DateTime.UtcNow },
            new Product { Name = "Samsung Galaxy", Stock = 20, Price = 24999m, ImagePath = "/test2.jpg", CreatedAt = DateTime.UtcNow },
            new Product { Name = "iPhone 14", Stock = 30, Price = 24999m, ImagePath = "/test3.jpg", CreatedAt = DateTime.UtcNow }
        };

        foreach (var product in products)
        {
            await context.Products.AddAsync(product);
        }
        await context.SaveChangesAsync();

        // Act
        var count = await repository.GetTotalCountAsync("iPhone");

        // Assert
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ShouldReturnProduct()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new ProductRepository(context);

        var product = new Product
        {
            Name = "Test Product",
            Stock = 10,
            Price = 99.99m,
            ImagePath = "/test.jpg",
            CreatedAt = DateTime.UtcNow
        };

        await context.Products.AddAsync(product);
        await context.SaveChangesAsync();

        // Act
        var result = await repository.GetByIdAsync(product.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test Product", result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ShouldReturnNull()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new ProductRepository(context);

        // Act
        var result = await repository.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
    }
}
