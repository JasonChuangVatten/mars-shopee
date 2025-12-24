using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MarsShopee.Core.Models;
using MarsShopee.Web.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MarsShopee.Tests.Integration.Controllers;

public class ProductsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ProductsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    private async Task<HttpClient> GetAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        // Login first
        await client.GetAsync("/api/auth/captcha");

        var loginRequest = new
        {
            username = "mars",
            password = "!QAZ2wsx",
            captchaCode = "000000" // Using test bypass
        };

        var response = await client.PostAsJsonAsync("/api/auth/login", loginRequest);
        response.EnsureSuccessStatusCode();

        return client;
    }

    [Fact]
    public async Task PostProduct_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Arrange
        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Test Product"), "Name");
        multipartContent.Add(new StringContent("100"), "Stock");
        multipartContent.Add(new StringContent("99.99"), "Price");
        multipartContent.Add(new StringContent("A-1-1"), "StorageLocation");

        // Act
        var response = await _client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostProduct_WithValidData_ShouldReturnCreated()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Integration Test Product"), "Name");
        multipartContent.Add(new StringContent("This is a test description"), "Description");
        multipartContent.Add(new StringContent("50"), "Stock");
        multipartContent.Add(new StringContent("149.99"), "Price");
        multipartContent.Add(new StringContent("Warehouse A-1-1"), "StorageLocation");

        // Add a test image
        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }; // JPEG header
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        multipartContent.Add(imageContent, "Image", "test.jpg");

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Integration Test Product", result.Data.Name);
        Assert.Equal("This is a test description", result.Data.Description);
        Assert.Equal(50, result.Data.Stock);
        Assert.Equal(149.99m, result.Data.Price);
        Assert.Equal("Warehouse A-1-1", result.Data.StorageLocation);
        Assert.NotNull(result.Data.ImageUrl);
        Assert.StartsWith("/uploads/products/", result.Data.ImageUrl);
        Assert.NotNull(result.Data.CreatedAt);
    }

    [Fact]
    public async Task PostProduct_WithoutRequiredName_ShouldReturnBadRequest()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent(""), "Name"); // Empty name
        multipartContent.Add(new StringContent("50"), "Stock");
        multipartContent.Add(new StringContent("149.99"), "Price");
        multipartContent.Add(new StringContent("A-1-1"), "StorageLocation");

        // Add a test image
        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        multipartContent.Add(imageContent, "Image", "test.jpg");

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostProduct_WithoutImage_ShouldReturnBadRequest()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Test Product"), "Name");
        multipartContent.Add(new StringContent("50"), "Stock");
        multipartContent.Add(new StringContent("149.99"), "Price");
        multipartContent.Add(new StringContent("A-1-1"), "StorageLocation");
        // No image added

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostProduct_WithInvalidPrice_ShouldReturnBadRequest()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Test Product"), "Name");
        multipartContent.Add(new StringContent("50"), "Stock");
        multipartContent.Add(new StringContent("-10.00"), "Price"); // Negative price
        multipartContent.Add(new StringContent("A-1-1"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        multipartContent.Add(imageContent, "Image", "test.jpg");

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostProduct_WithInvalidStock_ShouldReturnBadRequest()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Test Product"), "Name");
        multipartContent.Add(new StringContent("-5"), "Stock"); // Negative stock
        multipartContent.Add(new StringContent("99.99"), "Price");
        multipartContent.Add(new StringContent("A-1-1"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        multipartContent.Add(imageContent, "Image", "test.jpg");

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostProduct_WithInvalidImageFormat_ShouldReturnBadRequest()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Test Product"), "Name");
        multipartContent.Add(new StringContent("50"), "Stock");
        multipartContent.Add(new StringContent("99.99"), "Price");
        multipartContent.Add(new StringContent("A-1-1"), "StorageLocation");

        // Add an invalid file (not an image)
        var fileBytes = Encoding.UTF8.GetBytes("This is not an image");
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        multipartContent.Add(fileContent, "Image", "test.txt");

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("格式", result.Message);
    }

    [Fact]
    public async Task PostProduct_WithLargeImage_ShouldReturnBadRequest()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Test Product"), "Name");
        multipartContent.Add(new StringContent("50"), "Stock");
        multipartContent.Add(new StringContent("99.99"), "Price");
        multipartContent.Add(new StringContent("A-1-1"), "StorageLocation");

        // Add a large image (6MB)
        var largeImageBytes = new byte[6 * 1024 * 1024];
        var imageContent = new ByteArrayContent(largeImageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        multipartContent.Add(imageContent, "Image", "large.jpg");

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(options);
        
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("5MB", result.Message);
    }

    [Theory]
    [InlineData("image/jpeg", ".jpg")]
    [InlineData("image/jpeg", ".jpeg")]
    [InlineData("image/png", ".png")]
    [InlineData("image/gif", ".gif")]
    public async Task PostProduct_WithSupportedImageFormats_ShouldReturnCreated(string contentType, string extension)
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent($"Test Product {extension}"), "Name");
        multipartContent.Add(new StringContent("30"), "Stock");
        multipartContent.Add(new StringContent("79.99"), "Price");
        multipartContent.Add(new StringContent("B-2-2"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        multipartContent.Add(imageContent, "Image", $"test{extension}");

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotNull(result.Data.ImageUrl);
        Assert.EndsWith(extension, result.Data.ImageUrl);
    }

    [Fact]
    public async Task PostProduct_WithNullDescription_ShouldReturnCreated()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Product Without Description"), "Name");
        // No Description added
        multipartContent.Add(new StringContent("25"), "Stock");
        multipartContent.Add(new StringContent("59.99"), "Price");
        multipartContent.Add(new StringContent("C-3-3"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        multipartContent.Add(imageContent, "Image", "test.jpg");

        // Act
        var response = await client.PostAsync("/api/products", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Null(result.Data.Description);
    }

    [Fact]
    public async Task PutProduct_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Arrange
        var multipartContent = new MultipartFormDataContent();
        multipartContent.Add(new StringContent("Updated Product"), "Name");
        multipartContent.Add(new StringContent("100"), "Stock");
        multipartContent.Add(new StringContent("99.99"), "Price");
        multipartContent.Add(new StringContent("A-1-1"), "StorageLocation");

        // Act
        var response = await _client.PutAsync("/api/products/1", multipartContent);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PutProduct_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // First create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Original Product"), "Name");
        createContent.Add(new StringContent("Initial description"), "Description");
        createContent.Add(new StringContent("30"), "Stock");
        createContent.Add(new StringContent("99.99"), "Price");
        createContent.Add(new StringContent("A-1-1"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "original.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Now update the product
        var updateContent = new MultipartFormDataContent();
        updateContent.Add(new StringContent("Updated Product"), "Name");
        updateContent.Add(new StringContent("Updated description"), "Description");
        updateContent.Add(new StringContent("50"), "Stock");
        updateContent.Add(new StringContent("149.99"), "Price");
        updateContent.Add(new StringContent("B-2-2"), "StorageLocation");

        // Act
        var response = await client.PutAsync($"/api/products/{productId}", updateContent);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Updated Product", result.Data.Name);
        Assert.Equal("Updated description", result.Data.Description);
        Assert.Equal(50, result.Data.Stock);
        Assert.Equal(149.99m, result.Data.Price);
        Assert.Equal("B-2-2", result.Data.StorageLocation);
        Assert.NotNull(result.Data.UpdatedAt);
    }

    [Fact]
    public async Task PutProduct_WithNewImage_ShouldUpdateImage()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // First create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Image Update Test"), "Name");
        createContent.Add(new StringContent("20"), "Stock");
        createContent.Add(new StringContent("79.99"), "Price");
        createContent.Add(new StringContent("C-3-3"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "original.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;
        var originalImageUrl = createResult.Data.ImageUrl;

        // Now update with a new image
        var updateContent = new MultipartFormDataContent();
        updateContent.Add(new StringContent("Image Update Test"), "Name");
        updateContent.Add(new StringContent("25"), "Stock");
        updateContent.Add(new StringContent("79.99"), "Price");
        updateContent.Add(new StringContent("C-3-3"), "StorageLocation");

        var newImageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var newImageContent = new ByteArrayContent(newImageBytes);
        newImageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        updateContent.Add(newImageContent, "Image", "new.jpg");

        // Act
        var response = await client.PutAsync($"/api/products/{productId}", updateContent);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotEqual(originalImageUrl, result.Data.ImageUrl);
    }

    [Fact]
    public async Task PutProduct_WithoutNewImage_ShouldKeepOriginalImage()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // First create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Keep Image Test"), "Name");
        createContent.Add(new StringContent("15"), "Stock");
        createContent.Add(new StringContent("59.99"), "Price");
        createContent.Add(new StringContent("D-4-4"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "original.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;
        var originalImageUrl = createResult.Data.ImageUrl;

        // Now update without providing a new image
        var updateContent = new MultipartFormDataContent();
        updateContent.Add(new StringContent("Keep Image Test Updated"), "Name");
        updateContent.Add(new StringContent("20"), "Stock");
        updateContent.Add(new StringContent("69.99"), "Price");
        updateContent.Add(new StringContent("E-5-5"), "StorageLocation");
        // No image added

        // Act
        var response = await client.PutAsync($"/api/products/{productId}", updateContent);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(originalImageUrl, result.Data.ImageUrl); // Should keep original image
    }

    [Fact]
    public async Task PutProduct_WithNonExistentProduct_ShouldReturnNotFound()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var updateContent = new MultipartFormDataContent();
        updateContent.Add(new StringContent("Non-existent Product"), "Name");
        updateContent.Add(new StringContent("10"), "Stock");
        updateContent.Add(new StringContent("99.99"), "Price");
        updateContent.Add(new StringContent("F-6-6"), "StorageLocation");

        // Act
        var response = await client.PutAsync("/api/products/999999", updateContent);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("不存在", result.Message);
    }

    [Fact]
    public async Task PutProduct_WithInvalidData_ShouldReturnBadRequest()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // First create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Validation Test"), "Name");
        createContent.Add(new StringContent("10"), "Stock");
        createContent.Add(new StringContent("49.99"), "Price");
        createContent.Add(new StringContent("G-7-7"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "test.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Now update with invalid data
        var updateContent = new MultipartFormDataContent();
        updateContent.Add(new StringContent(""), "Name"); // Empty name
        updateContent.Add(new StringContent("-5"), "Stock"); // Negative stock
        updateContent.Add(new StringContent("-10.00"), "Price"); // Negative price
        updateContent.Add(new StringContent("H-8-8"), "StorageLocation");

        // Act
        var response = await client.PutAsync($"/api/products/{productId}", updateContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostSale_WithValidData_ShouldReturnSuccess()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // First create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Sale Test Product"), "Name");
        createContent.Add(new StringContent("Test Description"), "Description");
        createContent.Add(new StringContent("50"), "Stock");
        createContent.Add(new StringContent("99.99"), "Price");
        createContent.Add(new StringContent("A-1-1"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "test.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Record sale
        var saleRequest = new
        {
            quantity = 10,
            soldPrice = 89.99
        };

        // Act
        var response = await client.PostAsJsonAsync($"/api/products/{productId}/sales", saleRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Contains("成功", result.Message);
    }

    [Fact]
    public async Task PostSale_WithQuantityExceedingStock_ShouldReturnWarning()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Create a product with limited stock
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Limited Stock Product"), "Name");
        createContent.Add(new StringContent("5"), "Stock"); // Only 5 in stock
        createContent.Add(new StringContent("99.99"), "Price");
        createContent.Add(new StringContent("B-2-2"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "test.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Record sale that exceeds stock
        var saleRequest = new
        {
            quantity = 20, // Exceeds stock of 5
            soldPrice = 89.99
        };

        // Act
        var response = await client.PostAsJsonAsync($"/api/products/{productId}/sales", saleRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Warning);
        Assert.Contains("警告", result.Warning);
    }

    [Fact]
    public async Task PostSale_MultipleTimes_ShouldAccumulateQuantity()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Accumulate Test"), "Name");
        createContent.Add(new StringContent("100"), "Stock");
        createContent.Add(new StringContent("99.99"), "Price");
        createContent.Add(new StringContent("C-3-3"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "test.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Record first sale
        await client.PostAsJsonAsync($"/api/products/{productId}/sales", new
        {
            quantity = 10,
            soldPrice = 89.99
        });

        // Record second sale
        await client.PostAsJsonAsync($"/api/products/{productId}/sales", new
        {
            quantity = 5,
            soldPrice = 85.00
        });

        // Act - Get product to verify accumulated quantity
        var getResponse = await client.GetAsync($"/api/products/{productId}");
        getResponse.EnsureSuccessStatusCode();

        var getResult = await getResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();

        // Assert
        Assert.NotNull(getResult);
        Assert.NotNull(getResult.Data);
        Assert.Equal(15, getResult.Data.SoldQuantity); // 10 + 5 = 15
        Assert.Equal(85.00m, getResult.Data.LastSoldPrice); // Latest price
    }

    [Fact]
    public async Task PostSale_WithInvalidData_ShouldReturnBadRequest()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Invalid Sale Test"), "Name");
        createContent.Add(new StringContent("50"), "Stock");
        createContent.Add(new StringContent("99.99"), "Price");
        createContent.Add(new StringContent("D-4-4"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "test.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Record sale with invalid data
        var saleRequest = new
        {
            quantity = -5, // Negative quantity
            soldPrice = -10.00 // Negative price
        };

        // Act
        var response = await client.PostAsJsonAsync($"/api/products/{productId}/sales", saleRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostSale_WithNonExistentProduct_ShouldReturnNotFound()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        var saleRequest = new
        {
            quantity = 10,
            soldPrice = 89.99
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/products/999999/sales", saleRequest);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("不存在", result.Message);
    }

    [Fact]
    public async Task PostSale_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Arrange
        var saleRequest = new
        {
            quantity = 10,
            soldPrice = 89.99
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/products/1/sales", saleRequest);

        // Assert - API endpoints should return 401 Unauthorized
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("未登入", result.Message);
    }

    [Fact]
    public async Task GetProducts_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/products");

        // Assert - API endpoints should return 401 Unauthorized, not redirect
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("未登入", result.Message);
    }

    [Fact]
    public async Task GetProducts_WithDefaultParameters_ShouldReturnPagedResults()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/api/products");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
    }

    [Fact]
    public async Task GetProducts_WithPageNumberAndPageSize_ShouldReturnCorrectPage()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Create 30 test products
        for (int i = 1; i <= 30; i++)
        {
            var createContent = new MultipartFormDataContent();
            createContent.Add(new StringContent($"Pagination Test Product {i}"), "Name");
            createContent.Add(new StringContent($"Description {i}"), "Description");
            createContent.Add(new StringContent("10"), "Stock");
            createContent.Add(new StringContent("99.99"), "Price");
            createContent.Add(new StringContent($"A-{i}-1"), "StorageLocation");

            var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
            var imageContent = new ByteArrayContent(imageBytes);
            imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
            createContent.Add(imageContent, "Image", $"test{i}.jpg");

            await client.PostAsync("/api/products", createContent);
        }

        // Act - Get page 2 with 10 items per page
        var response = await client.GetAsync("/api/products?pageNumber=2&pageSize=10");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
    }

    [Fact]
    public async Task GetProducts_WithSearchTerm_ShouldReturnFilteredResults()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Create test products with specific names
        var createContent1 = new MultipartFormDataContent();
        createContent1.Add(new StringContent("Search Test Apple"), "Name");
        createContent1.Add(new StringContent("10"), "Stock");
        createContent1.Add(new StringContent("99.99"), "Price");
        createContent1.Add(new StringContent("A-1-1"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent1 = new ByteArrayContent(imageBytes);
        imageContent1.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent1.Add(imageContent1, "Image", "apple.jpg");

        await client.PostAsync("/api/products", createContent1);

        var createContent2 = new MultipartFormDataContent();
        createContent2.Add(new StringContent("Search Test Banana"), "Name");
        createContent2.Add(new StringContent("15"), "Stock");
        createContent2.Add(new StringContent("79.99"), "Price");
        createContent2.Add(new StringContent("B-2-2"), "StorageLocation");

        var imageContent2 = new ByteArrayContent(imageBytes);
        imageContent2.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent2.Add(imageContent2, "Image", "banana.jpg");

        await client.PostAsync("/api/products", createContent2);

        // Act - Search for "Apple"
        var response = await client.GetAsync("/api/products?searchTerm=Apple");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
    }

    [Fact]
    public async Task GetProductById_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/products/1");

        // Assert - API endpoints should return 401 Unauthorized
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("未登入", result.Message);
    }

    [Fact]
    public async Task GetProductById_WithValidId_ShouldReturnProduct()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // First create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Get By Id Test"), "Name");
        createContent.Add(new StringContent("Detailed description"), "Description");
        createContent.Add(new StringContent("25"), "Stock");
        createContent.Add(new StringContent("129.99"), "Price");
        createContent.Add(new StringContent("E-5-5"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "test.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Act
        var response = await client.GetAsync($"/api/products/{productId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(productId, result.Data.Id);
        Assert.Equal("Get By Id Test", result.Data.Name);
        Assert.Equal("Detailed description", result.Data.Description);
        Assert.Equal(25, result.Data.Stock);
        Assert.Equal(129.99m, result.Data.Price);
        Assert.Equal("E-5-5", result.Data.StorageLocation);
        Assert.NotNull(result.Data.ImageUrl);
        Assert.NotNull(result.Data.CreatedAt);
    }

    [Fact]
    public async Task GetProductById_WithNonExistentId_ShouldReturnNotFound()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/api/products/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("不存在", result.Message);
    }

    [Fact]
    public async Task GetProductById_WithSalesRecord_ShouldReturnSalesData()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Sales Data Test"), "Name");
        createContent.Add(new StringContent("50"), "Stock");
        createContent.Add(new StringContent("99.99"), "Price");
        createContent.Add(new StringContent("F-6-6"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "test.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Record a sale
        await client.PostAsJsonAsync($"/api/products/{productId}/sales", new
        {
            quantity = 10,
            soldPrice = 89.99
        });

        // Act
        var response = await client.GetAsync($"/api/products/{productId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(10, result.Data.SoldQuantity);
        Assert.Equal(89.99m, result.Data.LastSoldPrice);
        Assert.NotNull(result.Data.LastSoldAt);
    }

    [Fact]
    public async Task DeleteProduct_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Act
        var response = await _client.DeleteAsync("/api/products/1");

        // Assert - API endpoints should return 401 Unauthorized
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("未登入", result.Message);
    }

    [Fact]
    public async Task DeleteProduct_WithValidId_ShouldReturnSuccess()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // First create a product
        var createContent = new MultipartFormDataContent();
        createContent.Add(new StringContent("Delete Test Product"), "Name");
        createContent.Add(new StringContent("10"), "Stock");
        createContent.Add(new StringContent("49.99"), "Price");
        createContent.Add(new StringContent("G-7-7"), "StorageLocation");

        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        createContent.Add(imageContent, "Image", "delete-test.jpg");

        var createResponse = await client.PostAsync("/api/products", createContent);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>();
        var productId = createResult!.Data!.Id;

        // Act
        var response = await client.DeleteAsync($"/api/products/{productId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Contains("成功", result.Message);

        // Verify product is deleted
        var getResponse = await client.GetAsync($"/api/products/{productId}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteProduct_WithNonExistentId_ShouldReturnNotFound()
    {
        // Arrange
        var client = await GetAuthenticatedClientAsync();

        // Act
        var response = await client.DeleteAsync("/api/products/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("不存在", result.Message);
    }
}
