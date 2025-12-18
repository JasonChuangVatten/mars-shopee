using MarsShopee.Core.Entities;
using MarsShopee.Core.Extensions;
using MarsShopee.Core.Models;
using Xunit;

namespace MarsShopee.Tests.Unit.Extensions;

public class ProductExtensionsTests
{
    [Fact]
    public void ToDto_WithCompleteProduct_ShouldMapAllFields()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Description = "Test Description",
            Stock = 100,
            Price = 299.99m,
            ImagePath = "/uploads/products/test.jpg",
            StorageLocation = "A-1-1",
            CreatedAt = new DateTime(2025, 12, 18, 10, 30, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2025, 12, 18, 14, 45, 0, DateTimeKind.Utc),
            LastSoldAt = new DateTime(2025, 12, 18, 16, 20, 0, DateTimeKind.Utc),
            LastSoldPrice = 279.99m,
            SoldQuantity = 5
        };

        // Act
        var dto = product.ToDto();

        // Assert
        Assert.NotNull(dto);
        Assert.Equal(1, dto.Id);
        Assert.Equal("Test Product", dto.Name);
        Assert.Equal("Test Description", dto.Description);
        Assert.Equal(100, dto.Stock);
        Assert.Equal(299.99m, dto.Price);
        Assert.Equal("/uploads/products/test.jpg", dto.ImageUrl);
        Assert.Equal("A-1-1", dto.StorageLocation);
        Assert.Equal("2025-12-18 10:30:00", dto.CreatedAt);
        Assert.Equal("2025-12-18 14:45:00", dto.UpdatedAt);
        Assert.Equal("2025-12-18 16:20:00", dto.LastSoldAt);
        Assert.Equal(279.99m, dto.LastSoldPrice);
        Assert.Equal(5, dto.SoldQuantity);
        Assert.True(dto.HasSoldRecord);
    }

    [Fact]
    public void ToDto_WithMinimalProduct_ShouldHandleNullableFields()
    {
        // Arrange
        var product = new Product
        {
            Id = 2,
            Name = "Minimal Product",
            Description = null,
            Stock = 50,
            Price = 149.99m,
            ImagePath = "/uploads/products/minimal.png",
            StorageLocation = "B-2-2",
            CreatedAt = new DateTime(2025, 12, 18, 9, 0, 0, DateTimeKind.Utc),
            UpdatedAt = null,
            LastSoldAt = null,
            LastSoldPrice = null,
            SoldQuantity = null
        };

        // Act
        var dto = product.ToDto();

        // Assert
        Assert.NotNull(dto);
        Assert.Equal(2, dto.Id);
        Assert.Equal("Minimal Product", dto.Name);
        Assert.Null(dto.Description);
        Assert.Equal(50, dto.Stock);
        Assert.Equal(149.99m, dto.Price);
        Assert.Equal("/uploads/products/minimal.png", dto.ImageUrl);
        Assert.Equal("B-2-2", dto.StorageLocation);
        Assert.Equal("2025-12-18 09:00:00", dto.CreatedAt);
        Assert.Null(dto.UpdatedAt);
        Assert.Null(dto.LastSoldAt);
        Assert.Null(dto.LastSoldPrice);
        Assert.Null(dto.SoldQuantity);
        Assert.False(dto.HasSoldRecord);
    }

    [Fact]
    public void ToDto_WithImagePath_ShouldExtractFileName()
    {
        // Arrange
        var product = new Product
        {
            Id = 3,
            Name = "Image Test Product",
            Stock = 10,
            Price = 99.99m,
            ImagePath = "/uploads/products/3fa85f64-5717-4562-b3fc-2c963f66afa6.jpg",
            StorageLocation = "C-3-3",
            CreatedAt = DateTime.UtcNow
        };

        // Act
        var dto = product.ToDto();

        // Assert
        Assert.NotNull(dto);
        Assert.Equal("/uploads/products/3fa85f64-5717-4562-b3fc-2c963f66afa6.jpg", dto.ImageUrl);
    }

    [Fact]
    public void ToDto_WithNullImagePath_ShouldReturnNull()
    {
        // Arrange
        var product = new Product
        {
            Id = 4,
            Name = "No Image Product",
            Stock = 5,
            Price = 49.99m,
            ImagePath = null,
            StorageLocation = "D-4-4",
            CreatedAt = DateTime.UtcNow
        };

        // Act
        var dto = product.ToDto();

        // Assert
        Assert.NotNull(dto);
        Assert.Null(dto.ImageUrl);
    }

    [Fact]
    public void ToDto_WithZeroSoldQuantity_ShouldReturnFalseForHasSoldRecord()
    {
        // Arrange
        var product = new Product
        {
            Id = 5,
            Name = "Zero Sold Product",
            Stock = 20,
            Price = 199.99m,
            ImagePath = "/uploads/products/test.jpg",
            StorageLocation = "E-5-5",
            CreatedAt = DateTime.UtcNow,
            SoldQuantity = 0
        };

        // Act
        var dto = product.ToDto();

        // Assert
        Assert.NotNull(dto);
        Assert.Equal(0, dto.SoldQuantity);
        Assert.False(dto.HasSoldRecord);
    }

    [Fact]
    public void ToEntity_WithValidRequest_ShouldCreateProduct()
    {
        // Arrange
        var request = new ProductRequest
        {
            Name = "New Product",
            Description = "New Description",
            Stock = 75,
            Price = 399.99m,
            StorageLocation = "F-6-6"
        };

        // Act
        var product = request.ToEntity();

        // Assert
        Assert.NotNull(product);
        Assert.Equal("New Product", product.Name);
        Assert.Equal("New Description", product.Description);
        Assert.Equal(75, product.Stock);
        Assert.Equal(399.99m, product.Price);
        Assert.Equal("F-6-6", product.StorageLocation);
        Assert.True((DateTime.UtcNow - product.CreatedAt).TotalSeconds < 5);
        Assert.Null(product.UpdatedAt);
        Assert.Null(product.ImagePath);
    }

    [Fact]
    public void ToEntity_WithNullDescription_ShouldHandleNull()
    {
        // Arrange
        var request = new ProductRequest
        {
            Name = "Simple Product",
            Description = null,
            Stock = 30,
            Price = 89.99m,
            StorageLocation = "G-7-7"
        };

        // Act
        var product = request.ToEntity();

        // Assert
        Assert.NotNull(product);
        Assert.Equal("Simple Product", product.Name);
        Assert.Null(product.Description);
    }

    [Fact]
    public void UpdateFromRequest_WithValidRequest_ShouldUpdateFields()
    {
        // Arrange
        var product = new Product
        {
            Id = 10,
            Name = "Old Name",
            Description = "Old Description",
            Stock = 10,
            Price = 99.99m,
            ImagePath = "/uploads/products/old.jpg",
            StorageLocation = "H-8-8",
            CreatedAt = new DateTime(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = null
        };

        var request = new ProductRequest
        {
            Name = "Updated Name",
            Description = "Updated Description",
            Stock = 50,
            Price = 199.99m,
            StorageLocation = "I-9-9"
        };

        // Act
        product.UpdateFromRequest(request);

        // Assert
        Assert.Equal("Updated Name", product.Name);
        Assert.Equal("Updated Description", product.Description);
        Assert.Equal(50, product.Stock);
        Assert.Equal(199.99m, product.Price);
        Assert.Equal("I-9-9", product.StorageLocation);
        Assert.NotNull(product.UpdatedAt);
        Assert.True((DateTime.UtcNow - product.UpdatedAt!.Value).TotalSeconds < 5);
        Assert.Equal("/uploads/products/old.jpg", product.ImagePath); // ImagePath should not be changed
    }

    [Fact]
    public void UpdateFromRequest_ShouldNotModifyCreatedAt()
    {
        // Arrange
        var originalCreatedAt = new DateTime(2025, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var product = new Product
        {
            Id = 11,
            Name = "Test Product",
            Stock = 20,
            Price = 149.99m,
            ImagePath = "/uploads/products/test.jpg",
            StorageLocation = "J-10-10",
            CreatedAt = originalCreatedAt
        };

        var request = new ProductRequest
        {
            Name = "Updated Product",
            Stock = 30,
            Price = 199.99m,
            StorageLocation = "K-11-11"
        };

        // Act
        product.UpdateFromRequest(request);

        // Assert
        Assert.Equal(originalCreatedAt, product.CreatedAt);
    }

    [Fact]
    public void UpdateFromRequest_ShouldNotModifySoldFields()
    {
        // Arrange
        var product = new Product
        {
            Id = 12,
            Name = "Sold Product",
            Stock = 15,
            Price = 299.99m,
            ImagePath = "/uploads/products/sold.jpg",
            StorageLocation = "L-12-12",
            CreatedAt = new DateTime(2025, 10, 1, 0, 0, 0, DateTimeKind.Utc),
            LastSoldAt = new DateTime(2025, 12, 15, 10, 0, 0, DateTimeKind.Utc),
            LastSoldPrice = 279.99m,
            SoldQuantity = 10
        };

        var request = new ProductRequest
        {
            Name = "Updated Sold Product",
            Stock = 25,
            Price = 349.99m,
            StorageLocation = "M-13-13"
        };

        // Act
        product.UpdateFromRequest(request);

        // Assert
        Assert.Equal(new DateTime(2025, 12, 15, 10, 0, 0, DateTimeKind.Utc), product.LastSoldAt);
        Assert.Equal(279.99m, product.LastSoldPrice);
        Assert.Equal(10, product.SoldQuantity);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(100, true)]
    public void ToDto_HasSoldRecord_ShouldReflectSoldQuantity(int? soldQuantity, bool expectedHasSoldRecord)
    {
        // Arrange
        var product = new Product
        {
            Id = 13,
            Name = "HasSoldRecord Test",
            Stock = 50,
            Price = 99.99m,
            ImagePath = "/uploads/products/test.jpg",
            StorageLocation = "N-14-14",
            CreatedAt = DateTime.UtcNow,
            SoldQuantity = soldQuantity
        };

        // Act
        var dto = product.ToDto();

        // Assert
        Assert.Equal(expectedHasSoldRecord, dto.HasSoldRecord);
    }
}
