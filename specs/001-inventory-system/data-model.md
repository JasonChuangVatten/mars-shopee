# Data Model: 電商庫存系統

**Feature**: 001-inventory-system  
**Date**: 2025-12-18  
**Database**: MSSQL Server  
**ORM**: Entity Framework Core 9.0 (Code First)

---

## Overview

本資料模型支援電商庫存系統的核心功能：使用者登入、商品管理、售出記錄。採用 EF Core Code First 工作流程，以 C# 實體類別定義資料庫結構，透過 Migrations 管理資料庫變更。

---

## Entities

### 1. User（使用者）

**用途**：儲存系統登入帳號資訊。

**Table Name**: `Users`

| 欄位名稱 | 資料型別 | 約束 | 說明 |
|---------|---------|------|------|
| Id | int | PK, Identity | 使用者唯一識別碼 |
| Username | nvarchar(50) | NOT NULL, UNIQUE | 登入帳號（預設值：mars） |
| PasswordHash | nvarchar(256) | NOT NULL | 密碼雜湊值（使用 BCrypt 或 PBKDF2） |
| CreatedAt | datetime2 | NOT NULL, DEFAULT GETUTCDATE() | 帳號建立時間（UTC） |

**Entity Class**:
```csharp
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
```

**Fluent API Configuration**:
```csharp
modelBuilder.Entity<User>(entity =>
{
    entity.ToTable("Users");
    entity.HasKey(e => e.Id);
    
    entity.Property(e => e.Username)
        .IsRequired()
        .HasMaxLength(50);
    
    entity.HasIndex(e => e.Username)
        .IsUnique();
    
    entity.Property(e => e.PasswordHash)
        .IsRequired()
        .HasMaxLength(256);
    
    entity.Property(e => e.CreatedAt)
        .HasDefaultValueSql("GETUTCDATE()");
});
```

**Validation Rules**:
- Username 必須為 "mars"（硬編碼於業務邏輯層）
- Password 必須為 "!QAZ2wsx"（驗證時比對 Hash）
- 系統僅支援單一使用者，不提供註冊功能

**Initial Data Seeding**:
```csharp
// 在 ApplicationDbContext.OnModelCreating 中
modelBuilder.Entity<User>().HasData(new User
{
    Id = 1,
    Username = "mars",
    PasswordHash = BCrypt.Net.BCrypt.HashPassword("!QAZ2wsx"),
    CreatedAt = DateTime.UtcNow
});
```

---

### 2. Product（商品）

**用途**：儲存商品資訊與銷售記錄。

**Table Name**: `Products`

| 欄位名稱 | 資料型別 | 約束 | 說明 |
|---------|---------|------|------|
| Id | int | PK, Identity | 商品唯一識別碼 |
| Name | nvarchar(200) | NOT NULL | 商品名稱 |
| Description | nvarchar(2000) | NULL | 商品說明 |
| ImagePath | nvarchar(500) | NOT NULL | 商品圖片路徑（相對路徑，如 /uploads/products/xxx.jpg） |
| StockQuantity | int | NOT NULL, CHECK >= 0 | 目前庫存數量 |
| Price | decimal(18,2) | NOT NULL, CHECK > 0 | 商品售價 |
| StorageLocation | nvarchar(100) | NOT NULL | 存放位置 |
| CreatedAt | datetime2 | NOT NULL, DEFAULT GETUTCDATE() | 上架時間（UTC） |
| UpdatedAt | datetime2 | NULL | 最後修改時間（UTC） |
| LastSoldAt | datetime2 | NULL | 最後售出時間（UTC） |
| LastSoldPrice | decimal(18,2) | NULL, CHECK > 0 | 最後售出價格 |
| TotalSoldQuantity | int | NULL, CHECK >= 0 | 累計售出數量 |

**Entity Class**:
```csharp
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string ImagePath { get; set; } = null!;
    public int StockQuantity { get; set; }
    public decimal Price { get; set; }
    public string StorageLocation { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastSoldAt { get; set; }
    public decimal? LastSoldPrice { get; set; }
    public int? TotalSoldQuantity { get; set; }
}
```

**Fluent API Configuration**:
```csharp
modelBuilder.Entity<Product>(entity =>
{
    entity.ToTable("Products");
    entity.HasKey(e => e.Id);
    
    entity.Property(e => e.Name)
        .IsRequired()
        .HasMaxLength(200);
    
    entity.HasIndex(e => e.Name); // 支援商品名稱搜尋
    
    entity.Property(e => e.Description)
        .HasMaxLength(2000);
    
    entity.Property(e => e.ImagePath)
        .IsRequired()
        .HasMaxLength(500);
    
    entity.Property(e => e.StockQuantity)
        .IsRequired();
    
    entity.Property(e => e.Price)
        .HasColumnType("decimal(18,2)")
        .IsRequired();
    
    entity.Property(e => e.StorageLocation)
        .IsRequired()
        .HasMaxLength(100);
    
    entity.Property(e => e.CreatedAt)
        .HasDefaultValueSql("GETUTCDATE()");
    
    entity.Property(e => e.UpdatedAt);
    
    entity.Property(e => e.LastSoldAt);
    
    entity.Property(e => e.LastSoldPrice)
        .HasColumnType("decimal(18,2)");
    
    entity.Property(e => e.TotalSoldQuantity);
    
    // Check Constraints
    entity.ToTable(t => t.HasCheckConstraint("CK_Products_StockQuantity", "[StockQuantity] >= 0"));
    entity.ToTable(t => t.HasCheckConstraint("CK_Products_Price", "[Price] > 0"));
    entity.ToTable(t => t.HasCheckConstraint("CK_Products_LastSoldPrice", "[LastSoldPrice] IS NULL OR [LastSoldPrice] > 0"));
    entity.ToTable(t => t.HasCheckConstraint("CK_Products_TotalSoldQuantity", "[TotalSoldQuantity] IS NULL OR [TotalSoldQuantity] >= 0"));
});
```

**Validation Rules**:
- **Name**: 必填，最多 200 字元
- **Description**: 選填，最多 2000 字元
- **ImagePath**: 必填，必須為有效的檔案路徑
- **StockQuantity**: 必填，非負整數
- **Price**: 必填，正數，精確度 2 位小數
- **StorageLocation**: 必填，最多 100 字元
- **LastSoldPrice**: 選填，若有值則必須為正數
- **TotalSoldQuantity**: 選填，若有值則必須為非負整數

**Business Logic**:
- **新增商品時**：自動設定 CreatedAt = DateTime.UtcNow，其他售出欄位為 NULL
- **修改商品時**：更新 UpdatedAt = DateTime.UtcNow
- **記錄售出時**：
  - 更新 LastSoldAt = DateTime.UtcNow
  - 更新 LastSoldPrice = 輸入的售出價格
  - 累加 TotalSoldQuantity += 輸入的售出數量
  - **不自動扣減 StockQuantity**（需手動管理或另外實作）

**State Transitions**:
```
[新增商品] → CreatedAt 已設定，售出欄位為 NULL
    ↓
[首次售出] → LastSoldAt, LastSoldPrice, TotalSoldQuantity 從 NULL 變為有值
    ↓
[再次售出] → LastSoldAt, LastSoldPrice 更新為最新值，TotalSoldQuantity 累加
    ↓
[修改商品] → UpdatedAt 更新（售出欄位維持不變）
```

---

### 3. SessionCache（Session 快取）

**用途**：儲存 ASP.NET Core Session 資料（由 `AddDistributedSqlServerCache` 自動管理）。

**Table Name**: `SessionCache`

| 欄位名稱 | 資料型別 | 約束 | 說明 |
|---------|---------|------|------|
| Id | nvarchar(449) | PK | Session ID |
| Value | varbinary(max) | NOT NULL | Session 資料（序列化） |
| ExpiresAtTime | datetimeoffset | NOT NULL | Session 過期時間 |
| SlidingExpirationInSeconds | bigint | NULL | 滑動過期秒數 |
| AbsoluteExpiration | datetimeoffset | NULL | 絕對過期時間 |

**建立方式**:
```bash
dotnet sql-cache create "Server=...;Database=MarsShopee;..." dbo SessionCache
```

**說明**:
- 此資料表由 ASP.NET Core 框架自動建立與管理
- 開發者無需手動操作，僅需在 Program.cs 設定 `AddDistributedSqlServerCache`
- Session 資料包含：驗證碼、登入狀態等

**Session 資料範例**:
```csharp
// 儲存驗證碼
HttpContext.Session.SetString("CaptchaCode", "123456");
HttpContext.Session.SetInt32("CaptchaAttempts", 0);

// 儲存登入狀態
HttpContext.Session.SetString("UserId", "1");
HttpContext.Session.SetString("Username", "mars");

// 讀取 Session
var captchaCode = HttpContext.Session.GetString("CaptchaCode");
var userId = HttpContext.Session.GetString("UserId");
```

---

## Entity Relationships

本系統採用簡化設計，實體間無外鍵關聯：

- **User** 與 **Product** 無關聯（單一使用者系統，無需記錄商品建立者）
- **SessionCache** 由框架管理，與業務實體無關

若未來需擴充多使用者功能，可加入 `Product.CreatedByUserId` 外鍵欄位。

---

## Indexes

### User Table
- **PK**: `Id` (Clustered Index)
- **Unique Index**: `Username` (支援快速登入查詢)

### Product Table
- **PK**: `Id` (Clustered Index)
- **Non-Clustered Index**: `Name` (支援商品名稱搜尋)
- **Non-Clustered Index**: `CreatedAt DESC` (支援商品列表排序，最新優先)

### SessionCache Table
- **PK**: `Id` (Clustered Index)
- **Index**: `ExpiresAtTime` (由框架自動建立，支援過期 Session 清理)

---

## Migration Strategy

### Initial Migration
```bash
# 建立初始 Migration（包含 User 與 Product 資料表）
dotnet ef migrations add InitialCreate --project MarsShopee.Infrastructure --startup-project MarsShopee.Web

# 套用至資料庫
dotnet ef database update --project MarsShopee.Infrastructure --startup-project MarsShopee.Web
```

### SessionCache Table Setup
```bash
# 安裝工具
dotnet tool install --global dotnet-sql-cache

# 建立 SessionCache 資料表
dotnet sql-cache create "Server=localhost;Database=MarsShopee;Trusted_Connection=True;TrustServerCertificate=True;" dbo SessionCache
```

### Future Migrations
```bash
# 修改實體後建立新 Migration
dotnet ef migrations add AddProductSoftDelete --project MarsShopee.Infrastructure --startup-project MarsShopee.Web

# 回滾至特定 Migration
dotnet ef database update PreviousMigrationName --project MarsShopee.Infrastructure --startup-project MarsShopee.Web

# 查看 Migration 歷史
dotnet ef migrations list --project MarsShopee.Infrastructure --startup-project MarsShopee.Web
```

---

## Data Seeding

### User Seeding
```csharp
// ApplicationDbContext.OnModelCreating
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    
    // Seed 預設使用者
    modelBuilder.Entity<User>().HasData(new User
    {
        Id = 1,
        Username = "mars",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("!QAZ2wsx"),
        CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    });
}
```

### Product Sample Data (選用)
```csharp
// 僅用於開發環境測試
if (_environment.IsDevelopment())
{
    modelBuilder.Entity<Product>().HasData(
        new Product
        {
            Id = 1,
            Name = "測試商品 A",
            Description = "這是測試商品的說明文字",
            ImagePath = "/uploads/products/sample-a.jpg",
            StockQuantity = 100,
            Price = 299.00m,
            StorageLocation = "倉庫 A 架 1-2-3",
            CreatedAt = DateTime.UtcNow
        },
        new Product
        {
            Id = 2,
            Name = "測試商品 B",
            Description = "另一個測試商品",
            ImagePath = "/uploads/products/sample-b.jpg",
            StockQuantity = 50,
            Price = 499.00m,
            StorageLocation = "倉庫 B 架 2-3-4",
            CreatedAt = DateTime.UtcNow
        }
    );
}
```

---

## Performance Considerations

### Query Optimization
1. **商品列表分頁查詢**：使用 `Skip()` + `Take()` 搭配 `CreatedAt DESC` 索引
   ```csharp
   var products = await _context.Products
       .OrderByDescending(p => p.CreatedAt)
       .Skip((pageNumber - 1) * 25)
       .Take(25)
       .ToListAsync();
   ```

2. **商品名稱搜尋**：利用 `Name` 索引加速
   ```csharp
   var products = await _context.Products
       .Where(p => p.Name.Contains(searchTerm))
       .ToListAsync();
   ```

3. **避免 N+1 查詢**：本專案無關聯實體，無 N+1 問題

### Connection Pooling
```json
// appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MarsShopee;Trusted_Connection=True;TrustServerCertificate=True;Max Pool Size=100;Min Pool Size=5;"
  }
}
```

### Caching Strategy
- **不使用 Redis**（專案約束）
- **使用 SQL Server Session Cache**（已設定）
- **若需商品列表快取**：使用 `IMemoryCache` 搭配 5 分鐘過期時間

---

## Backup & Maintenance

### Backup Strategy
```sql
-- 每日完整備份
BACKUP DATABASE [MarsShopee] TO DISK = 'D:\Backups\MarsShopee_Full.bak' WITH INIT;

-- 每小時差異備份
BACKUP DATABASE [MarsShopee] TO DISK = 'D:\Backups\MarsShopee_Diff.bak' WITH DIFFERENTIAL;
```

### Session Cleanup
```sql
-- 定期清理過期 Session（由 ASP.NET Core 自動處理，或手動執行）
DELETE FROM [SessionCache] WHERE [ExpiresAtTime] < SYSDATETIMEOFFSET();
```

### Index Maintenance
```sql
-- 每週重建索引
ALTER INDEX ALL ON [Products] REBUILD;
ALTER INDEX ALL ON [Users] REBUILD;

-- 更新統計資訊
UPDATE STATISTICS [Products];
UPDATE STATISTICS [Users];
```

---

## Terminology

| Term | Definition |
|------|------------|
| **Session** | 應用層的使用者狀態管理機制，包含登入狀態與 Captcha 驗證資訊。 |
| **SessionCache** | 基礎設施層的資料表（SQL Server），用於持久化儲存 Session 資料。 |
| **Session 機制** | 包含應用層邏輯（Controller/Middleware）與基礎設施儲存（SessionCache）的完整解決方案。 |

---

## Summary

本資料模型涵蓋電商庫存系統的核心需求：
- ✅ **User 實體**：支援單一使用者登入驗證
- ✅ **Product 實體**：完整的商品資訊與售出記錄（累加模式）
- ✅ **SessionCache 實體**：支援 server-side session 與驗證碼驗證
- ✅ **EF Core Code First**：使用 Fluent API 配置，支援 Migration 管理
- ✅ **效能優化**：適當的索引設計，支援分頁查詢與搜尋
- ✅ **資料完整性**：Check Constraints 確保資料正確性

下一步：定義 API Contracts（RESTful API 規格）。
