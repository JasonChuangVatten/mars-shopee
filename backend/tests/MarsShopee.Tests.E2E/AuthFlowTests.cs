using Microsoft.Playwright;
using Xunit;

namespace MarsShopee.Tests.E2E;

public class AuthFlowTests : IAsyncLifetime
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

    [Fact]
    public async Task LoginFlow_WithValidCredentials_ShouldRedirectToProducts()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Act - Fill in login form
        await page.FillAsync("input[name='Username']", "mars");
        await page.FillAsync("input[name='Password']", "!QAZ2wsx");

        // Note: In real E2E tests, you would need OCR or disable captcha validation
        // For now, we'll just fill a mock value
        await page.FillAsync("input[name='CaptchaCode']", "000000");

        await page.ClickAsync("button[type='submit']");

        // Assert - Wait for redirect
        await page.WaitForURLAsync($"{BaseUrl}/Products", new() { Timeout = 5000 });

        Assert.Contains("/Products", page.Url);
    }

    [Fact]
    public async Task LoginFlow_WithInvalidCredentials_ShouldShowError()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Act - Fill in with invalid credentials
        await page.FillAsync("input[name='Username']", "invalid");
        await page.FillAsync("input[name='Password']", "wrongpassword");
        await page.FillAsync("input[name='CaptchaCode']", "123456");

        await page.ClickAsync("button[type='submit']");

        // Assert - Check for error message
        await page.WaitForSelectorAsync(".alert-danger", new() { Timeout = 3000 });

        var errorMessage = await page.TextContentAsync(".alert-danger");
        Assert.NotNull(errorMessage);
        Assert.NotEmpty(errorMessage);
    }

    [Fact]
    public async Task LoginFlow_CaptchaRefresh_ShouldLoadNewImage()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Act - Get initial captcha src
        var initialSrc = await page.GetAttributeAsync("#captchaImage", "src");

        // Click to refresh
        await page.ClickAsync("#captchaImage");
        await page.WaitForTimeoutAsync(500);

        var newSrc = await page.GetAttributeAsync("#captchaImage", "src");

        // Assert - Image src should change
        Assert.NotNull(initialSrc);
        Assert.NotNull(newSrc);
        Assert.NotEqual(initialSrc, newSrc);
    }

    [Fact]
    public async Task LoginFlow_EmptyForm_ShouldShowValidationErrors()
    {
        // Arrange
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        // Act - Submit empty form
        await page.ClickAsync("button[type='submit']");

        // Assert - Check for validation messages
        await page.WaitForSelectorAsync(".text-danger", new() { Timeout = 3000 });

        var validationErrors = await page.QuerySelectorAllAsync(".text-danger");
        Assert.True(validationErrors.Count > 0);
    }

    [Fact]
    public async Task LogoutFlow_ShouldClearSessionAndRedirectToLogin()
    {
        // Arrange - First login
        var page = await _browser!.NewPageAsync();
        await page.GotoAsync($"{BaseUrl}/Auth/Login");

        await page.FillAsync("input[name='Username']", "mars");
        await page.FillAsync("input[name='Password']", "!QAZ2wsx");
        await page.FillAsync("input[name='CaptchaCode']", "123456");
        await page.ClickAsync("button[type='submit']");

        await page.WaitForURLAsync($"{BaseUrl}/Products");

        // Act - Logout
        await page.ClickAsync("text=登出");

        // Assert - Should redirect to login
        await page.WaitForURLAsync($"{BaseUrl}/Auth/Login");
        Assert.Contains("/Auth/Login", page.Url);
    }
}
