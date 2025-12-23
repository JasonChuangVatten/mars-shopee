# Implementation Plan: 電商庫存系統

**Branch**: `001-inventory-system` | **Date**: 2025-12-18 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/001-inventory-system/spec.md`

**Note**: This template is filled in by the `/speckit.plan` command. See `.specify/templates/commands/plan.md` for the execution workflow.

## Summary

本專案實作電商庫存管理系統，提供預設帳密登入（含 Captcha 驗證）、商品上架管理、商品列表查詢及售出記錄功能。系統採用 C# .NET 9.0 Web API 開發後端服務，MSSQL Server 作為資料庫，使用 EF Core Code First 工作流程管理資料模型，並採用傳統 Controller 架構實現 RESTful API。

## Technical Context

**Language/Version**: C# .NET 9.0  
**Primary Dependencies**: 
- ASP.NET Core Web API (傳統 Controller 架構，不使用 Minimal APIs)
- Entity Framework Core 9.0 (Code First 工作流程)
- Microsoft.EntityFrameworkCore.SqlServer
- POCO 物件用於 DTO 對應（不使用 AutoMapper）
- SixLabors.ImageSharp（Captcha 圖片生成）✅
- ASP.NET Core Session + SQL Server Distributed Cache（Session 管理）✅
- ASP.NET Core MVC Razor Views（前端技術）✅

**Storage**: 
- MSSQL Server（資料庫）
- 本地檔案系統（商品圖片儲存，資料庫僅記錄檔案路徑）

**Testing**: 
- xUnit（單元測試與整合測試）
- Moq（Mock 框架）
- Microsoft.AspNetCore.Mvc.Testing（API 整合測試）
- Playwright for .NET（E2E 測試）✅

**Target Platform**: Windows Server 或 Linux Server（Docker 容器化部署）

**Project Type**: Web Application（後端 API）

**Performance Goals**: 
- API 回應時間：P50 <200ms, P95 <500ms, P99 <1000ms
- 資料庫查詢時間：<100ms
- 商品列表載入時間：<2 秒（後端分頁，每頁 25 筆）
- 商品詳細資料載入時間：<1 秒

**Constraints**: 
- 不使用 Redis 快取
- 不使用 AutoMapper（使用 POCO 手動對應）
- 不使用 Minimal APIs（使用傳統 Controller）
- 圖片檔案大小限制：5MB
- Session 逾時時間：由 ASP.NET Core 預設值決定
- 單一使用者帳號（無多使用者權限管理）

**Scale/Scope**: 
- 預期使用者：10 人以內（內部管理系統）
- 商品資料量：1000 筆以內
- 並發請求：10 req/s
- 前端介面：登入頁、商品列表頁、商品詳細頁、商品新增/編輯頁

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Phase 0 Review (研究階段)
✅ **All Gates Passed** - 所有技術選型已完成研究，無違反憲法原則

### I. Code Quality Standards
- [x] Code follows naming conventions and SOLID principles - 採用 C# 命名慣例（PascalCase for public, camelCase for private），遵循 SOLID 原則設計 Controllers、Services、Repositories
- [x] Cyclomatic complexity within limits (<10 per function) - 計畫將複雜邏輯拆分為小型 Service 方法，單一方法複雜度不超過 10
- [x] Documentation plan for public APIs defined - 計畫使用 XML 註解標記所有 public API Controllers 與 Service 方法

### II. Testing Standards
- [x] Test strategy defined (unit, integration, E2E) - 已確定使用 xUnit（單元測試）、ASP.NET Core Testing（API 整合測試）、Playwright for .NET（E2E 測試）
- [x] Test-first development approach planned - 計畫在實作功能前先撰寫測試案例
- [x] Minimum 80% coverage target for critical paths - 計畫對登入驗證、商品 CRUD 等關鍵業務邏輯達成 100% 覆蓋率，整體目標 80%+

### III. User Experience Consistency
- [x] Design system compliance verified (if UI components) - 前端使用 ASP.NET Core MVC Razor Views 搭配 Bootstrap 5 框架
- [x] WCAG 2.1 AA accessibility requirements addressed - 計畫實作 keyboard navigation、alt text、適當的 color contrast
- [x] Responsive design approach defined (if applicable) - 使用 Bootstrap 5 Grid System 實現 RWD，支援 mobile、tablet、desktop

### IV. Performance Requirements
- [x] Performance benchmarks defined (API response times, query limits) - 已定義 P50 <200ms, P95 <500ms, P99 <1000ms；資料庫查詢 <100ms
- [x] Monitoring and alerting strategy defined - 計畫使用 Application Insights 或 Serilog 記錄效能指標，設定回應時間警報
- [x] Load testing plan for performance-critical features - 計畫使用 k6 或 JMeter 對商品列表 API 進行負載測試

### V. Documentation & Localization Standards
- [x] All specifications written in Traditional Chinese (zh-TW) - spec.md 已使用繁體中文撰寫
- [x] All plans written in Traditional Chinese (zh-TW) - 本 plan.md 使用繁體中文撰寫
- [x] User-facing documentation uses Traditional Chinese (zh-TW) - quickstart.md、API contracts、data-model 皆使用繁體中文撰寫
- [x] Technical terminology consistency verified - 已維護術語表確保一致性（例如：「商品」、「庫存」、「上架」、「售出」）

### Phase 1 Review (設計階段)
✅ **All Gates Passed** - 資料模型、API Contracts、Quickstart 文件皆已完成，所有設計符合憲法原則

**Post-Design Constitution Check**: 無新增違反項目，所有設計決策符合五大原則

## Project Structure

### Documentation (this feature)

```text
specs/[###-feature]/
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
├── contracts/           # Phase 1 output (/speckit.plan command)
└── tasks.md             # Phase 2 output (/speckit.tasks command - NOT created by /speckit.plan)
```

### Source Code (repository root)

```text
# 選擇方案：Web Application（後端 API + 前端）
backend/
├── src/
│   ├── MarsShopee.Api/               # ASP.NET Core Web API 專案
│   │   ├── Controllers/              # 傳統 Controllers（非 Minimal APIs）
│   │   │   ├── AuthController.cs     # 登入與 Captcha API
│   │   │   └── ProductsController.cs # 商品 CRUD API
│   │   ├── Models/                   # DTO 與 Request/Response 物件
│   │   │   ├── LoginRequest.cs
│   │   │   ├── LoginResponse.cs
│   │   │   ├── ProductDto.cs
│   │   │   └── ProductRequest.cs
│   │   ├── Program.cs                # 應用程式進入點
│   │   └── appsettings.json          # 組態設定
│   ├── MarsShopee.Core/              # 業務邏輯與服務層
│   │   ├── Services/
│   │   │   ├── AuthService.cs        # 登入驗證邏輯
│   │   │   ├── CaptchaService.cs     # Captcha 生成與驗證
│   │   │   └── ProductService.cs     # 商品業務邏輯
│   │   └── Entities/                 # EF Core 實體（Code First）
│   │       ├── User.cs               # 使用者實體
│   │       ├── Product.cs            # 商品實體
│   │       └── Session.cs            # Session 實體（選用）
│   └── MarsShopee.Infrastructure/    # 資料存取與基礎設施
│       ├── Data/
│       │   ├── ApplicationDbContext.cs  # EF Core DbContext
│       │   └── Migrations/              # EF Core 遷移檔案
│       └── Repositories/
│           ├── ProductRepository.cs     # 商品資料存取
│           └── SessionRepository.cs     # Session 資料存取（選用）
└── tests/
    ├── MarsShopee.Tests.Unit/        # 單元測試（xUnit）
    │   ├── Services/
    │   │   ├── AuthServiceTests.cs
    │   │   └── ProductServiceTests.cs
    │   └── Controllers/
    │       └── ProductsControllerTests.cs
    ├── MarsShopee.Tests.Integration/  # 整合測試
    │   ├── Api/
    │   │   ├── AuthApiTests.cs
    │   │   └── ProductsApiTests.cs
    │   └── Data/
    │       └── ProductRepositoryTests.cs
    └── MarsShopee.Tests.E2E/          # E2E 測試（待定工具）
        └── UserJourneys/
            ├── LoginFlowTests.cs
            └── ProductManagementTests.cs

frontend/  # 前端專案（技術堆疊待研究）
├── src/
│   ├── components/                   # UI 元件
│   │   ├── Login/
│   │   │   ├── LoginForm.tsx/cshtml
│   │   │   └── CaptchaImage.tsx/cshtml
│   │   └── Products/
│   │       ├── ProductList.tsx/cshtml
│   │       ├── ProductDetail.tsx/cshtml
│   │       └── ProductForm.tsx/cshtml
│   ├── pages/                        # 頁面路由
│   │   ├── LoginPage.tsx/cshtml
│   │   ├── ProductListPage.tsx/cshtml
│   │   └── ProductDetailPage.tsx/cshtml
│   └── services/                     # API 呼叫服務
│       ├── authService.ts/cs
│       └── productService.ts/cs
└── tests/                            # 前端測試
    └── components/
        └── Login/
            └── LoginForm.test.tsx/cs

wwwroot/                              # 靜態檔案與上傳圖片
└── uploads/
    └── products/                     # 商品圖片儲存目錄
```

**Structure Decision**: 採用 Web Application 架構，後端使用 Clean Architecture 原則分為三層：
- **MarsShopee.Api**：API Controllers 與 HTTP 層
- **MarsShopee.Core**：業務邏輯與 Domain 實體（EF Core Code First）
- **MarsShopee.Infrastructure**：資料存取與外部依賴

前端技術堆疊已確定為 ASP.NET Core MVC Razor Views 搭配 Bootstrap 5（詳見 research.md）。

---

## Phase Execution Summary

### Phase 0: Outline & Research ✅ **COMPLETED**

**Status**: All NEEDS CLARIFICATION items resolved

**Outputs**:
- ✅ `research.md` - 完整技術選型研究報告，涵蓋 7 個研究任務

**Resolved Items**:
1. ✅ Captcha 圖片生成函式庫 → **SixLabors.ImageSharp**
2. ✅ Session 管理機制 → **ASP.NET Core Session + SQL Server Cache**
3. ✅ 圖片上傳與儲存 → **wwwroot/uploads + GUID 檔名**
4. ✅ 前端技術堆疊 → **ASP.NET Core MVC Razor Views + Bootstrap 5**
5. ✅ E2E 測試工具 → **Playwright for .NET**
6. ✅ EF Core 最佳實踐 → **Fluent API + Repository Pattern**
7. ✅ POCO DTO 對應 → **Extension Methods 手動對應**

**Key Decisions**:
- 使用 SixLabors.ImageSharp 生成 Captcha（跨平台、現代化 API）
- Session 儲存於 SQL Server（符合「不使用 Redis」約束）
- 前端採用 MVC Razor Views（與後端整合簡單，適合小型專案）
- 測試工具選擇 Playwright（現代化、穩定、速度快）

---

### Phase 1: Design & Contracts ✅ **COMPLETED**

**Status**: All design artifacts generated

**Outputs**:
- ✅ `data-model.md` - 完整資料模型定義（User、Product、SessionCache 實體）
- ✅ `contracts/api-specs.md` - RESTful API 規格（9 個端點）
- ✅ `quickstart.md` - 開發環境設定指南
- ✅ `.github/agents/copilot-instructions.md` - Agent Context 已更新

**Design Highlights**:

**Data Model**:
- User 實體：支援單一使用者登入（mars / !QAZ2wsx）
- Product 實體：完整商品資訊 + 累加售出記錄
- SessionCache 實體：ASP.NET Core 框架自動管理

**API Contracts**:
- 3 個身份驗證端點：Captcha 生成、登入、登出
- 6 個商品管理端點：列表、詳細、新增、更新、刪除、記錄售出
- 統一回應格式：`{ success, message, data, errors }`

**Architecture**:
- Clean Architecture 三層設計（Api、Core、Infrastructure）
- Repository Pattern + Extension Methods（POCO 對應）
- Session-based Authentication（無 JWT Token）

---

### Phase 2: Tasks Breakdown ⏭️ **NOT STARTED**

**Note**: Phase 2 由 `/speckit.tasks` 命令執行，**不包含在 `/speckit.plan` 命令範圍內**。

**Next Command**: 
```bash
# 產生 tasks.md（工作任務分解）
/speckit.tasks
```

`tasks.md` 將根據本計畫產生詳細的實作任務清單，包含：
- 開發環境設定任務
- 後端實作任務（Controllers、Services、Repositories）
- 前端實作任務（Razor Views、CSS、JavaScript）
- 測試任務（Unit、Integration、E2E）
- 文件任務（API 文件、使用手冊）

---

## Implementation Readiness Checklist

- [x] **Phase 0 完成**：所有技術選型已決定，無 NEEDS CLARIFICATION 項目
- [x] **Phase 1 完成**：資料模型、API 規格、快速開始指南已產生
- [x] **Constitution Check 通過**：所有設計符合五大憲法原則
- [x] **Agent Context 更新**：Copilot 指令檔已包含新技術堆疊
- [ ] **Phase 2 待執行**：需執行 `/speckit.tasks` 產生工作任務清單
- [ ] **Implementation 待開始**：Phase 2 完成後開始實作

---

## Next Steps

1. ✅ **Phase 0 & 1 完成** - 本文件已完整產生
2. ⏭️ **執行 `/speckit.tasks`** - 產生詳細工作任務清單
3. ⏭️ **開始實作** - 根據 `tasks.md` 進行開發
4. ⏭️ **Code Review** - 提交 Pull Request 進行審查
5. ⏭️ **Merge to main** - 審查通過後合併至主分支

---

## Implementation Status Updates

### 2025-12-23: P0 修正整合測試登入問題 ✅

**問題**: 整合測試 AuthControllerTests 失敗

**根本原因**:
1. **API 路由配置錯誤**: 使用 `[Route("api/[controller]")]` 導致路由變成 `/api/authapi` 和 `/api/productsapi`
2. **測試數據庫隔離問題**: 每個請求使用不同的內存數據庫實例
3. **驗證碼測試邏輯錯誤**: 測試使用了測試繞過碼但期望失敗

**解決方案**:
1. ✅ 修正 API 路由配置，使用明確的路由屬性：
   - `AuthApiController`: `[Route("api/auth")]`
   - `ProductsApiController`: `[Route("api/products")]`
2. ✅ 修正 CustomWebApplicationFactory 使用共享的數據庫名稱
3. ✅ 修正驗證碼測試邏輯，使用正確的無效驗證碼
4. ✅ 改進 CaptchaService 在測試模式下的 Session 清理

**測試結果**: 
- ✅ AuthControllerTests: 7/7 通過
- ✅ 所有登入相關測試正常運行

**影響範圍**:
- API 路徑恢復為標準 RESTful 格式：`/api/auth/*` 和 `/api/products/*`
- 前端無需修改（之前在 api-path-audit.md 中的修改需要回退）
- API 文件已更新反映正確路由

**提交**: `3274d73 - fix(tests): P0 - 修正整合測試登入問題`

---

## Reference Documents

| 文件 | 路徑 | 說明 |
|------|------|------|
| 功能規格 | [spec.md](./spec.md) | 使用者故事、需求定義、驗收標準 |
| 實作計畫 | [plan.md](./plan.md) | 本文件 - 技術選型與架構設計 |
| 研究報告 | [research.md](./research.md) | Phase 0 技術選型研究結果 |
| 資料模型 | [data-model.md](./data-model.md) | 實體定義、資料庫結構、Migration 策略 |
| API 規格 | [contracts/api-specs.md](./contracts/api-specs.md) | RESTful API 端點規格 |
| 快速開始 | [quickstart.md](./quickstart.md) | 開發環境設定指南 |
| 憲法文件 | [.specify/memory/constitution.md](../../.specify/memory/constitution.md) | 專案開發原則與品質標準 |
| Agent 指令 | [.github/agents/copilot-instructions.md](../../.github/agents/copilot-instructions.md) | GitHub Copilot 上下文設定 |
| 路徑審計 | [api-path-audit.md](./api-path-audit.md) | API 路徑問題歷史記錄（已過時，參考用） |

---

**Plan Generation Completed**: 2025-12-18  
**Last Updated**: 2025-12-23  
**Status**: ✅ Phase 3 實作中 - P0 登入測試問題已修正  
**Branch**: `001-inventory-system`
