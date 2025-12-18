# MarsShopee 電商庫存系統

[![.NET 9.0](https://img.shields.io/badge/.NET-9.0-512BD4)](https://dotnet.microsoft.com/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927)](https://www.microsoft.com/sql-server)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

電商庫存管理系統，提供商品上架、庫存管理、售出記錄等功能。

## 功能特色

- 🔐 **使用者登入** - 帳號密碼驗證搭配 6 位數字驗證碼
- 📦 **商品管理** - 新增、編輯、刪除商品資訊
- 📊 **庫存追蹤** - 即時庫存數量與存放位置管理
- 💰 **售出記錄** - 記錄商品售出數量、價格與時間
- 🔍 **搜尋功能** - 快速搜尋商品名稱
- 📱 **響應式設計** - 支援桌面、平板、手機裝置

## 技術架構

- **後端框架**: ASP.NET Core 9.0 (MVC + Web API)
- **資料庫**: Microsoft SQL Server 2022
- **ORM**: Entity Framework Core 9.0
- **前端**: Razor Views + Bootstrap 5
- **圖片處理**: SixLabors.ImageSharp
- **測試框架**: xUnit + Moq + Playwright

## 快速開始

完整的開發環境設定指南請參考：
👉 [QuickStart Guide](specs/001-inventory-system/quickstart.md)

### 快速設定步驟

```bash
# 1. 安裝依賴套件
cd backend
dotnet restore

# 2. 更新資料庫
cd src/MarsShopee.Web
dotnet ef database update

# 3. 執行應用程式
dotnet run

# 4. 開啟瀏覽器
# 訪問 https://localhost:5001
```

### 預設帳號

- **帳號**: mars
- **密碼**: !QAZ2wsx
- **驗證碼**: 6 位數字圖片驗證碼

## 專案結構

```
mars-shopee/
├── backend/
│   ├── src/
│   │   ├── MarsShopee.Web/          # Web API + MVC Views
│   │   ├── MarsShopee.Core/         # 核心業務邏輯
│   │   └── MarsShopee.Infrastructure/ # 資料存取層
│   └── tests/
│       ├── MarsShopee.Tests.Unit/       # 單元測試
│       ├── MarsShopee.Tests.Integration/ # 整合測試
│       └── MarsShopee.Tests.E2E/        # E2E 測試
└── specs/
    └── 001-inventory-system/        # 功能規格文件
```

## 開發指南

### 執行測試

```bash
# 執行所有測試
dotnet test

# 執行單元測試
dotnet test backend/tests/MarsShopee.Tests.Unit/

# 執行整合測試
dotnet test backend/tests/MarsShopee.Tests.Integration/

# 執行 E2E 測試
dotnet test backend/tests/MarsShopee.Tests.E2E/

# 測試覆蓋率報告
dotnet test --collect:"XPlat Code Coverage"
```

### 程式碼格式化

```bash
# 格式化所有程式碼
dotnet format
```

### 資料庫遷移

```bash
# 新增遷移
dotnet ef migrations add <MigrationName>

# 更新資料庫
dotnet ef database update

# 回滾遷移
dotnet ef database update <PreviousMigrationName>
```

## API 文件

應用程式啟動後，可透過以下網址查看 API 文件：
- Swagger UI: `https://localhost:5001/swagger`

## 主要 API 端點

### 認證
- `GET /api/auth/captcha` - 取得驗證碼圖片
- `POST /api/auth/login` - 使用者登入
- `POST /api/auth/logout` - 使用者登出

### 商品
- `GET /api/products` - 取得商品列表（分頁 + 搜尋）
- `GET /api/products/{id}` - 取得商品詳細資料
- `POST /api/products` - 新增商品
- `PUT /api/products/{id}` - 更新商品
- `DELETE /api/products/{id}` - 刪除商品
- `POST /api/products/{id}/sales` - 記錄商品售出

## 貢獻指南

1. Fork 本專案
2. 建立功能分支 (`git checkout -b feature/AmazingFeature`)
3. 提交變更 (`git commit -m 'Add some AmazingFeature'`)
4. 推送至分支 (`git push origin feature/AmazingFeature`)
5. 開啟 Pull Request

## 授權

本專案採用 MIT 授權條款 - 詳見 [LICENSE](LICENSE) 檔案

## 聯絡資訊

- **專案維護者**: Mars Team
- **Email**: support@marsshopee.com
- **問題回報**: [GitHub Issues](https://github.com/your-org/mars-shopee/issues)

## 致謝

- [ASP.NET Core](https://docs.microsoft.com/aspnet/core)
- [Entity Framework Core](https://docs.microsoft.com/ef/core)
- [Bootstrap](https://getbootstrap.com)
- [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp)
