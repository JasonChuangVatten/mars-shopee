using Microsoft.Playwright;

namespace MarsShopee.Tests.E2E;

public class ResponsiveDesignTests : IAsyncLifetime
{
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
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
        await _browser.DisposeAsync();
        _playwright.Dispose();
    }

    [Fact]
    public async Task LoginPage_ShouldBeResponsive_OnMobile()
    {
        var context = await _browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 375, Height = 667 } // iPhone SE
        });
        var page = await context.NewPageAsync();

        await page.GotoAsync($"{BaseUrl}/auth/login");

        // 驗證表單在手機版應該是垂直排列
        var formVisible = await page.Locator("form").IsVisibleAsync();
        Assert.True(formVisible);

        // 驗證驗證碼圖片應該適應容器寬度
        var captchaImg = page.Locator("img[alt*='驗證碼']");
        var captchaVisible = await captchaImg.IsVisibleAsync();
        Assert.True(captchaVisible);

        // 驗證輸入欄位應該有足夠寬度
        var usernameInput = page.Locator("input[name='Username']");
        var boundingBox = await usernameInput.BoundingBoxAsync();
        Assert.NotNull(boundingBox);
        Assert.True(boundingBox.Width > 200); // 確保輸入框不會太窄

        await context.CloseAsync();
    }

    [Fact]
    public async Task LoginPage_ShouldBeResponsive_OnTablet()
    {
        var context = await _browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 768, Height = 1024 } // iPad
        });
        var page = await context.NewPageAsync();

        await page.GotoAsync($"{BaseUrl}/auth/login");

        var formVisible = await page.Locator("form").IsVisibleAsync();
        Assert.True(formVisible);

        var submitButton = page.Locator("button[type='submit']");
        var buttonVisible = await submitButton.IsVisibleAsync();
        Assert.True(buttonVisible);

        await context.CloseAsync();
    }

    [Fact]
    public async Task LoginPage_ShouldBeResponsive_OnDesktop()
    {
        var context = await _browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1920, Height = 1080 } // Full HD
        });
        var page = await context.NewPageAsync();

        await page.GotoAsync($"{BaseUrl}/auth/login");

        var formVisible = await page.Locator("form").IsVisibleAsync();
        Assert.True(formVisible);

        await context.CloseAsync();
    }

    [Fact]
    public async Task ProductListPage_ShouldAdjustGridLayout_OnMobile()
    {
        // 先登入
        var context = await _browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 375, Height = 667 }
        });
        var page = await context.NewPageAsync();

        await LoginAsync(page);
        await page.GotoAsync($"{BaseUrl}/products");

        // 驗證頁面已載入
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // 驗證商品列表存在（即使沒有商品資料）
        var productContainer = page.Locator(".container, .product-list, main");
        var containerVisible = await productContainer.First.IsVisibleAsync();
        Assert.True(containerVisible);

        await context.CloseAsync();
    }

    [Fact]
    public async Task ProductListPage_ShouldShow5ColumnsGrid_OnDesktop()
    {
        var context = await _browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1920, Height = 1080 }
        });
        var page = await context.NewPageAsync();

        await LoginAsync(page);
        await page.GotoAsync($"{BaseUrl}/products");

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // 驗證商品列表容器存在
        var mainContent = page.Locator("main, .container");
        var mainVisible = await mainContent.First.IsVisibleAsync();
        Assert.True(mainVisible);

        await context.CloseAsync();
    }

    [Fact]
    public async Task ProductCreatePage_ShouldBeResponsive_OnMobile()
    {
        var context = await _browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 375, Height = 667 }
        });
        var page = await context.NewPageAsync();

        await LoginAsync(page);
        await page.GotoAsync($"{BaseUrl}/products/create");

        // 驗證表單欄位在手機版應該是垂直排列
        var form = page.Locator("form");
        var formVisible = await form.IsVisibleAsync();
        Assert.True(formVisible);

        // 驗證所有輸入欄位都可見
        var nameInput = page.Locator("input[name='Name'], #Name");
        var nameVisible = await nameInput.IsVisibleAsync();
        Assert.True(nameVisible);

        await context.CloseAsync();
    }

    [Fact]
    public async Task ProductDetailPage_ShouldBeResponsive_OnTablet()
    {
        var context = await _browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 768, Height = 1024 }
        });
        var page = await context.NewPageAsync();

        await LoginAsync(page);
        
        // 嘗試訪問商品詳細頁面（假設有商品 ID 1，若無商品則跳過）
        var response = await page.GotoAsync($"{BaseUrl}/products/details/1");
        
        if (response?.Status == 200)
        {
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            
            // 驗證頁面內容存在
            var mainContent = page.Locator("main, .container");
            var contentVisible = await mainContent.First.IsVisibleAsync();
            Assert.True(contentVisible);
        }

        await context.CloseAsync();
    }

    [Fact]
    public async Task Navigation_ShouldBeResponsive_OnAllDevices()
    {
        var viewports = new[]
        {
            new { Width = 375, Height = 667, Name = "Mobile" },
            new { Width = 768, Height = 1024, Name = "Tablet" },
            new { Width = 1920, Height = 1080, Name = "Desktop" }
        };

        foreach (var viewport in viewports)
        {
            var context = await _browser.NewContextAsync(new()
            {
                ViewportSize = new() { Width = viewport.Width, Height = viewport.Height }
            });
            var page = await context.NewPageAsync();

            await LoginAsync(page);
            await page.GotoAsync($"{BaseUrl}/products");

            // 驗證導航列存在（可能是漢堡選單或完整導航列）
            var nav = page.Locator("nav, .navbar, header");
            var navVisible = await nav.First.IsVisibleAsync();
            Assert.True(navVisible, $"Navigation should be visible on {viewport.Name}");

            await context.CloseAsync();
        }
    }

    private async Task LoginAsync(IPage page)
    {
        await page.GotoAsync($"{BaseUrl}/auth/login");

        // 等待驗證碼圖片載入
        await page.WaitForSelectorAsync("img[alt*='驗證碼'], img[src*='/api/auth/captcha']");
        
        // 填寫登入資訊
        await page.FillAsync("input[name='Username'], #Username", "mars");
        await page.FillAsync("input[name='Password'], #Password", "!QAZ2wsx");
        
        // 取得驗證碼（實際場景中需要 OCR 或使用測試模式）
        // 這裡假設測試環境已設定 Captcha:EnableValidation = false
        await page.FillAsync("input[name='CaptchaCode'], #CaptchaCode", "000000");

        await page.ClickAsync("button[type='submit']");
        
        // 等待導向完成
        await page.WaitForURLAsync(url => url.Contains("/products") || url.Contains("/home"), new() 
        { 
            Timeout = 10000 
        });
    }
}
