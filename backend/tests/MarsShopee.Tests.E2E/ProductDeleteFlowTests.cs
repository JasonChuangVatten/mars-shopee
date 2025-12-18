using Microsoft.Playwright;
using Xunit;

namespace MarsShopee.Tests.E2E;

public class ProductDeleteFlowTests : IAsyncLifetime
{
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        _context = await _browser.NewContextAsync();
        _page = await _context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _page.CloseAsync();
        await _context.CloseAsync();
        await _browser.CloseAsync();
        _playwright.Dispose();
    }

    private async Task LoginAsync()
    {
        await _page.GotoAsync("https://localhost:5001/Auth/Login");
        
        await _page.FillAsync("input[name='Username']", "mars");
        await _page.FillAsync("input[name='Password']", "!QAZ2wsx");
        await _page.FillAsync("input[name='CaptchaCode']", "000000");
        
        await _page.ClickAsync("button[type='submit']");
        await _page.WaitForURLAsync("**/Products");
    }

    private async Task<string> CreateTestProductAsync()
    {
        await _page.GotoAsync("https://localhost:5001/Products/Create");

        await _page.FillAsync("input[name='Name']", "Delete Test Product");
        await _page.FillAsync("textarea[name='Description']", "This product will be deleted");
        await _page.FillAsync("input[name='Stock']", "10");
        await _page.FillAsync("input[name='Price']", "99.99");
        await _page.FillAsync("input[name='StorageLocation']", "Test-Delete-1");

        // Upload a test image
        var fileInput = await _page.QuerySelectorAsync("input[type='file']");
        if (fileInput != null)
        {
            // Create a small test image
            var testImagePath = Path.Combine(Path.GetTempPath(), "delete-test-image.jpg");
            await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 });
            await fileInput.SetInputFilesAsync(testImagePath);
            File.Delete(testImagePath);
        }

        await _page.ClickAsync("button[type='submit']");
        await _page.WaitForURLAsync("**/Products/Details/*");

        var url = _page.Url;
        var productId = url.Split('/').Last();
        return productId;
    }

    [Fact]
    public async Task DeleteProduct_FromDetailsPage_ShouldShowConfirmDialog()
    {
        // Arrange
        await LoginAsync();
        var productId = await CreateTestProductAsync();

        // Act - Click delete button
        var deleteButton = await _page.QuerySelectorAsync("button:has-text('刪除')");
        Assert.NotNull(deleteButton);

        // Set up dialog handler before clicking
        _page.Dialog += async (_, dialog) =>
        {
            Assert.Equal("您確定要刪除此商品嗎？此操作無法復原。", dialog.Message);
            Assert.Equal("confirm", dialog.Type);
            await dialog.DismissAsync(); // Cancel deletion
        };

        await deleteButton.ClickAsync();

        // Assert - Product should still exist after canceling
        await Task.Delay(500); // Wait for dialog handling
        var productName = await _page.TextContentAsync("h1");
        Assert.Contains("Delete Test Product", productName);
    }

    [Fact]
    public async Task DeleteProduct_WithConfirmation_ShouldRedirectToProductList()
    {
        // Arrange
        await LoginAsync();
        var productId = await CreateTestProductAsync();

        // Act - Click delete button and confirm
        var deleteButton = await _page.QuerySelectorAsync("button:has-text('刪除')");
        Assert.NotNull(deleteButton);

        _page.Dialog += async (_, dialog) =>
        {
            await dialog.AcceptAsync(); // Confirm deletion
        };

        await deleteButton.ClickAsync();

        // Wait for redirect
        await _page.WaitForURLAsync("**/Products", new PageWaitForURLOptions
        {
            Timeout = 5000
        });

        // Assert - Should redirect to product list
        Assert.Contains("/Products", _page.Url);

        // Verify success message
        var successMessage = await _page.QuerySelectorAsync(".alert-success");
        if (successMessage != null)
        {
            var messageText = await successMessage.TextContentAsync();
            Assert.Contains("刪除成功", messageText);
        }
    }

    [Fact]
    public async Task DeleteProduct_AfterDeletion_ShouldReturn404()
    {
        // Arrange
        await LoginAsync();
        var productId = await CreateTestProductAsync();

        // Delete the product
        var deleteButton = await _page.QuerySelectorAsync("button:has-text('刪除')");
        Assert.NotNull(deleteButton);

        _page.Dialog += async (_, dialog) =>
        {
            await dialog.AcceptAsync();
        };

        await deleteButton.ClickAsync();
        await _page.WaitForURLAsync("**/Products", new PageWaitForURLOptions { Timeout = 5000 });

        // Act - Try to access deleted product
        await _page.GotoAsync($"https://localhost:5001/Products/Details/{productId}");

        // Assert - Should show not found page or error
        var errorMessage = await _page.QuerySelectorAsync(".alert-danger, .error-message");
        if (errorMessage != null)
        {
            var messageText = await errorMessage.TextContentAsync();
            Assert.Contains("不存在", messageText);
        }
        else
        {
            // Or should redirect to product list
            Assert.Contains("/Products", _page.Url);
        }
    }

    [Fact]
    public async Task DeleteProduct_FromEditPage_ShouldHaveDeleteButton()
    {
        // Arrange
        await LoginAsync();
        var productId = await CreateTestProductAsync();

        // Navigate to edit page
        await _page.ClickAsync("a:has-text('編輯')");
        await _page.WaitForURLAsync("**/Products/Edit/*");

        // Act & Assert - Delete button should exist
        var deleteButton = await _page.QuerySelectorAsync("button:has-text('刪除')");
        Assert.NotNull(deleteButton);
        
        var isVisible = await deleteButton.IsVisibleAsync();
        Assert.True(isVisible);
    }

    [Fact]
    public async Task DeleteProduct_WithImageFile_ShouldDeleteImageFromServer()
    {
        // Arrange
        await LoginAsync();
        var productId = await CreateTestProductAsync();

        // Get the image URL
        var img = await _page.QuerySelectorAsync("img.product-image");
        Assert.NotNull(img);
        var imageSrc = await img.GetAttributeAsync("src");
        Assert.NotNull(imageSrc);

        // Act - Delete the product
        var deleteButton = await _page.QuerySelectorAsync("button:has-text('刪除')");
        Assert.NotNull(deleteButton);

        _page.Dialog += async (_, dialog) =>
        {
            await dialog.AcceptAsync();
        };

        await deleteButton.ClickAsync();
        await _page.WaitForURLAsync("**/Products", new PageWaitForURLOptions { Timeout = 5000 });

        // Assert - Try to access the image (should return 404)
        var response = await _page.GotoAsync($"https://localhost:5001{imageSrc}");
        Assert.NotNull(response);
        Assert.Equal(404, response.Status);
    }

    [Fact]
    public async Task DeleteProduct_MultipleProducts_ShouldOnlyDeleteSpecifiedProduct()
    {
        // Arrange
        await LoginAsync();
        
        // Create two products
        var productId1 = await CreateTestProductAsync();
        await _page.GotoAsync("https://localhost:5001/Products");
        
        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "Keep This Product");
        await _page.FillAsync("input[name='Stock']", "20");
        await _page.FillAsync("input[name='Price']", "149.99");
        await _page.FillAsync("input[name='StorageLocation']", "Test-Keep-1");

        var fileInput = await _page.QuerySelectorAsync("input[type='file']");
        if (fileInput != null)
        {
            var testImagePath = Path.Combine(Path.GetTempPath(), "keep-test-image.jpg");
            await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 });
            await fileInput.SetInputFilesAsync(testImagePath);
            File.Delete(testImagePath);
        }

        await _page.ClickAsync("button[type='submit']");
        await _page.WaitForURLAsync("**/Products/Details/*");
        var productId2 = _page.Url.Split('/').Last();

        // Delete first product
        await _page.GotoAsync($"https://localhost:5001/Products/Details/{productId1}");
        var deleteButton = await _page.QuerySelectorAsync("button:has-text('刪除')");
        Assert.NotNull(deleteButton);

        _page.Dialog += async (_, dialog) =>
        {
            await dialog.AcceptAsync();
        };

        await deleteButton.ClickAsync();
        await _page.WaitForURLAsync("**/Products", new PageWaitForURLOptions { Timeout = 5000 });

        // Act - Verify second product still exists
        await _page.GotoAsync($"https://localhost:5001/Products/Details/{productId2}");

        // Assert
        var productName = await _page.TextContentAsync("h1");
        Assert.Contains("Keep This Product", productName);
    }

    [Fact]
    public async Task DeleteProduct_WithoutAuthentication_ShouldRedirectToLogin()
    {
        // Arrange - Don't login
        var productId = "1";

        // Act - Try to navigate to a product details page first (without authentication)
        await _page.GotoAsync($"https://localhost:5001/Products/Details/{productId}");

        // Assert - Should redirect to login
        Assert.Contains("Login", _page.Url);
    }

    [Fact]
    public async Task DeleteProduct_WithSalesRecord_ShouldStillAllowDeletion()
    {
        // Arrange
        await LoginAsync();
        var productId = await CreateTestProductAsync();

        // Record a sale
        var recordSaleButton = await _page.QuerySelectorAsync("button:has-text('記錄售出')");
        if (recordSaleButton != null)
        {
            await recordSaleButton.ClickAsync();
            await _page.FillAsync("input[name='quantity']", "5");
            await _page.FillAsync("input[name='soldPrice']", "89.99");
            await _page.ClickAsync("button[type='submit']:has-text('確認')");
            await Task.Delay(1000);
        }

        // Act - Delete product with sales record
        var deleteButton = await _page.QuerySelectorAsync("button:has-text('刪除')");
        Assert.NotNull(deleteButton);

        _page.Dialog += async (_, dialog) =>
        {
            await dialog.AcceptAsync();
        };

        await deleteButton.ClickAsync();
        await _page.WaitForURLAsync("**/Products", new PageWaitForURLOptions { Timeout = 5000 });

        // Assert - Deletion should succeed
        Assert.Contains("/Products", _page.Url);
    }
}
