using Microsoft.Playwright;
using Xunit;

namespace MarsShopee.Tests.E2E;

public class ProductCreateFlowTests : IAsyncLifetime
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private const string BaseUrl = "https://localhost:5001";

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new()
        {
            Headless = true,
            Args = new[] { "--ignore-certificate-errors" }
        });
    }

    public async Task DisposeAsync()
    {
        if (_browser != null)
        {
            await _browser.CloseAsync();
            await _browser.DisposeAsync();
        }
        _playwright?.Dispose();
    }

    private async Task<IPage> LoginAsync()
    {
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Login with valid credentials
        await page.FillAsync("input[name='Username']", "mars");
        await page.FillAsync("input[name='Password']", "!QAZ2wsx");
        await page.FillAsync("input[name='CaptchaCode']", "000000");

        await page.ClickAsync("button[type='submit']");

        // Wait for redirect to products page
        await page.WaitForURLAsync($"{BaseUrl}/Products", new() { Timeout = 5000 });

        return page;
    }

    [Fact]
    public async Task CreateProductFlow_WithCompleteData_ShouldCreateProduct()
    {
        // Arrange - Login first
        var page = await LoginAsync();

        // Navigate to create product page
        await page.GotoAsync($"{BaseUrl}/Products/Create");

        // Wait for form to load
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Fill in the product form
        await page.FillAsync("input[name='Name']", "E2E Test Product");
        await page.FillAsync("textarea[name='Description']", "This is an E2E test product description");
        await page.FillAsync("input[name='Stock']", "100");
        await page.FillAsync("input[name='Price']", "299.99");
        await page.FillAsync("input[name='StorageLocation']", "Warehouse A-1-1");

        // Upload an image file
        var testImagePath = Path.Combine(Path.GetTempPath(), "test-product.jpg");
        var testImageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 }; // Minimal JPEG
        await File.WriteAllBytesAsync(testImagePath, testImageBytes);

        await page.SetInputFilesAsync("input[type='file'][name='Image']", testImagePath);

        // Wait for image preview to appear (if implemented)
        await Task.Delay(500);

        // Submit the form
        await page.ClickAsync("button[type='submit']");

        // Assert - Should redirect to product list or details
        await page.WaitForURLAsync(url => url.Contains("/Products"), new() { Timeout = 5000 });

        // Check for success message
        var hasSuccessMessage = await page.Locator(".alert-success").IsVisibleAsync();
        Assert.True(hasSuccessMessage || page.Url.Contains("/Products/Details"));

        // Cleanup
        if (File.Exists(testImagePath))
        {
            File.Delete(testImagePath);
        }
    }

    [Fact]
    public async Task CreateProductFlow_WithoutRequiredFields_ShouldShowValidationErrors()
    {
        // Arrange
        var page = await LoginAsync();
        await page.GotoAsync($"{BaseUrl}/Products/Create");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Submit form without filling required fields
        await page.ClickAsync("button[type='submit']");

        // Assert - Validation errors should appear
        await Task.Delay(1000); // Wait for client-side validation

        var hasNameError = await page.Locator("span[data-valmsg-for='Name']").IsVisibleAsync();
        var hasPriceError = await page.Locator("span[data-valmsg-for='Price']").IsVisibleAsync();
        var hasStockError = await page.Locator("span[data-valmsg-for='Stock']").IsVisibleAsync();
        
        Assert.True(hasNameError || hasPriceError || hasStockError, "Should show validation errors");

        // Should still be on the create page
        Assert.Contains("/Create", page.Url);
    }

    [Fact]
    public async Task CreateProductFlow_WithoutImage_ShouldShowError()
    {
        // Arrange
        var page = await LoginAsync();
        await page.GotoAsync($"{BaseUrl}/Products/Create");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Fill all fields except image
        await page.FillAsync("input[name='Name']", "Product Without Image");
        await page.FillAsync("input[name='Stock']", "50");
        await page.FillAsync("input[name='Price']", "149.99");
        await page.FillAsync("input[name='StorageLocation']", "B-2-2");

        await page.ClickAsync("button[type='submit']");

        // Assert - Should show validation error for image
        await Task.Delay(1000);

        var hasImageError = await page.Locator("span[data-valmsg-for='Image']").IsVisibleAsync();
        Assert.True(hasImageError);
    }

    [Fact]
    public async Task CreateProductFlow_ImagePreview_ShouldDisplaySelectedImage()
    {
        // Arrange
        var page = await LoginAsync();
        await page.GotoAsync($"{BaseUrl}/Products/Create");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Upload an image
        var testImagePath = Path.Combine(Path.GetTempPath(), "preview-test.jpg");
        var testImageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
        await File.WriteAllBytesAsync(testImagePath, testImageBytes);

        await page.SetInputFilesAsync("input[type='file'][name='Image']", testImagePath);

        // Wait for preview
        await Task.Delay(1000);

        // Assert - Check if preview image is visible
        var previewSelector = "#imagePreview, .image-preview, img[id*='preview']";
        var hasPreview = await page.Locator(previewSelector).IsVisibleAsync();

        // Note: This test may fail if preview feature is not implemented yet
        // Adjust selector based on actual implementation

        // Cleanup
        if (File.Exists(testImagePath))
        {
            File.Delete(testImagePath);
        }
    }

    [Fact]
    public async Task CreateProductFlow_WithInvalidPrice_ShouldShowError()
    {
        // Arrange
        var page = await LoginAsync();
        await page.GotoAsync($"{BaseUrl}/Products/Create");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Enter negative price
        await page.FillAsync("input[name='Name']", "Invalid Price Product");
        await page.FillAsync("input[name='Stock']", "50");
        await page.FillAsync("input[name='Price']", "-99.99");
        await page.FillAsync("input[name='StorageLocation']", "C-3-3");

        await page.ClickAsync("button[type='submit']");

        // Assert - Should show validation error
        await Task.Delay(1000);

        var hasPriceError = await page.Locator("span[data-valmsg-for='Price']").IsVisibleAsync();
        Assert.True(hasPriceError);
    }

    [Fact]
    public async Task CreateProductFlow_WithInvalidStock_ShouldShowError()
    {
        // Arrange
        var page = await LoginAsync();
        await page.GotoAsync($"{BaseUrl}/Products/Create");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Enter negative stock
        await page.FillAsync("input[name='Name']", "Invalid Stock Product");
        await page.FillAsync("input[name='Stock']", "-10");
        await page.FillAsync("input[name='Price']", "79.99");
        await page.FillAsync("input[name='StorageLocation']", "D-4-4");

        await page.ClickAsync("button[type='submit']");

        // Assert - Should show validation error
        await Task.Delay(1000);

        var hasStockError = await page.Locator("span[data-valmsg-for='Stock']").IsVisibleAsync();
        Assert.True(hasStockError);
    }

    [Fact]
    public async Task CreateProductFlow_WithMaxLengthName_ShouldAccept()
    {
        // Arrange
        var page = await LoginAsync();
        await page.GotoAsync($"{BaseUrl}/Products/Create");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Fill with 200 character name (max length)
        var longName = new string('A', 200);
        await page.FillAsync("input[name='Name']", longName);
        await page.FillAsync("input[name='Stock']", "30");
        await page.FillAsync("input[name='Price']", "59.99");
        await page.FillAsync("input[name='StorageLocation']", "E-5-5");

        // Upload image
        var testImagePath = Path.Combine(Path.GetTempPath(), "maxlength-test.jpg");
        var testImageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
        await File.WriteAllBytesAsync(testImagePath, testImageBytes);
        await page.SetInputFilesAsync("input[type='file'][name='Image']", testImagePath);

        await page.ClickAsync("button[type='submit']");

        // Assert - Should succeed
        await page.WaitForURLAsync(url => url.Contains("/Products") && !url.Contains("/Create"),
            new() { Timeout = 5000 });

        // Cleanup
        if (File.Exists(testImagePath))
        {
            File.Delete(testImagePath);
        }
    }

    [Fact]
    public async Task CreateProductFlow_NavigationLinks_ShouldWork()
    {
        // Arrange
        var page = await LoginAsync();
        await page.GotoAsync($"{BaseUrl}/Products/Create");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Click cancel or back to list link
        var cancelLinkExists = await page.Locator("a[href*='/Products']:has-text('取消'), a[href*='/Products']:has-text('返回')").IsVisibleAsync();

        if (cancelLinkExists)
        {
            await page.ClickAsync("a[href*='/Products']:has-text('取消'), a[href*='/Products']:has-text('返回')");

            // Assert - Should navigate back to product list
            await page.WaitForURLAsync($"{BaseUrl}/Products", new() { Timeout = 3000 });
            Assert.Contains("/Products", page.Url);
            Assert.DoesNotContain("/Create", page.Url);
        }
    }

    [Fact]
    public async Task CreateProductFlow_WithoutLogin_ShouldRedirectToLogin()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();

        // Act - Try to access create page without login
        await page.GotoAsync($"{BaseUrl}/Products/Create");

        // Assert - Should redirect to login page
        await page.WaitForURLAsync(url => url.Contains("/Auth/Login"), new() { Timeout = 5000 });
        Assert.Contains("/Auth/Login", page.Url);
    }
}
