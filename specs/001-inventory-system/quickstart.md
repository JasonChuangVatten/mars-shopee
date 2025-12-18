# Quick Start: 電商庫存系統開發環境設定

**Feature**: 001-inventory-system  
**Date**: 2025-12-18  
**Target**: 開發者首次設定專案環境

---

## Prerequisites（前置需求）

### 必要軟體

1. **.NET SDK 9.0**
   - 下載：https://dotnet.microsoft.com/download/dotnet/9.0
   - 驗證安裝：
     ```bash
     dotnet --version
     # 應顯示 9.0.x
     ```

2. **Microsoft SQL Server 2019+**
   - 選項 A：SQL Server 2022 Developer Edition（免費）
     - 下載：https://www.microsoft.com/sql-server/sql-server-downloads
   - 選項 B：SQL Server 2022 Express（免費，適合開發）
     - 下載：https://www.microsoft.com/sql-server/sql-server-downloads
   - 驗證安裝：
     ```bash
     sqlcmd -S localhost -E -Q "SELECT @@VERSION"
     ```

3. **開發工具（擇一）**
   - **Visual Studio 2022**（推薦）
     - 版本：Community（免費）、Professional 或 Enterprise
     - 安裝 workload：「ASP.NET 與網頁程式開發」
     - 下載：https://visualstudio.microsoft.com/downloads/
   - **Visual Studio Code**
     - 擴充套件：C# Dev Kit, .NET Extension Pack
     - 下載：https://code.visualstudio.com/
   - **JetBrains Rider**
     - 下載：https://www.jetbrains.com/rider/

4. **Git**
   - 下載：https://git-scm.com/downloads
   - 驗證安裝：
     ```bash
     git --version
     ```

### 選用工具

- **SQL Server Management Studio (SSMS)**：GUI 管理資料庫
  - 下載：https://aka.ms/ssmsfullsetup
- **Azure Data Studio**：跨平台資料庫管理工具
  - 下載：https://aka.ms/azuredatastudio
- **Postman** 或 **Thunder Client**：API 測試工具
  - Postman：https://www.postman.com/downloads/
  - Thunder Client：VS Code 擴充套件

---

## Project Setup（專案設定）

### Step 1: Clone Repository

```bash
# Clone 專案（請替換為實際的 Git repository URL）
git clone https://github.com/your-org/mars-shopee.git
cd mars-shopee

# 切換至功能分支
git checkout 001-inventory-system
```

### Step 2: Restore Dependencies

```bash
# 還原所有專案的 NuGet 套件
dotnet restore
```

### Step 3: Configure Database Connection

1. 編輯 `backend/src/MarsShopee.Web/appsettings.Development.json`：

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MarsShopee;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  },
  "Captcha": {
    "EnableValidation": "true"
  }
}
```

2. **若使用 SQL Server 驗證**（非 Windows 驗證）：

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MarsShopee;User Id=sa;Password=YourPassword123;TrustServerCertificate=True;"
  }
}
```

### Step 4: Create Database & Run Migrations

```bash
# 進入 Infrastructure 專案目錄
cd backend/src/MarsShopee.Infrastructure

# 建立資料庫與資料表（執行 Migrations）
dotnet ef database update --startup-project ../MarsShopee.Web

# 若尚未建立 Migration，請先執行：
# dotnet ef migrations add InitialCreate --startup-project ../MarsShopee.Web
```

### Step 5: Create Session Cache Table

```bash
# 安裝全域工具（首次設定）
dotnet tool install --global dotnet-sql-cache

# 建立 SessionCache 資料表
dotnet sql-cache create "Server=localhost;Database=MarsShopee;Trusted_Connection=True;TrustServerCertificate=True;" dbo SessionCache
```

### Step 6: Verify Database Setup

使用 SSMS 或 Azure Data Studio 連線至 `MarsShopee` 資料庫，確認以下資料表已建立：

- `Users`（使用者資料表）
- `Products`（商品資料表）
- `SessionCache`（Session 快取資料表）

驗證預設使用者資料：

```sql
SELECT * FROM Users;
-- 應顯示一筆資料：Username = 'mars'
```

### Step 7: Create Upload Directory

```bash
# 建立商品圖片上傳目錄
cd backend/src/MarsShopee.Web
mkdir -p wwwroot/uploads/products

# Windows PowerShell:
New-Item -ItemType Directory -Path "wwwroot\uploads\products" -Force
```

---

## Running the Application（執行應用程式）

### Using Visual Studio

1. 開啟 `backend/MarsShopee.sln`
2. 設定 `MarsShopee.Web` 為啟始專案（右鍵 → Set as Startup Project）
3. 按 `F5` 或點選「啟動」按鈕
4. 瀏覽器自動開啟 `https://localhost:5001`

### Using Command Line

```bash
# 進入 Web 專案目錄
cd backend/src/MarsShopee.Web

# 執行應用程式
dotnet run

# 或使用 watch 模式（自動重新載入）
dotnet watch run
```

**預設 URLs**:
- HTTPS: `https://localhost:5001`
- HTTP: `http://localhost:5000`

---

## Testing the Application（測試應用程式）

### Step 1: Access Login Page

開啟瀏覽器，前往：`https://localhost:5001/auth/login`

### Step 2: Login with Default Credentials

- **帳號**：`mars`
- **密碼**：`!QAZ2wsx`
- **驗證碼**：輸入頁面上顯示的 6 位數字

### Step 3: Verify Product List

登入成功後，應自動導向商品列表頁面：`https://localhost:5001/products`

若資料庫無商品資料，將顯示「目前無商品資料」訊息。

### Step 4: Add Test Product

1. 點選「新增商品」按鈕
2. 填寫以下資訊：
   - 品名：測試商品
   - 說明：這是測試用的商品說明
   - 上傳圖片：選擇任意 JPG/PNG 圖片（< 5MB）
   - 庫存數量：100
   - 價格：299
   - 存放位置：倉庫 A-1-2
3. 點選「儲存」
4. 驗證商品是否出現在列表中

---

## Running Tests（執行測試）

### Run All Tests

```bash
# 回到專案根目錄
cd backend

# 執行所有測試（單元測試 + 整合測試）
dotnet test

# 產生測試覆蓋率報告
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

### Run Specific Test Project

```bash
# 僅執行單元測試
cd tests/MarsShopee.Tests.Unit
dotnet test

# 僅執行整合測試
cd tests/MarsShopee.Tests.Integration
dotnet test
```

### Run Tests with Visual Studio

1. 開啟 Test Explorer（檢視 → 測試總管）
2. 點選「執行所有測試」按鈕
3. 查看測試結果與覆蓋率

---

## Development Workflow（開發流程）

### 1. Create Feature Branch

```bash
git checkout -b feature/your-feature-name
```

### 2. Make Changes

編輯程式碼、新增功能或修正錯誤。

### 3. Run Linter & Formatter

```bash
# 格式化程式碼（使用 .editorconfig）
dotnet format

# 分析程式碼品質
dotnet build /p:TreatWarningsAsErrors=true
```

### 4. Run Tests

```bash
dotnet test
```

### 5. Commit Changes

```bash
git add .
git commit -m "feat: add product search feature"
```

### 6. Push & Create Pull Request

```bash
git push origin feature/your-feature-name
```

在 GitHub 上建立 Pull Request，等待 Code Review。

---

## Troubleshooting（常見問題排解）

### 問題 1: 資料庫連線失敗

**錯誤訊息**:
```
A network-related or instance-specific error occurred while establishing a connection to SQL Server.
```

**解決方法**:
1. 確認 SQL Server 服務正在執行：
   ```bash
   # Windows Services
   services.msc → 找到 SQL Server (MSSQLSERVER)
   ```
2. 檢查連線字串中的 Server 名稱是否正確
3. 若使用 SQL Server Express，Server 名稱應為 `localhost\SQLEXPRESS`
4. 啟用 TCP/IP 協定（SQL Server Configuration Manager）

### 問題 2: EF Core Migration 失敗

**錯誤訊息**:
```
Unable to resolve service for type 'ApplicationDbContext'
```

**解決方法**:
1. 確認已在 `Program.cs` 中註冊 DbContext：
   ```csharp
   builder.Services.AddDbContext<ApplicationDbContext>(options =>
       options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
   ```
2. 確認 `--startup-project` 參數指向正確的專案

### 問題 3: Session 無法儲存

**現象**:
登入後重新整理頁面，Session 資料遺失。

**解決方法**:
1. 確認已建立 SessionCache 資料表（Step 5）
2. 檢查 `Program.cs` 是否已加入：
   ```csharp
   app.UseSession(); // 必須在 app.UseRouting() 之後
   ```

### 問題 4: 圖片上傳失敗

**錯誤訊息**:
```
The request body is too large.
```

**解決方法**:
1. 在 `Program.cs` 中設定檔案大小限制：
   ```csharp
   builder.Services.Configure<FormOptions>(options =>
   {
       options.MultipartBodyLengthLimit = 5_242_880; // 5MB
   });
   ```
2. 若使用 IIS，需在 `web.config` 中設定：
   ```xml
   <system.webServer>
     <security>
       <requestFiltering>
         <requestLimits maxAllowedContentLength="5242880" />
       </requestFiltering>
     </security>
   </system.webServer>
   ```

### 問題 5: 驗證碼圖片無法顯示

**現象**:
登入頁面的驗證碼圖片顯示為損壞圖示。

**解決方法**:
1. 確認已安裝 `SixLabors.ImageSharp` 套件
2. 檢查 `CaptchaService.GenerateCaptcha()` 是否正確回傳 PNG byte array
3. 確認 Response Content-Type 設定為 `image/png`

---

## Additional Resources（其他資源）

### Official Documentation
- [ASP.NET Core 文件](https://learn.microsoft.com/aspnet/core/)
- [Entity Framework Core 文件](https://learn.microsoft.com/ef/core/)
- [C# 程式設計指南](https://learn.microsoft.com/dotnet/csharp/)

### Project Documentation
- [功能規格](./spec.md)
- [實作計畫](./plan.md)
- [資料模型](./data-model.md)
- [API 規格](./contracts/api-specs.md)

### Useful Commands
```bash
# 列出所有 Migrations
dotnet ef migrations list --project MarsShopee.Infrastructure --startup-project MarsShopee.Web

# 回滾至特定 Migration
dotnet ef database update PreviousMigrationName --project MarsShopee.Infrastructure --startup-project MarsShopee.Web

# 產生 Migration SQL 腳本（不實際執行）
dotnet ef migrations script --project MarsShopee.Infrastructure --startup-project MarsShopee.Web --output migration.sql

# 清除所有 NuGet 快取
dotnet nuget locals all --clear

# 監控檔案變更並自動重新編譯
dotnet watch run --project MarsShopee.Web
```

---

## Next Steps（後續步驟）

1. ✅ 完成開發環境設定
2. ✅ 驗證應用程式可正常執行
3. ✅ 執行測試確保程式碼品質
4. ⏭️ 開始實作功能（參考 [tasks.md](./tasks.md)）
5. ⏭️ 提交 Pull Request 進行 Code Review

---

## Getting Help（取得協助）

若遇到無法解決的問題，請：

1. **查閱文件**：先檢查本文件與 Microsoft 官方文件
2. **搜尋錯誤訊息**：使用 Google 或 Stack Overflow 搜尋錯誤訊息
3. **提出 Issue**：在專案的 GitHub Issues 頁面提出問題
4. **聯絡團隊**：透過 Slack/Teams 聯絡技術團隊

**支援管道**:
- GitHub Issues: [專案 Repository]/issues
- 技術文件: [專案 Repository]/wiki
- 團隊 Slack: #mars-shopee-dev

祝開發順利！🚀
