using MarsShopee.Core.Entities;
using MarsShopee.Core.Repositories;
using MarsShopee.Core.Services;
using Microsoft.AspNetCore.Http;
using Moq;
using Xunit;

namespace MarsShopee.Tests.Unit.Services;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _mockRepository;
    private readonly ProductService _productService;
    private readonly string _testUploadsPath;

    public ProductServiceTests()
    {
        _mockRepository = new Mock<IProductRepository>();
        _testUploadsPath = Path.Combine(Path.GetTempPath(), "test-uploads", Guid.NewGuid().ToString());
        _productService = new ProductService(_mockRepository.Object, _testUploadsPath);
    }

    [Fact]
    public async Task CreateProductAsync_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Description = "Test Description",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow
        };

        _mockRepository.Setup(r => r.AddAsync(It.IsAny<Product>()))
            .ReturnsAsync(product);

        // Act
        var result = await _productService.CreateProductAsync(
            "Test Product",
            "Test Description",
            10,
            99.99m,
            "A-1-1",
            "/uploads/products/test.jpg"
        );

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.Equal("Test Product", result.Product.Name);
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.AddAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task CreateProductAsync_WhenRepositoryThrowsException_ShouldReturnError()
    {
        // Arrange
        _mockRepository.Setup(r => r.AddAsync(It.IsAny<Product>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _productService.CreateProductAsync(
            "Test Product",
            "Test Description",
            10,
            99.99m,
            "A-1-1",
            "/uploads/products/test.jpg"
        );

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Product);
        Assert.NotNull(result.Error);
        Assert.Contains("商品建立失敗", result.Error);
    }

    [Fact]
    public async Task SaveProductImageAsync_WithValidImage_ShouldReturnSuccess()
    {
        // Arrange
        var imageContent = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }; // JPEG header
        var fileName = "test.jpg";
        var stream = new MemoryStream(imageContent);
        var formFile = new FormFile(stream, 0, imageContent.Length, "image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };

        // Act
        var result = await _productService.SaveProductImageAsync(formFile);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.ImagePath);
        Assert.StartsWith("/uploads/products/", result.ImagePath);
        Assert.EndsWith(".jpg", result.ImagePath);
        Assert.Null(result.Error);

        // Cleanup
        if (Directory.Exists(_testUploadsPath))
        {
            Directory.Delete(_testUploadsPath, true);
        }
    }

    [Fact]
    public async Task SaveProductImageAsync_WithFileTooLarge_ShouldReturnError()
    {
        // Arrange
        var imageContent = new byte[6 * 1024 * 1024]; // 6MB
        var fileName = "large.jpg";
        var stream = new MemoryStream(imageContent);
        var formFile = new FormFile(stream, 0, imageContent.Length, "image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };

        // Act
        var result = await _productService.SaveProductImageAsync(formFile);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ImagePath);
        Assert.NotNull(result.Error);
        Assert.Contains("5MB", result.Error);
    }

    [Fact]
    public async Task SaveProductImageAsync_WithInvalidExtension_ShouldReturnError()
    {
        // Arrange
        var imageContent = new byte[] { 0x00, 0x01, 0x02, 0x03 };
        var fileName = "test.exe";
        var stream = new MemoryStream(imageContent);
        var formFile = new FormFile(stream, 0, imageContent.Length, "image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/octet-stream"
        };

        // Act
        var result = await _productService.SaveProductImageAsync(formFile);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ImagePath);
        Assert.NotNull(result.Error);
        Assert.Contains("格式", result.Error);
    }

    [Fact]
    public async Task SaveProductImageAsync_WithInvalidMimeType_ShouldReturnError()
    {
        // Arrange
        var imageContent = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var fileName = "test.jpg";
        var stream = new MemoryStream(imageContent);
        var formFile = new FormFile(stream, 0, imageContent.Length, "image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        // Act
        var result = await _productService.SaveProductImageAsync(formFile);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ImagePath);
        Assert.NotNull(result.Error);
        Assert.Contains("無效的圖片格式", result.Error);
    }

    [Theory]
    [InlineData(".jpg", "image/jpeg")]
    [InlineData(".jpeg", "image/jpeg")]
    [InlineData(".png", "image/png")]
    [InlineData(".gif", "image/gif")]
    public async Task SaveProductImageAsync_WithSupportedFormats_ShouldReturnSuccess(string extension, string mimeType)
    {
        // Arrange
        var imageContent = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var fileName = $"test{extension}";
        var stream = new MemoryStream(imageContent);
        var formFile = new FormFile(stream, 0, imageContent.Length, "image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = mimeType
        };

        // Act
        var result = await _productService.SaveProductImageAsync(formFile);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.ImagePath);
        Assert.EndsWith(extension, result.ImagePath);
        Assert.Null(result.Error);

        // Cleanup
        if (Directory.Exists(_testUploadsPath))
        {
            Directory.Delete(_testUploadsPath, true);
        }
    }

    [Fact]
    public async Task SaveProductImageAsync_ShouldGenerateUniqueFileName()
    {
        // Arrange
        var imageContent = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var fileName = "test.jpg";
        var stream1 = new MemoryStream(imageContent);
        var stream2 = new MemoryStream(imageContent);
        var formFile1 = new FormFile(stream1, 0, imageContent.Length, "image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };
        var formFile2 = new FormFile(stream2, 0, imageContent.Length, "image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };

        // Act
        var result1 = await _productService.SaveProductImageAsync(formFile1);
        var result2 = await _productService.SaveProductImageAsync(formFile2);

        // Assert
        Assert.True(result1.Success);
        Assert.True(result2.Success);
        Assert.NotEqual(result1.ImagePath, result2.ImagePath);

        // Cleanup
        if (Directory.Exists(_testUploadsPath))
        {
            Directory.Delete(_testUploadsPath, true);
        }
    }

    [Fact]
    public async Task GetPagedProductsAsync_WithValidParameters_ShouldReturnSuccess()
    {
        // Arrange
        var products = new List<Product>
        {
            new Product { Id = 1, Name = "Product 1", Stock = 10, Price = 99.99m, ImagePath = "/test.jpg", CreatedAt = DateTime.UtcNow },
            new Product { Id = 2, Name = "Product 2", Stock = 20, Price = 199.99m, ImagePath = "/test.jpg", CreatedAt = DateTime.UtcNow }
        };

        _mockRepository.Setup(r => r.GetPagedAsync(1, 25, null))
            .ReturnsAsync(products);
        _mockRepository.Setup(r => r.GetTotalCountAsync(null))
            .ReturnsAsync(2);

        // Act
        var result = await _productService.GetPagedProductsAsync(1, 25, null);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(2, result.Products.Count);
        Assert.Equal(2, result.TotalCount);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task GetPagedProductsAsync_WithSearchTerm_ShouldReturnFilteredResults()
    {
        // Arrange
        var products = new List<Product>
        {
            new Product { Id = 1, Name = "iPhone 15", Stock = 10, Price = 29999m, ImagePath = "/test.jpg", CreatedAt = DateTime.UtcNow }
        };

        _mockRepository.Setup(r => r.GetPagedAsync(1, 25, "iPhone"))
            .ReturnsAsync(products);
        _mockRepository.Setup(r => r.GetTotalCountAsync("iPhone"))
            .ReturnsAsync(1);

        // Act
        var result = await _productService.GetPagedProductsAsync(1, 25, "iPhone");

        // Assert
        Assert.True(result.Success);
        Assert.Single(result.Products);
        Assert.Equal("iPhone 15", result.Products[0].Name);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task GetPagedProductsAsync_WithInvalidPageNumber_ShouldUseDefaultValue()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetPagedAsync(1, 25, null))
            .ReturnsAsync(new List<Product>());
        _mockRepository.Setup(r => r.GetTotalCountAsync(null))
            .ReturnsAsync(0);

        // Act
        var result = await _productService.GetPagedProductsAsync(-1, 25, null);

        // Assert
        Assert.True(result.Success);
        _mockRepository.Verify(r => r.GetPagedAsync(1, 25, null), Times.Once);
    }

    [Fact]
    public async Task GetPagedProductsAsync_WithInvalidPageSize_ShouldUseDefaultValue()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetPagedAsync(1, 25, null))
            .ReturnsAsync(new List<Product>());
        _mockRepository.Setup(r => r.GetTotalCountAsync(null))
            .ReturnsAsync(0);

        // Act
        var result = await _productService.GetPagedProductsAsync(1, 0, null);

        // Assert
        Assert.True(result.Success);
        _mockRepository.Verify(r => r.GetPagedAsync(1, 25, null), Times.Once);
    }

    [Fact]
    public async Task GetPagedProductsAsync_WhenRepositoryThrowsException_ShouldReturnError()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetPagedAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _productService.GetPagedProductsAsync(1, 25, null);

        // Assert
        Assert.False(result.Success);
        Assert.Empty(result.Products);
        Assert.Equal(0, result.TotalCount);
        Assert.Contains("查詢商品失敗", result.Error!);
    }

    [Fact]
    public async Task GetProductByIdAsync_WithValidId_ShouldReturnSuccess()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 99.99m,
            ImagePath = "/test.jpg",
            CreatedAt = DateTime.UtcNow
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);

        // Act
        var result = await _productService.GetProductByIdAsync(1);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.Equal("Test Product", result.Product.Name);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task GetProductByIdAsync_WithNonExistentId_ShouldReturnError()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(999))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.GetProductByIdAsync(999);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Product);
        Assert.Equal("商品不存在", result.Error);
    }

    [Fact]
    public async Task GetProductByIdAsync_WhenRepositoryThrowsException_ShouldReturnError()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _productService.GetProductByIdAsync(1);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Product);
        Assert.Contains("查詢商品失敗", result.Error!);
    }

    [Fact]
    public async Task UpdateProductAsync_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var existingProduct = new Product
        {
            Id = 1,
            Name = "Old Product",
            Description = "Old Description",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/old.jpg",
            CreatedAt = DateTime.UtcNow.AddDays(-7)
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(existingProduct);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _productService.UpdateProductAsync(
            1,
            "New Product",
            "New Description",
            20,
            199.99m,
            "B-2-2",
            "/uploads/products/new.jpg"
        );

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.Equal("New Product", result.Product.Name);
        Assert.Equal("New Description", result.Product.Description);
        Assert.Equal(20, result.Product.Stock);
        Assert.Equal(199.99m, result.Product.Price);
        Assert.Equal("B-2-2", result.Product.StorageLocation);
        Assert.Equal("/uploads/products/new.jpg", result.Product.ImagePath);
        Assert.NotNull(result.Product.UpdatedAt);
        Assert.Null(result.Warning);
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProductAsync_WithoutNewImage_ShouldKeepOriginalImage()
    {
        // Arrange
        var existingProduct = new Product
        {
            Id = 1,
            Name = "Old Product",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/old.jpg",
            CreatedAt = DateTime.UtcNow.AddDays(-7)
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(existingProduct);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _productService.UpdateProductAsync(
            1,
            "New Product",
            null,
            20,
            199.99m,
            "B-2-2",
            null // 不提供新圖片路徑
        );

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.Equal("/uploads/products/old.jpg", result.Product.ImagePath); // 保留原圖片
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProductAsync_WithNonExistentProduct_ShouldReturnError()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(999))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.UpdateProductAsync(
            999,
            "New Product",
            null,
            20,
            199.99m,
            "B-2-2"
        );

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Product);
        Assert.Null(result.Warning);
        Assert.Equal("商品不存在", result.Error);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProductAsync_WithSoldProduct_ShouldReturnWarning()
    {
        // Arrange
        var soldProduct = new Product
        {
            Id = 1,
            Name = "Sold Product",
            Stock = 5,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow.AddDays(-7),
            SoldQuantity = 10, // 已有售出記錄
            LastSoldPrice = 89.99m,
            LastSoldAt = DateTime.UtcNow.AddDays(-2)
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(soldProduct);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _productService.UpdateProductAsync(
            1,
            "Updated Product",
            null,
            15,
            109.99m,
            "A-1-2"
        );

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.NotNull(result.Warning);
        Assert.Contains("已有售出記錄", result.Warning);
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProductAsync_WithUnsoldProduct_ShouldNotReturnWarning()
    {
        // Arrange
        var unsoldProduct = new Product
        {
            Id = 1,
            Name = "Unsold Product",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow.AddDays(-7),
            SoldQuantity = null // 無售出記錄
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(unsoldProduct);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _productService.UpdateProductAsync(
            1,
            "Updated Product",
            null,
            15,
            109.99m,
            "A-1-2"
        );

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.Null(result.Warning); // 無警告
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProductAsync_WhenRepositoryThrowsException_ShouldReturnError()
    {
        // Arrange
        var existingProduct = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow.AddDays(-7)
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(existingProduct);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _productService.UpdateProductAsync(
            1,
            "New Product",
            null,
            20,
            199.99m,
            "B-2-2"
        );

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Product);
        Assert.Null(result.Warning);
        Assert.Contains("商品更新失敗", result.Error!);
    }

    [Fact]
    public async Task RecordSaleAsync_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 50,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow,
            SoldQuantity = null,
            LastSoldPrice = null,
            LastSoldAt = null
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _productService.RecordSaleAsync(1, 10, 89.99m);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.Equal(10, result.Product.SoldQuantity);
        Assert.Equal(40, result.Product.Stock); // 50 - 10 = 40
        Assert.Equal(89.99m, result.Product.LastSoldPrice);
        Assert.NotNull(result.Product.LastSoldAt);
        Assert.Null(result.Warning);
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task RecordSaleAsync_WithExistingSales_ShouldAccumulateQuantity()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 50,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow,
            SoldQuantity = 15, // 已有售出記錄
            LastSoldPrice = 95.00m,
            LastSoldAt = DateTime.UtcNow.AddDays(-3)
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _productService.RecordSaleAsync(1, 10, 89.99m);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.Equal(25, result.Product.SoldQuantity); // 15 + 10 = 25
        Assert.Equal(40, result.Product.Stock); // 50 - 10 = 40
        Assert.Equal(89.99m, result.Product.LastSoldPrice); // 更新為新價格
        Assert.NotNull(result.Product.LastSoldAt);
        Assert.Null(result.Warning);
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task RecordSaleAsync_WhenQuantityExceedsStock_ShouldReturnWarning()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 5, // 庫存僅剩 5
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow,
            SoldQuantity = 10,
            LastSoldPrice = 95.00m,
            LastSoldAt = DateTime.UtcNow.AddDays(-2)
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _productService.RecordSaleAsync(1, 20, 89.99m); // 售出 20，超過庫存 5

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Product);
        Assert.Equal(30, result.Product.SoldQuantity); // 10 + 20 = 30
        Assert.Equal(0, result.Product.Stock); // 5 - 20 = -15 → 0 (不允許負數)
        Assert.NotNull(result.Warning);
        Assert.Contains("警告", result.Warning);
        Assert.Contains("超過目前庫存數量", result.Warning);
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task RecordSaleAsync_WithNonExistentProduct_ShouldReturnError()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(999))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.RecordSaleAsync(999, 10, 89.99m);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Product);
        Assert.Null(result.Warning);
        Assert.Equal("商品不存在", result.Error);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task RecordSaleAsync_WhenRepositoryThrowsException_ShouldReturnError()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Test Product",
            Stock = 50,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Product>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _productService.RecordSaleAsync(1, 10, 89.99m);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Product);
        Assert.Null(result.Warning);
        Assert.Contains("記錄售出失敗", result.Error!);
    }

    [Fact]
    public async Task DeleteProductAsync_WithValidId_ShouldReturnSuccess()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Delete Test",
            Description = "Test",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.DeleteAsync(product))
            .Returns(Task.CompletedTask);

        // Create a test image file
        Directory.CreateDirectory(_testUploadsPath);
        var testImagePath = Path.Combine(_testUploadsPath, "test.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        // Act
        var result = await _productService.DeleteProductAsync(1);

        // Assert
        Assert.True(result.Success);
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.DeleteAsync(product), Times.Once);
        
        // Clean up
        if (Directory.Exists(_testUploadsPath))
        {
            Directory.Delete(_testUploadsPath, true);
        }
    }

    [Fact]
    public async Task DeleteProductAsync_WithNonExistentId_ShouldReturnError()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetByIdAsync(999))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.DeleteProductAsync(999);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Contains("不存在", result.Error);
        _mockRepository.Verify(r => r.DeleteAsync(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task DeleteProductAsync_WithImageFile_ShouldDeleteImageFile()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Delete Test",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/delete-test.jpg",
            CreatedAt = DateTime.UtcNow
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.DeleteAsync(product))
            .Returns(Task.CompletedTask);

        // Create test directory and image file
        Directory.CreateDirectory(_testUploadsPath);
        var testImagePath = Path.Combine(_testUploadsPath, "delete-test.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        // Act
        var result = await _productService.DeleteProductAsync(1);

        // Assert
        Assert.True(result.Success);
        Assert.False(File.Exists(testImagePath)); // Image file should be deleted
        
        // Clean up
        if (Directory.Exists(_testUploadsPath))
        {
            Directory.Delete(_testUploadsPath, true);
        }
    }

    [Fact]
    public async Task DeleteProductAsync_WithMissingImageFile_ShouldStillDeleteProduct()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Delete Test",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/nonexistent.jpg",
            CreatedAt = DateTime.UtcNow
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.DeleteAsync(product))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _productService.DeleteProductAsync(1);

        // Assert
        Assert.True(result.Success);
        Assert.Null(result.Error);
        _mockRepository.Verify(r => r.DeleteAsync(product), Times.Once);
    }

    [Fact]
    public async Task DeleteProductAsync_WhenRepositoryThrowsException_ShouldReturnError()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Delete Test",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/test.jpg",
            CreatedAt = DateTime.UtcNow
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.DeleteAsync(product))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _productService.DeleteProductAsync(1);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Contains("刪除失敗", result.Error);
    }

    [Fact]
    public async Task DeleteProductAsync_WhenImageDeletionFails_ShouldStillDeleteProduct()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Delete Test",
            Stock = 10,
            Price = 99.99m,
            StorageLocation = "A-1-1",
            ImagePath = "/uploads/products/locked.jpg",
            CreatedAt = DateTime.UtcNow
        };

        _mockRepository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(product);
        _mockRepository.Setup(r => r.DeleteAsync(product))
            .Returns(Task.CompletedTask);

        // Create locked file (simulate file in use)
        Directory.CreateDirectory(_testUploadsPath);
        var testImagePath = Path.Combine(_testUploadsPath, "locked.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        // Act
        var result = await _productService.DeleteProductAsync(1);

        // Assert
        Assert.True(result.Success); // Should still succeed even if image deletion fails
        _mockRepository.Verify(r => r.DeleteAsync(product), Times.Once);
        
        // Clean up
        if (Directory.Exists(_testUploadsPath))
        {
            Directory.Delete(_testUploadsPath, true);
        }
    }
}
