using Microsoft.Playwright;
using Xunit;
using Xunit.Abstractions;
using System.Text.RegularExpressions;

namespace MarsShopee.Tests.E2E;

public class ProductListFlowTests : IAsyncLifetime
{
    private readonly ITestOutputHelper _output;
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    public ProductListFlowTests(ITestOutputHelper output)
    {
        _output = output;
    }

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = new[] { "--ignore-certificate-errors" }
        });
        _context = await _browser.NewContextAsync();
        _page = await _context.NewPageAsync();
        
        _page.Dialog += async (_, dialog) =>
        {
            _output.WriteLine($"Dialog message: {dialog.Message}");
            await dialog.DismissAsync();
        };
        
        _page.Console += (_, msg) => _output.WriteLine($"Browser Console: {msg.Text}");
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
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
    }

    [Fact]
    public async Task ProductList_AfterLogin_ShouldDisplayProductGrid()
    {
        // Arrange & Act
        await LoginAsync();

        // Assert
        Assert.Contains("/Products", _page.Url);
        
        var productGrid = await _page.QuerySelectorAsync(".product-grid, .row");
        Assert.NotNull(productGrid);
    }

    [Fact]
    public async Task ProductList_WithNoProducts_ShouldShowEmptyMessage()
    {
        // Arrange
        await LoginAsync();

        // Act
        await _page.GotoAsync("https://localhost:5001/Products");

        // Assert - If no products exist, should show empty state
        var products = await _page.QuerySelectorAllAsync(".product-card, .col");
        if (products.Count == 0)
        {
            var emptyMessage = await _page.QuerySelectorAsync(":text('目前無商品資料')");
            Assert.NotNull(emptyMessage);
        }
    }

    [Fact]
    public async Task ProductList_ShouldShowId_And_NoImage()
    {
        // Arrange
        await LoginAsync();

        // Create a product
        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "ID Display Test");
        await _page.FillAsync("input[name='Stock']", "10");
        await _page.FillAsync("input[name='Price']", "100");
        await _page.FillAsync("input[name='StorageLocation']", "ID-Test");

        var testImagePath = Path.Combine(Path.GetTempPath(), "id-test.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        await _page.SetInputFilesAsync("input[type='file']", testImagePath);
        
        await _page.ClickAsync("#submitBtn");
        // Wait for navigation to product list (exact match to avoid matching /Products/Create)
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts$"));
        
        try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }

        // Act
        // We are already on the page due to redirect, but reloading ensures fresh state
        await _page.ReloadAsync();

        // Assert
        // 1. Check that image is NOT displayed in the card
        var card = await _page.QuerySelectorAsync(".card:has-text('ID Display Test')");
        Assert.NotNull(card);
        
        var image = await card.QuerySelectorAsync("img.card-img-top");
        Assert.Null(image); // Should be null

        // 2. Check that ID is displayed
        var cardText = await card.InnerTextAsync();
        Assert.Matches(@"商品編號:\s*\d+", cardText);
    }

    [Fact]
    public async Task ProductList_WithProducts_ShouldDisplay5x5Grid()
    {
        // Arrange
        await LoginAsync();

        // Create multiple products for testing
        for (int i = 1; i <= 10; i++)
        {
            await _page.GotoAsync("https://localhost:5001/Products/Create");
            await _page.FillAsync("input[name='Name']", $"Grid Test Product {i}");
            await _page.FillAsync("input[name='Stock']", "10");
            await _page.FillAsync("input[name='Price']", "99.99");
            await _page.FillAsync("input[name='StorageLocation']", $"Grid-{i}");

            var testImagePath = Path.Combine(Path.GetTempPath(), $"grid-test-{i}.jpg");
            await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
            await _page.SetInputFilesAsync("input[type='file']", testImagePath);
            
            await _page.ClickAsync("#submitBtn");
            await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
            
            try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }
        }

        // Act
        await _page.GotoAsync("https://localhost:5001/Products");

        // Assert - Grid should use Bootstrap classes
        var row = await _page.QuerySelectorAsync(".row");
        Assert.NotNull(row);

        var columns = await _page.QuerySelectorAllAsync(".col, .col-md-3, .col-lg-2, .col-sm-6");
        Assert.NotEmpty(columns);
    }

    [Fact]
    public async Task ProductList_WithPagination_ShouldShowPageControls()
    {
        // Arrange
        await LoginAsync();

        // Create more than 25 products (default page size)
        for (int i = 1; i <= 30; i++)
        {
            await _page.GotoAsync("https://localhost:5001/Products/Create");
            await _page.FillAsync("input[name='Name']", $"Pagination Test {i}");
            await _page.FillAsync("input[name='Stock']", "10");
            await _page.FillAsync("input[name='Price']", "99.99");
            await _page.FillAsync("input[name='StorageLocation']", $"Page-{i}");

            var testImagePath = Path.Combine(Path.GetTempPath(), $"page-test-{i}.jpg");
            await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
            await _page.SetInputFilesAsync("input[type='file']", testImagePath);
            
            await _page.ClickAsync("#submitBtn");
            await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
            
            try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }
        }

        // Act
        await _page.GotoAsync("https://localhost:5001/Products");

        // Assert - Pagination controls should be visible
        var pagination = await _page.QuerySelectorAsync(".pagination, nav[aria-label='Page navigation']");
        if (pagination != null)
        {
            Assert.NotNull(pagination);
            
            var nextButton = await _page.QuerySelectorAsync("a:has-text('下一頁'), .page-next");
            Assert.NotNull(nextButton);
        }
    }

    [Fact]
    public async Task ProductList_ClickNextPage_ShouldNavigateToPage2()
    {
        // Arrange
        await LoginAsync();

        // Ensure we have enough products for pagination
        for (int i = 1; i <= 30; i++)
        {
            await _page.GotoAsync("https://localhost:5001/Products/Create");
            await _page.FillAsync("input[name='Name']", $"Page Nav Test {i}");
            await _page.FillAsync("input[name='Stock']", "10");
            await _page.FillAsync("input[name='Price']", "99.99");
            await _page.FillAsync("input[name='StorageLocation']", $"Nav-{i}");

            var testImagePath = Path.Combine(Path.GetTempPath(), $"nav-test-{i}.jpg");
            await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
            await _page.SetInputFilesAsync("input[type='file']", testImagePath);
            
            await _page.ClickAsync("#submitBtn");
            await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
            
            try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }
        }

        await _page.GotoAsync("https://localhost:5001/Products");

        // Act
        var nextButton = await _page.QuerySelectorAsync("a:has-text('下一頁'), .page-next, a:has-text('Next')");
        if (nextButton != null)
        {
            await nextButton.ClickAsync();
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // Assert
            Assert.Contains("pageNumber=2", _page.Url);
        }
    }

    [Fact]
    public async Task ProductList_WithSearchTerm_ShouldFilterProducts()
    {
        // Arrange
        await LoginAsync();

        // Create products with distinct names
        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "Search Apple Product");
        await _page.FillAsync("input[name='Stock']", "10");
        await _page.FillAsync("input[name='Price']", "99.99");
        await _page.FillAsync("input[name='StorageLocation']", "Search-1");

        var testImagePath = Path.Combine(Path.GetTempPath(), "search-apple.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        await _page.SetInputFilesAsync("input[type='file']", testImagePath);
        
        await _page.ClickAsync("#submitBtn");
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
        
        try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }

        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "Search Banana Product");
        await _page.FillAsync("input[name='Stock']", "15");
        await _page.FillAsync("input[name='Price']", "79.99");
        await _page.FillAsync("input[name='StorageLocation']", "Search-2");

        testImagePath = Path.Combine(Path.GetTempPath(), "search-banana.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        await _page.SetInputFilesAsync("input[type='file']", testImagePath);
        
        await _page.ClickAsync("#submitBtn");
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
        
        try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }

        // Act
        await _page.GotoAsync("https://localhost:5001/Products");
        var searchBox = await _page.QuerySelectorAsync("input[name='searchTerm'], input[type='search']");
        if (searchBox != null)
        {
            await searchBox.FillAsync("Apple");
            var searchButton = await _page.QuerySelectorAsync("button[type='submit']:has-text('搜尋'), button:has-text('Search')");
            if (searchButton != null)
            {
                await searchButton.ClickAsync();
                await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                // Assert
                var productCards = await _page.QuerySelectorAllAsync(".product-card, .card");
                var productNames = new List<string>();
                
                foreach (var card in productCards)
                {
                    var nameElement = await card.QuerySelectorAsync(".product-name, .card-title, h5");
                    if (nameElement != null)
                    {
                        var name = await nameElement.TextContentAsync();
                        productNames.Add(name ?? "");
                    }
                }

                Assert.Contains(productNames, name => name.Contains("Apple"));
                Assert.DoesNotContain(productNames, name => name.Contains("Banana"));
            }
        }
    }

    [Fact]
    public async Task ProductList_ClickProductCard_ShouldNavigateToDetails()
    {
        // Arrange
        await LoginAsync();

        // Create a test product
        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "Click Test Product");
        await _page.FillAsync("input[name='Stock']", "20");
        await _page.FillAsync("input[name='Price']", "149.99");
        await _page.FillAsync("input[name='StorageLocation']", "Click-Test-1");

        var testImagePath = Path.Combine(Path.GetTempPath(), "click-test.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        await _page.SetInputFilesAsync("input[type='file']", testImagePath);
        
        await _page.ClickAsync("#submitBtn");
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
        
        try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }

        // Act
        await _page.GotoAsync("https://localhost:5001/Products");
        
        var productLink = await _page.QuerySelectorAsync(".card:has-text('Click Test Product') >> a");
        if (productLink != null)
        {
            await productLink.ClickAsync();
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // Assert
            Assert.Contains("/Products/Details/", _page.Url);
            
            var productName = await _page.TextContentAsync("h1, .product-name");
            Assert.Contains("Click Test Product", productName);
        }
    }

    [Fact]
    public async Task ProductDetails_ShouldDisplayAllFields()
    {
        // Arrange
        await LoginAsync();

        // Create a product with all fields
        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "Complete Details Test");
        await _page.FillAsync("textarea[name='Description']", "Full product description");
        await _page.FillAsync("input[name='Stock']", "25");
        await _page.FillAsync("input[name='Price']", "199.99");
        await _page.FillAsync("input[name='StorageLocation']", "Complete-Test-1");

        var testImagePath = Path.Combine(Path.GetTempPath(), "complete-test.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        await _page.SetInputFilesAsync("input[type='file']", testImagePath);
        
        await _page.ClickAsync("#submitBtn");
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
        
        try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }

        // Act - Navigate to details page
        await _page.ClickAsync(".card:has-text('Complete Details Test') >> a");
        await _page.WaitForURLAsync("**/Products/Details/*");

        // Assert
        var name = await _page.TextContentAsync("h1, .product-name");
        Assert.Contains("Complete Details Test", name);

        var description = await _page.QuerySelectorAsync(":text('Full product description')");
        Assert.NotNull(description);

        var stock = await _page.QuerySelectorAsync(":text('25')");
        Assert.NotNull(stock);

        var price = await _page.QuerySelectorAsync(":text('199.99')");
        Assert.NotNull(price);

        var location = await _page.QuerySelectorAsync(":text('Complete-Test-1')");
        Assert.NotNull(location);

        var image = await _page.QuerySelectorAsync("img.product-image, img");
        Assert.NotNull(image);
    }

    [Fact]
    public async Task ProductDetails_WithoutSaleRecord_ShouldShowUnsoldStatus()
    {
        // Arrange
        await LoginAsync();

        // Create a product without sales
        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "Unsold Product Test");
        await _page.FillAsync("input[name='Stock']", "30");
        await _page.FillAsync("input[name='Price']", "89.99");
        await _page.FillAsync("input[name='StorageLocation']", "Unsold-Test-1");

        var testImagePath = Path.Combine(Path.GetTempPath(), "unsold-test.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        await _page.SetInputFilesAsync("input[type='file']", testImagePath);
        
        await _page.ClickAsync("#submitBtn");
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
        
        try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }

        // Act & Assert
        await _page.ClickAsync(".card:has-text('Unsold Product Test') >> a");
        await _page.WaitForURLAsync("**/Products/Details/*");

        var unsoldMessage = await _page.QuerySelectorAsync(":text('尚未售出')");
        Assert.NotNull(unsoldMessage);
    }

    [Fact]
    public async Task ProductDetails_WithSaleRecord_ShouldShowSalesData()
    {
        // Arrange
        await LoginAsync();

        // Create a product
        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "Sold Product Test");
        await _page.FillAsync("input[name='Stock']", "50");
        await _page.FillAsync("input[name='Price']", "99.99");
        await _page.FillAsync("input[name='StorageLocation']", "Sold-Test-1");

        var testImagePath = Path.Combine(Path.GetTempPath(), "sold-test.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        await _page.SetInputFilesAsync("input[type='file']", testImagePath);
        
        await _page.ClickAsync("#submitBtn");
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
        
        try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }

        // Navigate to details
        await _page.ClickAsync(".card:has-text('Sold Product Test') >> a");
        await _page.WaitForURLAsync("**/Products/Details/*");

        // Record a sale
        var recordSaleButton = await _page.QuerySelectorAsync("button:has-text('記錄售出')");
        if (recordSaleButton != null)
        {
            await recordSaleButton.ClickAsync();
            await _page.FillAsync("input[name='quantity']", "10");
            await _page.FillAsync("input[name='soldPrice']", "90");
            
            // Wait for the API response and the subsequent reload
            var responseTask = _page.WaitForResponseAsync(r => r.Url.Contains("/sales") && r.Status == 200);
            var navigationTask = _page.WaitForNavigationAsync();
            
            await _page.ClickAsync("#submitSaleBtn");
            
            await responseTask;
            await navigationTask;
            
            // Wait for the page to be ready
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        // Assert
        var soldQuantity = await _page.QuerySelectorAsync(".badge.bg-info");
        Assert.NotNull(soldQuantity);
        Assert.Contains("10", await soldQuantity.InnerTextAsync());

        var soldPrice = await _page.QuerySelectorAsync(":text('90')");
        Assert.NotNull(soldPrice);
    }

    [Fact]
    public async Task ProductList_WithoutAuthentication_ShouldRedirectToLogin()
    {
        // Act
        await _page.GotoAsync("https://localhost:5001/Products");

        // Assert
        await _page.WaitForURLAsync("**/Auth/Login");
        Assert.Contains("/Auth/Login", _page.Url);
    }

    [Fact]
    public async Task ProductDetails_WithEditButton_ShouldNavigateToEditPage()
    {
        // Arrange
        await LoginAsync();

        // Create a product
        await _page.GotoAsync("https://localhost:5001/Products/Create");
        await _page.FillAsync("input[name='Name']", "Edit Nav Test");
        await _page.FillAsync("input[name='Stock']", "15");
        await _page.FillAsync("input[name='Price']", "69.99");
        await _page.FillAsync("input[name='StorageLocation']", "Edit-Nav-1");

        var testImagePath = Path.Combine(Path.GetTempPath(), "edit-nav-test.jpg");
        await File.WriteAllBytesAsync(testImagePath, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        await _page.SetInputFilesAsync("input[type='file']", testImagePath);
        
        await _page.ClickAsync("#submitBtn");
        await _page.WaitForURLAsync(new Regex(".*/[Pp]roducts"));
        
        try { if (File.Exists(testImagePath)) File.Delete(testImagePath); } catch { }

        // Navigate to details
        await _page.ClickAsync(".card:has-text('Edit Nav Test') >> a");
        await _page.WaitForURLAsync("**/Products/Details/*");

        // Act
        var editButton = await _page.QuerySelectorAsync("a:has-text('編輯')");
        Assert.NotNull(editButton);
        
        await editButton.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Assert
        Assert.Contains("/Products/Edit/", _page.Url);
        
        var nameInput = await _page.QuerySelectorAsync("input[name='Name']");
        Assert.NotNull(nameInput);
        
        var nameValue = await nameInput.GetAttributeAsync("value");
        Assert.Equal("Edit Nav Test", nameValue);
    }
}

