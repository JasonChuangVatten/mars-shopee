# Research: 電商庫存系統技術選型與最佳實踐

**Date**: 2025-12-18  
**Feature**: 001-inventory-system  
**Purpose**: 解決 Technical Context 中的 NEEDS CLARIFICATION 項目，確立技術選型與實作方式

---

## Research Task 1: 驗證碼圖片生成函式庫選擇與實作方式

### Decision
選擇 **SixLabors.ImageSharp** 作為驗證碼圖片生成函式庫。

### Rationale
1. **跨平台支援**：ImageSharp 是純 .NET 實作，支援 Windows、Linux、macOS，無需依賴 GDI+（System.Drawing.Common 在 .NET 6+ 的非 Windows 平台已被標記為過時）
2. **現代化 API**：提供流暢的 API 設計，符合現代 C# 開發習慣
3. **效能優異**：比 System.Drawing.Common 有更好的記憶體管理與效能表現
4. **授權友善**：Apache 2.0 授權，商用無限制
5. **社群活躍**：GitHub 星數 7k+，持續維護更新

### Implementation Approach
```csharp
// CaptchaService.cs 實作概念
public class CaptchaService
{
    public (string code, byte[] imageBytes) GenerateCaptcha()
    {
        // 產生 6 位隨機數字
        var code = Random.Shared.Next(100000, 999999).ToString();
        
        // 使用 ImageSharp 繪製驗證碼圖片
        using var image = new Image<Rgba32>(200, 80);
        image.Mutate(ctx => {
            ctx.Fill(Color.White);
            ctx.DrawText(code, font, Color.Black, new PointF(20, 20));
            // 加入干擾線、噪點等
        });
        
        // 輸出為 PNG byte array
        using var ms = new MemoryStream();
        image.SaveAsPng(ms);
        return (code, ms.ToArray());
    }
    
    public bool ValidateCaptcha(string sessionId, string inputCode)
    {
        // 從 Session 取得儲存的驗證碼並比對
        // 驗證後清除 Session 中的驗證碼，防止重複使用
    }
}
```

### Alternatives Considered
- **System.Drawing.Common**：在 .NET 6+ 非 Windows 平台已不建議使用，會產生 SYSLIB0037 警告
- **SkiaSharp**：功能強大但較重量級，對單純驗證碼生成而言過度設計
- **第三方驗證碼服務（如 Google reCAPTCHA）**：需外部依賴且用戶體驗不符合需求（需點擊驗證）

### NuGet Package
- `SixLabors.ImageSharp` (最新穩定版本 3.x)
- `SixLabors.Fonts` (用於文字繪製)

---

## Research Task 2: Session 管理機制實作

### Decision
採用 **ASP.NET Core 內建 Session Middleware** 搭配 **SQL Server 分散式快取**。

### Rationale
1. **簡化開發**：ASP.NET Core 提供原生 Session 支援，無需自行實作
2. **持久化儲存**：使用 SQL Server 作為 Session 儲存後端，符合「不使用 Redis」的約束
3. **擴展性**：若未來需要橫向擴展，Session 資料已儲存於資料庫而非記憶體
4. **一致性**：Session 與業務資料使用同一個 MSSQL 實例，簡化部署架構
5. **框架整合**：與 ASP.NET Core 的身份驗證、授權機制無縫整合

### Implementation Approach
```csharp
// Program.cs 設定
builder.Services.AddDistributedSqlServerCache(options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.SchemaName = "dbo";
    options.TableName = "SessionCache";
});

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Session 逾時 30 分鐘
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // 生產環境使用 HTTPS
});

app.UseSession(); // 啟用 Session Middleware

// 在 Controller 中使用
HttpContext.Session.SetString("CaptchaCode", captchaCode);
var savedCode = HttpContext.Session.GetString("CaptchaCode");
```

### SQL Server Cache Table Setup
```bash
# 使用 dotnet-sql-cache 工具建立 Session 資料表
dotnet tool install --global dotnet-sql-cache
dotnet sql-cache create "Server=...;Database=MarsShopee;..." dbo SessionCache
```

### Alternatives Considered
- **記憶體 Session (AddDistributedMemoryCache)**：無法橫向擴展，伺服器重啟後 Session 遺失
- **Cookie-based Session**：驗證碼等敏感資料不應儲存於 Client 端
- **Redis**：違反專案約束「不使用 Redis」
- **自定義 Session Table**：重複造輪子，維護成本高

---

## Research Task 3: 圖片上傳與檔案系統儲存最佳實踐

### Decision
採用 **wwwroot/uploads/products 目錄儲存圖片**，搭配 **GUID 檔案命名** 與 **檔案驗證機制**。

### Rationale
1. **安全性**：使用 GUID 檔名避免路徑遍歷攻擊與檔名猜測
2. **唯一性**：GUID 確保檔名不重複，無需檢查檔案是否存在
3. **可追溯性**：資料庫記錄原始檔名與 GUID 對應關係
4. **效能**：本地檔案系統存取速度優於資料庫 BLOB 儲存
5. **靜態檔案服務**：ASP.NET Core 內建 Static Files Middleware 可直接提供圖片服務

### Implementation Approach
```csharp
// ProductService.cs 上傳邏輯
public async Task<string> SaveProductImageAsync(IFormFile file)
{
    // 1. 驗證檔案類型與大小
    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
    if (!allowedExtensions.Contains(extension))
        throw new InvalidOperationException("不支援的圖片格式");
    
    if (file.Length > 5 * 1024 * 1024) // 5MB
        throw new InvalidOperationException("圖片檔案不可超過 5MB");
    
    // 2. 產生唯一檔名
    var fileName = $"{Guid.NewGuid()}{extension}";
    var uploadPath = Path.Combine("wwwroot", "uploads", "products");
    Directory.CreateDirectory(uploadPath); // 確保目錄存在
    
    var filePath = Path.Combine(uploadPath, fileName);
    
    // 3. 儲存檔案
    using var stream = new FileStream(filePath, FileMode.Create);
    await file.CopyToAsync(stream);
    
    // 4. 回傳相對路徑供資料庫儲存
    return $"/uploads/products/{fileName}";
}

// Program.cs 設定靜態檔案服務
app.UseStaticFiles(); // 提供 wwwroot 下的檔案存取
```

### Security Measures
- **檔案類型驗證**：檢查副檔名與 MIME Type 雙重驗證
- **檔案大小限制**：Web.config 或 Program.cs 設定 `MaxRequestBodySize`
- **檔名清理**：使用 GUID 避免任意檔名注入
- **目錄權限**：wwwroot/uploads 目錄僅允許寫入，不允許執行腳本

### Directory Structure
```
wwwroot/
└── uploads/
    └── products/
        ├── 3fa85f64-5717-4562-b3fc-2c963f66afa6.jpg
        ├── 7c9e6679-7425-40de-944b-e07fc1f90ae7.png
        └── ...
```

### Alternatives Considered
- **Azure Blob Storage / AWS S3**：過度設計，本專案規模不需雲端儲存
- **資料庫 BLOB 欄位**：效能差，備份檔案變大，不適合圖片儲存
- **原始檔名儲存**：存在路徑遍歷與檔名衝突風險

---

## Research Task 4: 前端技術堆疊選型

### Decision
採用 **ASP.NET Core MVC Razor Views** 作為前端技術。

### Rationale
1. **整合性**：與後端 Web API 共用同一專案，簡化部署與開發流程
2. **學習曲線**：Razor Views 是 .NET 生態系統的標準前端技術，學習資源豐富
3. **Server-side Rendering**：SEO 友善，初始載入速度快
4. **Session 整合**：原生支援 ASP.NET Core Session，無需額外 CORS 或 Token 處理
5. **適合專案規模**：小型內部管理系統，無需 SPA 的複雜狀態管理

### Technology Stack
- **View Engine**: Razor (.cshtml)
- **CSS Framework**: Bootstrap 5（RWD 支援）
- **JavaScript**: jQuery 或 Vanilla JS（表單驗證、AJAX 呼叫）
- **驗證碼顯示**: `<img>` 標籤直接載入 API 產生的圖片

### Project Structure
```
MarsShopee.Web/  # 更名自 MarsShopee.Api
├── Controllers/
│   ├── AuthController.cs      # 登入頁面與 API
│   ├── ProductsController.cs  # 商品管理頁面與 API
│   └── HomeController.cs      # 首頁
├── Views/
│   ├── Auth/
│   │   └── Login.cshtml       # 登入頁面
│   ├── Products/
│   │   ├── Index.cshtml       # 商品列表
│   │   ├── Details.cshtml     # 商品詳細資料
│   │   ├── Create.cshtml      # 新增商品
│   │   └── Edit.cshtml        # 編輯商品
│   └── Shared/
│       ├── _Layout.cshtml     # 共用版面配置
│       └── _ValidationScriptsPartial.cshtml
└── wwwroot/
    ├── css/
    ├── js/
    └── uploads/
```

### Implementation Example
```cshtml
<!-- Views/Auth/Login.cshtml -->
@model LoginViewModel

<form asp-action="Login" method="post">
    <div class="form-group">
        <label asp-for="Username"></label>
        <input asp-for="Username" class="form-control" />
        <span asp-validation-for="Username" class="text-danger"></span>
    </div>
    
    <div class="form-group">
        <label asp-for="Password"></label>
        <input asp-for="Password" type="password" class="form-control" />
        <span asp-validation-for="Password" class="text-danger"></span>
    </div>
    
    <div class="form-group">
        <label asp-for="CaptchaCode"></label>
        <img src="/api/auth/captcha" alt="驗證碼" id="captchaImage" />
        <button type="button" onclick="refreshCaptcha()">重新整理</button>
        <input asp-for="CaptchaCode" class="form-control" />
        <span asp-validation-for="CaptchaCode" class="text-danger"></span>
    </div>
    
    <button type="submit" class="btn btn-primary">登入</button>
</form>

<script>
function refreshCaptcha() {
    document.getElementById('captchaImage').src = '/api/auth/captcha?t=' + new Date().getTime();
}
</script>
```

### Alternatives Considered
- **React SPA**：過度複雜，需處理 CORS、Token Authentication、前後端分離部署
- **Vue SPA**：同上，對小型專案而言增加不必要的開發與維護成本
- **Blazor Server**：SignalR 依賴增加架構複雜度，且效能不如傳統 MVC
- **Blazor WebAssembly**：下載大小與初始載入時間不適合簡單表單應用

---

## Research Task 5: E2E 測試工具選擇

### Decision
採用 **Playwright for .NET** 作為 E2E 測試工具。

### Rationale
1. **現代化**：由 Microsoft 開發維護，是 Selenium 的現代替代方案
2. **速度**：比 Selenium 更快，支援平行測試
3. **穩定性**：自動等待機制減少 flaky tests
4. **跨瀏覽器**：支援 Chromium、Firefox、WebKit（Safari）
5. **.NET 原生支援**：Microsoft.Playwright 提供完整 C# API

### Implementation Approach
```csharp
// MarsShopee.Tests.E2E/UserJourneys/LoginFlowTests.cs
[TestClass]
public class LoginFlowTests
{
    private IPlaywright _playwright;
    private IBrowser _browser;
    
    [TestInitialize]
    public async Task Setup()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Headless = true });
    }
    
    [TestMethod]
    public async Task User_CanLoginWithCorrectCredentials()
    {
        var page = await _browser.NewPageAsync();
        await page.GotoAsync("https://localhost:5001/auth/login");
        
        // 填寫表單
        await page.FillAsync("#Username", "mars");
        await page.FillAsync("#Password", "!QAZ2wsx");
        
        // 取得驗證碼（需特殊處理或使用測試模式繞過）
        await page.FillAsync("#CaptchaCode", "123456");
        
        // 點擊登入
        await page.ClickAsync("button[type=submit]");
        
        // 驗證導向至商品列表
        await page.WaitForURLAsync("**/products");
        Assert.IsTrue(await page.Locator("h1:has-text('商品列表')").IsVisibleAsync());
    }
    
    [TestCleanup]
    public async Task Teardown()
    {
        await _browser.CloseAsync();
        _playwright.Dispose();
    }
}
```

### Test Strategy for Captcha
E2E 測試時驗證碼處理方式：
1. **測試模式繞過**：在測試環境中，CaptchaService 接受固定驗證碼 "000000"
2. **環境變數控制**：`appsettings.Testing.json` 設定 `Captcha:EnableValidation = false`

```csharp
// CaptchaService.cs
public bool ValidateCaptcha(string sessionId, string inputCode)
{
    if (_configuration["Captcha:EnableValidation"] == "false")
        return true; // 測試環境繞過驗證
    
    // 正常驗證邏輯
    var savedCode = _sessionService.Get(sessionId, "CaptchaCode");
    return savedCode == inputCode;
}
```

### NuGet Package
- `Microsoft.Playwright` (最新版本)
- 安裝後執行：`playwright install` 下載瀏覽器驅動

### Alternatives Considered
- **Selenium WebDriver**：較舊的技術，設定複雜度高，測試穩定性較差
- **Puppeteer Sharp**：僅支援 Chromium，跨瀏覽器測試受限
- **手動測試**：無法確保迴歸問題被及早發現，不符合憲法 Testing Standards

---

## Research Task 6: EF Core Code First 最佳實踐

### Decision
採用 **Fluent API 配置** 搭配 **Repository Pattern**。

### Rationale
1. **分離關注點**：實體類別保持簡潔（POCO），資料庫配置集中於 Fluent API
2. **型別安全**：Fluent API 提供編譯期檢查，避免字串魔法值
3. **可測試性**：Repository Pattern 讓單元測試可使用 In-Memory 資料庫或 Mock
4. **遷移管理**：Code First Migrations 自動追蹤模型變更

### Implementation Approach
```csharp
// Entities/Product.cs (POCO)
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public decimal Price { get; set; }
    public string StorageLocation { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastSoldAt { get; set; }
    public decimal? LastSoldPrice { get; set; }
    public int? TotalSoldQuantity { get; set; }
}

// Data/ApplicationDbContext.cs
public class ApplicationDbContext : DbContext
{
    public DbSet<Product> Products { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);
            
            entity.Property(e => e.Description)
                .HasMaxLength(2000);
            
            entity.Property(e => e.ImagePath)
                .IsRequired()
                .HasMaxLength(500);
            
            entity.Property(e => e.Price)
                .HasColumnType("decimal(18,2)");
            
            entity.Property(e => e.LastSoldPrice)
                .HasColumnType("decimal(18,2)");
            
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
        });
    }
}

// Repositories/ProductRepository.cs
public interface IProductRepository
{
    Task<Product> GetByIdAsync(int id);
    Task<(IEnumerable<Product> items, int total)> GetPagedAsync(int pageNumber, int pageSize);
    Task<Product> CreateAsync(Product product);
    Task UpdateAsync(Product product);
    Task DeleteAsync(int id);
}

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;
    
    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    
    public async Task<(IEnumerable<Product> items, int total)> GetPagedAsync(int pageNumber, int pageSize)
    {
        var total = await _context.Products.CountAsync();
        var items = await _context.Products
            .OrderByDescending(p => p.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        
        return (items, total);
    }
    
    // 其他方法實作...
}
```

### Migration Commands
```bash
# 建立初始 Migration
dotnet ef migrations add InitialCreate --project MarsShopee.Infrastructure

# 更新資料庫
dotnet ef database update --project MarsShopee.Infrastructure

# 回滾 Migration
dotnet ef database update PreviousMigrationName --project MarsShopee.Infrastructure
```

### Best Practices
1. **不在實體中使用導航屬性**（本專案無複雜關聯）
2. **使用 UTC 時間**：所有 DateTime 欄位使用 UTC，顯示時轉換為本地時區
3. **軟刪除**：若未來需要，可加入 `IsDeleted` 欄位搭配 Global Query Filter
4. **索引優化**：為常查詢欄位（如 Name）建立索引

---

## Research Task 7: POCO DTO 對應最佳實踐（不使用 AutoMapper）

### Decision
採用 **Extension Methods** 實作手動對應邏輯。

### Rationale
1. **效能**：手動對應無反射開銷，比 AutoMapper 快 10-20%
2. **明確性**：對應邏輯一目了然，易於偵錯與維護
3. **型別安全**：編譯期檢查，不會因欄位名稱拼錯而在執行期失敗
4. **彈性**：可輕鬆處理複雜對應邏輯（如格式轉換、條件對應）

### Implementation Approach
```csharp
// Models/ProductDto.cs
public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string ImageUrl { get; set; }
    public int StockQuantity { get; set; }
    public decimal Price { get; set; }
    public string StorageLocation { get; set; }
    public string CreatedAt { get; set; }
    public string UpdatedAt { get; set; }
    public string LastSoldAt { get; set; }
    public decimal? LastSoldPrice { get; set; }
    public int? TotalSoldQuantity { get; set; }
}

// Extensions/ProductExtensions.cs
public static class ProductExtensions
{
    public static ProductDto ToDto(this Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            ImageUrl = product.ImagePath, // 欄位名稱對應
            StockQuantity = product.StockQuantity,
            Price = product.Price,
            StorageLocation = product.StorageLocation,
            CreatedAt = product.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            UpdatedAt = product.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "尚未修改",
            LastSoldAt = product.LastSoldAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "尚未售出",
            LastSoldPrice = product.LastSoldPrice,
            TotalSoldQuantity = product.TotalSoldQuantity
        };
    }
    
    public static Product ToEntity(this ProductRequest request)
    {
        return new Product
        {
            Name = request.Name,
            Description = request.Description,
            ImagePath = request.ImagePath,
            StockQuantity = request.StockQuantity,
            Price = request.Price,
            StorageLocation = request.StorageLocation,
            CreatedAt = DateTime.UtcNow
        };
    }
    
    public static void UpdateFromRequest(this Product product, ProductRequest request)
    {
        product.Name = request.Name;
        product.Description = request.Description;
        product.StockQuantity = request.StockQuantity;
        product.Price = request.Price;
        product.StorageLocation = request.StorageLocation;
        product.UpdatedAt = DateTime.UtcNow;
        
        // 圖片路徑若未變更則不更新
        if (!string.IsNullOrEmpty(request.ImagePath))
            product.ImagePath = request.ImagePath;
    }
}

// 使用範例
public async Task<ProductDto> GetProductAsync(int id)
{
    var product = await _repository.GetByIdAsync(id);
    return product.ToDto(); // Extension Method
}
```

### Conventions
- **Entity → DTO**：使用 `ToDto()` Extension Method
- **Request → Entity**：使用 `ToEntity()` Extension Method
- **Update Entity**：使用 `UpdateFromRequest()` Extension Method
- **集合對應**：使用 LINQ `Select(x => x.ToDto())`

### Alternatives Considered
- **AutoMapper**：違反專案約束「不使用 AutoMapper」
- **手動在 Controller 中對應**：程式碼重複，違反 DRY 原則
- **Mapster**：雖然效能優於 AutoMapper，但仍增加額外依賴

---

## Summary of Resolved Clarifications

| 原始問題 | 決策 | 相關套件/技術 |
|---------|------|--------------|
| 驗證碼圖片生成函式庫 | SixLabors.ImageSharp | SixLabors.ImageSharp, SixLabors.Fonts |
| Session 管理機制 | ASP.NET Core Session + SQL Server Cache | Microsoft.Extensions.Caching.SqlServer |
| 圖片上傳與儲存 | wwwroot/uploads + GUID 檔名 | ASP.NET Core Static Files |
| 前端技術堆疊 | ASP.NET Core MVC Razor Views | Razor, Bootstrap 5, jQuery |
| E2E 測試工具 | Playwright for .NET | Microsoft.Playwright |
| EF Core 最佳實踐 | Fluent API + Repository Pattern | EF Core 9.0 |
| POCO DTO 對應 | Extension Methods 手動對應 | 無額外套件 |

---

## Next Steps (Phase 1)

1. **建立 data-model.md**：根據 Product 實體定義完整的資料模型文件
2. **設計 API Contracts**：定義所有 RESTful API 的 Request/Response 格式
3. **撰寫 quickstart.md**：提供開發環境設定與專案啟動指南
4. **更新 Agent Context**：執行 `.specify/scripts/powershell/update-agent-context.ps1` 加入新技術堆疊

所有技術決策已完成，無剩餘 NEEDS CLARIFICATION 項目。
