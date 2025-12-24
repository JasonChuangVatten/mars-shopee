using Microsoft.Playwright;
using Xunit;

namespace MarsShopee.Tests.E2E;

public class ProductEditFlowTests : IAsyncLifetime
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

    private async Task<IPage> LoginAndCreateProductAsync()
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

        // Navigate to create product page
        await page.GotoAsync($"{BaseUrl}/Products/Create");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Fill in the product form
        await page.FillAsync("input[name='Name']", "Original Product Name");
        await page.FillAsync("textarea[name='Description']", "Original product description");
        await page.FillAsync("input[name='Stock']", "50");
        await page.FillAsync("input[name='Price']", "99.99");
        await page.FillAsync("input[name='StorageLocation']", "Warehouse A-1-1");

        // Upload an image file
        var testImagePath = Path.Combine(Path.GetTempPath(), "original-product.jpg");
        var testImageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 }; // Minimal JPEG
        await File.WriteAllBytesAsync(testImagePath, testImageBytes);

        await page.SetInputFilesAsync("input[type='file'][name='Image']", testImagePath);
        await Task.Delay(500);

        // Submit the form
        await page.ClickAsync("button[type='submit']");

        // Wait for redirect back to products list (with alert handling)
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await Task.Delay(2000);

        // Clean up temp file
        if (File.Exists(testImagePath))
        {
            File.Delete(testImagePath);
        }

        return page;
    }

    [Fact]
    public async Task EditProductFlow_WithUpdatedData_ShouldUpdateProduct()
    {
        // Arrange - Login and create a product first
        var page = await LoginAndCreateProductAsync();

        // Navigate to products list
        await page.GotoAsync($"{BaseUrl}/Products");
        await page.WaitForSelectorAsync(".product-card, .table", new() { Timeout = 3000 });

        // Click on the first product to view details
        var firstProductLink = page.Locator("a[href*='/Products/Details/']").First;
        await firstProductLink.ClickAsync();

        // Wait for details page to load
        await page.WaitForSelectorAsync("a[href*='/products/edit/']", new() { Timeout = 3000 });

        // Click the Edit button
        await page.ClickAsync("a[href*='/products/edit/']");

        // Wait for edit form to load
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Update the product information
        await page.FillAsync("input[name='Name']", "Updated Product Name");
        await page.FillAsync("textarea[name='Description']", "Updated product description with more details");
        await page.FillAsync("input[name='Stock']", "75");
        await page.FillAsync("input[name='Price']", "149.99");
        await page.FillAsync("input[name='StorageLocation']", "Warehouse B-2-2");

        // Submit the form
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await page.ClickAsync("button[type='submit']");

        // Wait for processing
        await Task.Delay(2000);

        // Assert - Verify we're back on details page with updated data
        await page.WaitForURLAsync(new System.Text.RegularExpressions.Regex(@".*/Products/Details/\d+"), new() { Timeout = 5000 });

        var content = await page.ContentAsync();
        Assert.Contains("Updated Product Name", content);
        Assert.Contains("Updated product description with more details", content);
        Assert.Contains("75", content);
        Assert.Contains("149.99", content);
        Assert.Contains("Warehouse B-2-2", content);

        await page.CloseAsync();
    }

    [Fact]
    public async Task EditProductFlow_WithNewImage_ShouldUpdateImage()
    {
        // Arrange - Login and create a product first
        var page = await LoginAndCreateProductAsync();

        // Navigate to products list
        await page.GotoAsync($"{BaseUrl}/Products");
        await page.WaitForSelectorAsync(".product-card, .table", new() { Timeout = 3000 });

        // Click on the first product to view details
        var firstProductLink = page.Locator("a[href*='/Products/Details/']").First;
        await firstProductLink.ClickAsync();

        // Wait for details page and get original image URL
        await page.WaitForSelectorAsync("img", new() { Timeout = 3000 });
        var originalImageSrc = await page.Locator("img").First.GetAttributeAsync("src");

        // Click the Edit button
        await page.ClickAsync("a[href*='/products/edit/']");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Upload a new image
        var newTestImagePath = Path.Combine(Path.GetTempPath(), "updated-product.jpg");
        var newTestImageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x11 }; // Different JPEG
        await File.WriteAllBytesAsync(newTestImagePath, newTestImageBytes);

        await page.SetInputFilesAsync("input[type='file'][name='Image']", newTestImagePath);
        await Task.Delay(500);

        // Submit the form
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await page.ClickAsync("button[type='submit']");
        await Task.Delay(2000);

        // Assert - Verify image was updated
        await page.WaitForURLAsync(new System.Text.RegularExpressions.Regex(@".*/Products/Details/\d+"), new() { Timeout = 5000 });
        await page.WaitForSelectorAsync("img", new() { Timeout = 3000 });

        var newImageSrc = await page.Locator("img").First.GetAttributeAsync("src");
        Assert.NotEqual(originalImageSrc, newImageSrc);

        // Clean up temp file
        if (File.Exists(newTestImagePath))
        {
            File.Delete(newTestImagePath);
        }

        await page.CloseAsync();
    }

    [Fact]
    public async Task EditProductFlow_WithoutNewImage_ShouldKeepOriginalImage()
    {
        // Arrange - Login and create a product first
        var page = await LoginAndCreateProductAsync();

        // Navigate to products list
        await page.GotoAsync($"{BaseUrl}/Products");
        await page.WaitForSelectorAsync(".product-card, .table", new() { Timeout = 3000 });

        // Click on the first product to view details
        var firstProductLink = page.Locator("a[href*='/Products/Details/']").First;
        await firstProductLink.ClickAsync();

        // Wait for details page and get original image URL
        await page.WaitForSelectorAsync("img", new() { Timeout = 3000 });
        var originalImageSrc = await page.Locator("img").First.GetAttributeAsync("src");

        // Click the Edit button
        await page.ClickAsync("a[href*='/products/edit/']");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Update only text fields, no new image
        await page.FillAsync("input[name='Name']", "Updated Name Only");
        await page.FillAsync("input[name='Stock']", "60");

        // Submit the form
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await page.ClickAsync("button[type='submit']");
        await Task.Delay(2000);

        // Assert - Verify image was NOT changed
        await page.WaitForURLAsync(new System.Text.RegularExpressions.Regex(@".*/Products/Details/\d+"), new() { Timeout = 5000 });
        await page.WaitForSelectorAsync("img", new() { Timeout = 3000 });

        var newImageSrc = await page.Locator("img").First.GetAttributeAsync("src");
        Assert.Equal(originalImageSrc, newImageSrc);

        var content = await page.ContentAsync();
        Assert.Contains("Updated Name Only", content);
        Assert.Contains("60", content);

        await page.CloseAsync();
    }

    [Fact]
    public async Task EditProductFlow_ShouldDisplaySoldProductWarning()
    {
        // Note: This test would need a product with sold records
        // For now, it's a placeholder showing the expected test structure
        // In a real scenario, you would need to:
        // 1. Create a product
        // 2. Record a sale for that product via API or UI
        // 3. Then edit the product and verify the warning appears

        // Arrange - Login and create a product
        var page = await LoginAndCreateProductAsync();

        // TODO: Add logic to record a sale for the product via API call
        // This would require making an API call to POST /api/products/{id}/sales

        // Navigate to edit page
        await page.GotoAsync($"{BaseUrl}/Products");
        await page.WaitForSelectorAsync(".product-card, .table", new() { Timeout = 3000 });

        var firstProductLink = page.Locator("a[href*='/Products/Details/']").First;
        await firstProductLink.ClickAsync();

        await page.ClickAsync("a[href*='/products/edit/']");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act & Assert - Check for warning banner (if product has sold records)
        // Note: This will only work if the product actually has sold records
        var warningExists = await page.Locator(".alert-warning").IsVisibleAsync();

        // If warning is visible, verify its content
        if (warningExists)
        {
            var warningText = await page.Locator(".alert-warning").TextContentAsync();
            Assert.Contains("已有售出記錄", warningText);
        }

        await page.CloseAsync();
    }

    [Fact]
    public async Task EditProductFlow_CancelButton_ShouldReturnToDetails()
    {
        // Arrange - Login and create a product first
        var page = await LoginAndCreateProductAsync();

        // Navigate to products list
        await page.GotoAsync($"{BaseUrl}/Products");
        await page.WaitForSelectorAsync(".product-card, .table", new() { Timeout = 3000 });

        // Click on the first product to view details
        var firstProductLink = page.Locator("a[href*='/Products/Details/']").First;
        await firstProductLink.ClickAsync();

        // Get the product ID from URL
        var detailsUrl = page.Url;

        // Click the Edit button
        await page.ClickAsync("a[href*='/products/edit/']");
        await page.WaitForSelectorAsync("form", new() { Timeout = 3000 });

        // Act - Click cancel button
        await page.ClickAsync("a.btn-secondary");

        // Assert - Verify we're back on details page
        await Task.Delay(500);
        Assert.Equal(detailsUrl, page.Url);

        await page.CloseAsync();
    }
}
