using Microsoft.Playwright;
using Xunit;

namespace MarsShopee.Tests.E2E;

public class ProductSaleFlowTests : IAsyncLifetime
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
        }
        _playwright?.Dispose();
    }

    [Fact]
    public async Task RecordSale_WithValidData_ShouldSucceed()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Login
        await page.FillAsync("#Username", "mars");
        await page.FillAsync("#Password", "!QAZ2wsx");
        await page.FillAsync("#CaptchaCode", "000000");
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync($"{BaseUrl}/Products");

        // Go to first product details
        await page.ClickAsync("a[href*='/products/details/']:first-child");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Click "記錄售出" button
        await page.ClickAsync("button[data-bs-target='#recordSaleModal']");
        await page.WaitForSelectorAsync("#recordSaleModal.show");

        // Fill sale form
        await page.FillAsync("#soldQuantity", "10");
        await page.FillAsync("#soldPrice", "89.99");

        // Submit sale
        await page.ClickAsync("#submitSaleBtn");

        // Wait for success (page reload)
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Verify sale record is displayed
        var soldQuantityText = await page.TextContentAsync("td:has-text('累計售出數量') + td");
        Assert.NotNull(soldQuantityText);
        Assert.Contains("10", soldQuantityText);

        await page.CloseAsync();
    }

    [Fact]
    public async Task RecordSale_WithQuantityExceedingStock_ShouldShowWarning()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Login
        await page.FillAsync("#Username", "mars");
        await page.FillAsync("#Password", "!QAZ2wsx");
        await page.FillAsync("#CaptchaCode", "000000");
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync($"{BaseUrl}/Products");

        // Create a product with limited stock first
        await page.ClickAsync("a[href='/Products/Create']");
        await page.FillAsync("#Name", "Limited Stock Test");
        await page.FillAsync("#Stock", "5");
        await page.FillAsync("#Price", "99.99");
        await page.FillAsync("#StorageLocation", "TEST-1-1");

        var imageInput = await page.QuerySelectorAsync("#Image");
        if (imageInput != null)
        {
            await imageInput.SetInputFilesAsync(new FilePayload
            {
                Name = "test.jpg",
                MimeType = "image/jpeg",
                Buffer = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }
            });
        }

        await page.ClickAsync("button[type='submit']");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Click "記錄售出" button
        await page.ClickAsync("button[data-bs-target='#recordSaleModal']");
        await page.WaitForSelectorAsync("#recordSaleModal.show");

        // Fill sale form with quantity exceeding stock
        await page.FillAsync("#soldQuantity", "20"); // Exceeds stock of 5
        await page.FillAsync("#soldPrice", "89.99");

        // Submit sale
        await page.ClickAsync("#submitSaleBtn");

        // Wait for warning message to appear
        await page.WaitForSelectorAsync("#saleWarning:visible", new() { Timeout = 5000 });

        // Verify warning is displayed
        var warningText = await page.TextContentAsync("#saleWarning");
        Assert.NotNull(warningText);
        Assert.Contains("警告", warningText);
        Assert.Contains("超過", warningText);

        await page.CloseAsync();
    }

    [Fact]
    public async Task RecordSale_MultipleTimes_ShouldAccumulateQuantity()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Login
        await page.FillAsync("#Username", "mars");
        await page.FillAsync("#Password", "!QAZ2wsx");
        await page.FillAsync("#CaptchaCode", "000000");
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync($"{BaseUrl}/Products");

        // Go to first product details
        await page.ClickAsync("a[href*='/products/details/']:first-child");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // First sale
        await page.ClickAsync("button[data-bs-target='#recordSaleModal']");
        await page.WaitForSelectorAsync("#recordSaleModal.show");
        await page.FillAsync("#soldQuantity", "5");
        await page.FillAsync("#soldPrice", "95.00");
        await page.ClickAsync("#submitSaleBtn");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Second sale
        await page.ClickAsync("button[data-bs-target='#recordSaleModal']");
        await page.WaitForSelectorAsync("#recordSaleModal.show");
        await page.FillAsync("#soldQuantity", "3");
        await page.FillAsync("#soldPrice", "92.00");
        await page.ClickAsync("#submitSaleBtn");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Verify accumulated quantity
        var soldQuantityText = await page.TextContentAsync("td:has-text('累計售出數量') + td");
        Assert.NotNull(soldQuantityText);
        Assert.Contains("8", soldQuantityText); // 5 + 3 = 8

        // Verify last sold price
        var lastPriceText = await page.TextContentAsync("td:has-text('最後售出價格') + td");
        Assert.NotNull(lastPriceText);
        Assert.Contains("92", lastPriceText); // Latest price

        await page.CloseAsync();
    }

    [Fact]
    public async Task RecordSale_WithInvalidData_ShouldShowValidationError()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Login
        await page.FillAsync("#Username", "mars");
        await page.FillAsync("#Password", "!QAZ2wsx");
        await page.FillAsync("#CaptchaCode", "000000");
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync($"{BaseUrl}/Products");

        // Go to first product details
        await page.ClickAsync("a[href*='/products/details/']:first-child");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Click "記錄售出" button
        await page.ClickAsync("button[data-bs-target='#recordSaleModal']");
        await page.WaitForSelectorAsync("#recordSaleModal.show");

        // Fill invalid data
        await page.FillAsync("#soldQuantity", "-5"); // Invalid: negative
        await page.FillAsync("#soldPrice", "0"); // Invalid: zero

        // Try to submit
        await page.ClickAsync("#submitSaleBtn");

        // Verify form validation feedback appears
        var isInvalid = await page.IsVisibleAsync("#soldQuantity:invalid");
        Assert.True(isInvalid);

        await page.CloseAsync();
    }

    [Fact]
    public async Task RecordSale_ModalCancel_ShouldCloseWithoutSaving()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Login
        await page.FillAsync("#Username", "mars");
        await page.FillAsync("#Password", "!QAZ2wsx");
        await page.FillAsync("#CaptchaCode", "000000");
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync($"{BaseUrl}/Products");

        // Go to first product details
        await page.ClickAsync("a[href*='/products/details/']:first-child");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Get current sold quantity (if any)
        var currentQuantityElement = await page.QuerySelectorAsync("td:has-text('累計售出數量') + td");
        var currentQuantity = currentQuantityElement != null
            ? await currentQuantityElement.TextContentAsync()
            : "尚未售出";

        // Click "記錄售出" button
        await page.ClickAsync("button[data-bs-target='#recordSaleModal']");
        await page.WaitForSelectorAsync("#recordSaleModal.show");

        // Fill form but cancel
        await page.FillAsync("#soldQuantity", "10");
        await page.FillAsync("#soldPrice", "89.99");
        await page.ClickAsync("button[data-bs-dismiss='modal']");

        // Wait for modal to close
        await page.WaitForSelectorAsync("#recordSaleModal:not(.show)");

        // Verify quantity hasn't changed
        var newQuantityElement = await page.QuerySelectorAsync("td:has-text('累計售出數量') + td");
        var newQuantity = newQuantityElement != null
            ? await newQuantityElement.TextContentAsync()
            : "尚未售出";

        Assert.Equal(currentQuantity, newQuantity);

        await page.CloseAsync();
    }
}
