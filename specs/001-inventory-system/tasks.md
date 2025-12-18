# Tasks: 電商庫存系統

**輸入文件**: `/specs/001-inventory-system/` 中的設計文件
**前置條件**: plan.md（必要）、spec.md（必要）、data-model.md、contracts/、research.md、quickstart.md

**語言要求**: 所有任務描述涉及使用者面向內容時，必須考慮繁體中文（zh-TW）需求，遵循憲法原則 V。

**組織方式**: 任務按使用者故事分組，以實現每個故事的獨立實作與測試。

## 格式: `[ID] [P?] [Story] 描述`

- **[P]**: 可平行執行（不同檔案、無依賴關係）
- **[Story]**: 此任務所屬的使用者故事（例如：US1、US2、US3）
- 描述中包含確切的檔案路徑

## 路徑規範

本專案採用 **Web Application** 架構：
- **後端**: `backend/src/` 下的三層架構（MarsShopee.Api、MarsShopee.Core、MarsShopee.Infrastructure）
- **前端**: ASP.NET Core MVC Razor Views（整合於 MarsShopee.Web 專案中）
- **測試**: `backend/tests/` 下的測試專案

---

## Phase 1: Setup（共用基礎設施）

**目的**: 專案初始化與基本結構建立

- [X] T001 建立 .NET 9.0 解決方案結構，包含三層架構專案（MarsShopee.Web、MarsShopee.Core、MarsShopee.Infrastructure）
- [X] T002 在 MarsShopee.Web 專案中安裝 ASP.NET Core Web API 與 MVC 相關 NuGet 套件
- [X] T003 [P] 在 MarsShopee.Infrastructure 專案中安裝 EF Core 相關套件（Microsoft.EntityFrameworkCore.SqlServer、Microsoft.EntityFrameworkCore.Tools）
- [X] T004 [P] 在 MarsShopee.Core 專案中安裝 BCrypt.Net-Next 套件（密碼雜湊）
- [X] T005 [P] 在 MarsShopee.Web 專案中安裝 SixLabors.ImageSharp 與 SixLabors.Fonts（驗證碼生成）
- [X] T006 [P] 在 MarsShopee.Web 專案中安裝 Microsoft.Extensions.Caching.SqlServer（Session 管理）
- [X] T007 [P] 建立測試專案結構（MarsShopee.Tests.Unit、MarsShopee.Tests.Integration、MarsShopee.Tests.E2E）
- [X] T008 [P] 在測試專案中安裝 xUnit、Moq、Microsoft.AspNetCore.Mvc.Testing 套件
- [X] T009 [P] 在 E2E 測試專案中安裝 Microsoft.Playwright 套件並執行 `playwright install`
- [X] T010 [P] 設定 .editorconfig 與 .gitignore 檔案於專案根目錄
- [X] T011 建立 wwwroot/uploads/products 目錄於 MarsShopee.Web 專案中

---

## Phase 2: Foundational（阻塞性前置條件）

**目的**: 所有使用者故事開始前必須完成的核心基礎設施

**⚠️ 關鍵**: 在此階段完成前，任何使用者故事都無法開始

- [ ] T012 建立 ApplicationDbContext 類別於 backend/src/MarsShopee.Infrastructure/Data/ApplicationDbContext.cs
- [ ] T013 在 ApplicationDbContext 中使用 Fluent API 配置 User 實體（含 Seed 資料：mars 帳號）
- [ ] T014 [P] 在 ApplicationDbContext 中使用 Fluent API 配置 Product 實體（含 Check Constraints）
- [ ] T015 [P] 建立 IProductRepository 介面於 backend/src/MarsShopee.Infrastructure/Repositories/IProductRepository.cs
- [ ] T016 [P] 實作 ProductRepository 類別於 backend/src/MarsShopee.Infrastructure/Repositories/ProductRepository.cs
- [ ] T017 建立 EF Core Initial Migration（執行 `dotnet ef migrations add InitialCreate`）
- [ ] T018 建立 SQL Server SessionCache 資料表（執行 `dotnet sql-cache create`）
- [ ] T019 在 MarsShopee.Web/Program.cs 中設定 DbContext、Session、靜態檔案中介軟體
- [ ] T020 [P] 建立統一 API 回應格式類別於 backend/src/MarsShopee.Web/Models/ApiResponse.cs
- [ ] T021 [P] 建立全域例外處理中介軟體於 backend/src/MarsShopee.Web/Middleware/GlobalExceptionHandler.cs
- [ ] T022 建立 ProductExtensions 類別於 backend/src/MarsShopee.Core/Extensions/ProductExtensions.cs（實作 ToDto、ToEntity、UpdateFromRequest 方法）
- [ ] T023 [P] 建立共用 Razor Layout 檔案於 backend/src/MarsShopee.Web/Views/Shared/_Layout.cshtml（含 Bootstrap 5 引用）
- [ ] T024 [P] 建立 Session 驗證 ActionFilter 於 backend/src/MarsShopee.Web/Filters/RequireSessionAttribute.cs

**檢查點**: 基礎建設完成 - 使用者故事實作現在可以平行開始

---

## Phase 3: User Story 1 - 使用者登入系統（Priority: P1）🎯 MVP

**目標**: 實現預設帳號密碼登入，搭配 6 位數字驗證碼驗證，建立 Session 管理機制

**獨立測試**: 使用帳號「mars」、密碼「!QAZ2wsx」及正確的 6 位數字驗證碼登入，成功後應導向商品列表頁面

### User Story 1 實作

- [ ] T025 [P] [US1] 建立 User 實體類別於 backend/src/MarsShopee.Core/Entities/User.cs
- [ ] T026 [P] [US1] 建立 LoginRequest、LoginResponse DTO 於 backend/src/MarsShopee.Web/Models/Auth/
- [ ] T027 [P] [US1] 建立 LoginViewModel 於 backend/src/MarsShopee.Web/Models/Auth/LoginViewModel.cs
- [ ] T028 [US1] 建立 CaptchaService 類別於 backend/src/MarsShopee.Core/Services/CaptchaService.cs（實作驗證碼生成與驗證邏輯）
- [ ] T029 [US1] 在 CaptchaService 中使用 SixLabors.ImageSharp 生成 200x80 PNG 驗證碼圖片
- [ ] T030 [US1] 建立 AuthService 類別於 backend/src/MarsShopee.Core/Services/AuthService.cs（實作登入驗證邏輯）
- [ ] T031 [US1] 在 AuthService 中實作 BCrypt 密碼驗證與 Session 設定邏輯
- [ ] T032 [US1] 建立 AuthController 於 backend/src/MarsShopee.Web/Controllers/AuthController.cs（實作 3 個端點：GET /captcha、POST /login、POST /logout）
- [ ] T033 [US1] 在 AuthController 中實作 GET /api/auth/captcha 端點（回傳 PNG 圖片，Content-Type: image/png）
- [ ] T034 [US1] 在 AuthController 中實作 POST /api/auth/login 端點（驗證帳密與驗證碼，建立 Session）
- [ ] T035 [US1] 在 AuthController 中實作 POST /api/auth/logout 端點（清除 Session）
- [ ] T036 [US1] 建立 Login.cshtml Razor View 於 backend/src/MarsShopee.Web/Views/Auth/Login.cshtml（含驗證碼圖片顯示與刷新按鈕）
- [ ] T037 [US1] 在 Login.cshtml 中實作前端表單驗證（使用 ASP.NET Core Validation）
- [ ] T038 [US1] 在 Login.cshtml 中實作驗證碼刷新 JavaScript 邏輯（點擊重新載入圖片）
- [ ] T039 [US1] 在 AuthController 中加入連續 3 次驗證碼錯誤後自動刷新驗證碼的邏輯
- [ ] T040 [US1] 在 Program.cs 中設定 Session IdleTimeout 為 30 分鐘
- [ ] T041 [US1] 在 Program.cs 中設定 Session Cookie 安全選項（HttpOnly、Secure、SameSite）

### User Story 1 測試任務

- [ ] T041-1 [P] [US1] 撰寫 CaptchaService 單元測試於 backend/tests/MarsShopee.Tests.Unit/Services/CaptchaServiceTests.cs（驗證碼生成、驗證邏輯）
- [ ] T041-2 [P] [US1] 撰寫 AuthService 單元測試於 backend/tests/MarsShopee.Tests.Unit/Services/AuthServiceTests.cs（帳密驗證、BCrypt 邏輯）
- [ ] T041-3 [US1] 撰寫 AuthController 整合測試於 backend/tests/MarsShopee.Tests.Integration/Controllers/AuthControllerTests.cs（API 端點測試）
- [ ] T041-4 [US1] 撰寫登入流程 E2E 測試於 backend/tests/MarsShopee.Tests.E2E/AuthFlowTests.cs（使用 Playwright 測試完整登入流程）

**檢查點**: 此時 User Story 1 應完全可運作且可獨立測試，測試涵蓋率達 80%

---

## Phase 4: User Story 2 - 新增商品上架（Priority: P2）

**目標**: 實現商品上架功能，包含圖片上傳、必填欄位驗證、自動記錄上架時間

**獨立測試**: 登入後點擊「新增商品」，填寫完整商品資訊並上傳圖片，驗證商品成功建立且資料正確儲存

### User Story 2 實作

- [ ] T042 [P] [US2] 建立 Product 實體類別於 backend/src/MarsShopee.Core/Entities/Product.cs
- [ ] T043 [P] [US2] 建立 ProductDto、ProductRequest DTO 於 backend/src/MarsShopee.Web/Models/Products/
- [ ] T044 [P] [US2] 建立 ProductCreateViewModel 於 backend/src/MarsShopee.Web/Models/Products/ProductCreateViewModel.cs
- [ ] T045 [US2] 建立 ProductService 類別於 backend/src/MarsShopee.Core/Services/ProductService.cs（實作商品業務邏輯）
- [ ] T046 [US2] 在 ProductService 中實作圖片上傳邏輯（SaveProductImageAsync 方法，檔名使用 GUID）
- [ ] T047 [US2] 在 ProductService 中實作檔案驗證邏輯（檢查副檔名、MIME Type、檔案大小限制 5MB）
- [ ] T048 [US2] 在 ProductService 中實作 CreateProductAsync 方法（新增商品並自動設定 CreatedAt）
- [ ] T049 [US2] 建立 ProductsController 於 backend/src/MarsShopee.Web/Controllers/ProductsController.cs（套用 RequireSession Filter）
- [ ] T050 [US2] 在 ProductsController 中實作 POST /api/products 端點（接受 multipart/form-data，回傳 201 Created）
- [ ] T051 [US2] 建立 Create.cshtml Razor View 於 backend/src/MarsShopee.Web/Views/Products/Create.cshtml（商品新增表單）
- [ ] T052 [US2] 在 Create.cshtml 中實作必填欄位驗證（使用 Data Annotations 與前端即時驗證）
- [ ] T053 [US2] 在 Create.cshtml 中實作圖片預覽功能（JavaScript 即時顯示上傳的圖片）
- [ ] T054 [US2] 在 Program.cs 中設定 FormOptions.MultipartBodyLengthLimit 為 5MB
- [ ] T055 [US2] 在 ProductDto 中實作欄位對應邏輯（ImagePath → ImageUrl，CreatedAt 格式化為 zh-TW 時間字串）

### User Story 2 測試任務

- [ ] T055-1 [P] [US2] 撰寫 ProductService 單元測試於 backend/tests/MarsShopee.Tests.Unit/Services/ProductServiceTests.cs（CreateProductAsync、圖片上傳邏輯）
- [ ] T055-2 [P] [US2] 撰寫 ProductExtensions 單元測試於 backend/tests/MarsShopee.Tests.Unit/Extensions/ProductExtensionsTests.cs（DTO 對應邏輯）
- [ ] T055-3 [US2] 撰寫 ProductsController 整合測試於 backend/tests/MarsShopee.Tests.Integration/Controllers/ProductsControllerTests.cs（POST /api/products 端點）
- [ ] T055-4 [US2] 撰寫商品上架 E2E 測試於 backend/tests/MarsShopee.Tests.E2E/ProductCreateFlowTests.cs（完整表單填寫與圖片上傳）

**檢查點**: 此時 User Stories 1 和 2 都應獨立可運作，測試涵蓋率達 80%

---

## Phase 5: User Story 3 - 查看商品列表與詳細資料（Priority: P2）

**目標**: 實現商品列表頁面（分頁顯示）與商品詳細資料頁面

**獨立測試**: 登入後查看商品列表，驗證分頁功能正常，點擊任一商品查看完整詳細資料

### User Story 3 實作

- [ ] T056 [P] [US3] 建立 ProductListViewModel 於 backend/src/MarsShopee.Web/Models/Products/ProductListViewModel.cs（含分頁資訊）
- [ ] T057 [P] [US3] 建立 ProductDetailViewModel 於 backend/src/MarsShopee.Web/Models/Products/ProductDetailViewModel.cs
- [ ] T058 [US3] 在 ProductService 中實作 GetPagedProductsAsync 方法（支援分頁與搜尋，預設每頁 25 筆）
- [ ] T059 [US3] 在 ProductService 中實作 GetProductByIdAsync 方法（取得商品完整資料）
- [ ] T060 [US3] 在 ProductsController 中實作 GET /api/products 端點（查詢參數：pageNumber、pageSize、searchTerm）
- [ ] T061 [US3] 在 ProductsController 中實作 GET /api/products/{id} 端點（回傳完整商品資料，含售出記錄）
- [ ] T062 [US3] 建立 Index.cshtml Razor View 於 backend/src/MarsShopee.Web/Views/Products/Index.cshtml（商品列表頁）
- [ ] T063 [US3] 在 Index.cshtml 中實作 5x5 Grid 排版（使用 Bootstrap Grid System）
- [ ] T064 [US3] 在 Index.cshtml 中實作分頁控制項（顯示頁碼、上一頁、下一頁按鈕）
- [ ] T065 [US3] 在 Index.cshtml 中實作商品名稱搜尋功能（搜尋框與送出按鈕）
- [ ] T066 [US3] 在 Index.cshtml 中實作「目前無商品資料」的空狀態顯示
- [ ] T067 [US3] 建立 Details.cshtml Razor View 於 backend/src/MarsShopee.Web/Views/Products/Details.cshtml（商品詳細資料頁面）
- [ ] T068 [US3] 在 Details.cshtml 中顯示所有商品欄位（圖片、品名、說明、庫存、價格、存放位置、時間戳記）
- [ ] T069 [US3] 在 Details.cshtml 中實作售出欄位的條件顯示（若無售出記錄則顯示「尚未售出」）
- [ ] T070 [US3] 在 ProductRepository 中為 Name 欄位建立索引（支援搜尋效能優化）

### User Story 3 測試任務

- [ ] T070-1 [P] [US3] 撰寫 ProductService 單元測試於 backend/tests/MarsShopee.Tests.Unit/Services/ProductServiceTests.cs（GetPagedProductsAsync、GetProductByIdAsync 方法）
- [ ] T070-2 [P] [US3] 撰寫 ProductRepository 單元測試於 backend/tests/MarsShopee.Tests.Unit/Repositories/ProductRepositoryTests.cs（分頁與搜尋邏輯）
- [ ] T070-3 [US3] 撰寫 ProductsController 整合測試於 backend/tests/MarsShopee.Tests.Integration/Controllers/ProductsControllerTests.cs（GET /api/products、GET /api/products/{id} 端點）
- [ ] T070-4 [US3] 撰寫商品列表與商品詳細資料頁面 E2E 測試於 backend/tests/MarsShopee.Tests.E2E/ProductListFlowTests.cs（分頁導覽、搜尋、點擊詳細資料頁面）

**檢查點**: 所有商品查詢功能應獨立可運作，與 US1、US2 無衝突，測試涵蓋率達 80%

---

## Phase 6: User Story 4 - 更新商品資訊（Priority: P3）

**目標**: 實現商品編輯功能，自動記錄修改時間，對已售出商品顯示警告

**獨立測試**: 選擇任一商品進入編輯頁面，修改資訊並儲存，驗證修改時間正確更新

### User Story 4 實作

- [ ] T071 [P] [US4] 建立 ProductEditViewModel 於 backend/src/MarsShopee.Web/Models/Products/ProductEditViewModel.cs
- [ ] T072 [US4] 在 ProductService 中實作 UpdateProductAsync 方法（更新商品並自動設定 UpdatedAt）
- [ ] T073 [US4] 在 ProductService 中實作已售出商品檢查邏輯（HasSoldRecord 屬性判斷）
- [ ] T074 [US4] 在 ProductsController 中實作 PUT /api/products/{id} 端點（接受 multipart/form-data）
- [ ] T075 [US4] 在 PUT 端點中加入已售出商品警告訊息回傳邏輯（warning 欄位）
- [ ] T076 [US4] 建立 Edit.cshtml Razor View 於 backend/src/MarsShopee.Web/Views/Products/Edit.cshtml（商品編輯表單）
- [ ] T077 [US4] 在 Edit.cshtml 中預填現有商品資料（從 ViewModel 載入）
- [ ] T078 [US4] 在 Edit.cshtml 中實作「此商品已有售出記錄」警告橫幅（條件顯示）
- [ ] T079 [US4] 在 Edit.cshtml 中實作圖片變更邏輯（允許保留原圖或上傳新圖）
- [ ] T080 [US4] 在 ProductExtensions.UpdateFromRequest 方法中實作條件性圖片更新邏輯
- [ ] T081 [US4] 在 Details.cshtml 中加入「編輯」按鈕，導向 Edit.cshtml

### User Story 4 測試任務

- [ ] T081-1 [P] [US4] 撰寫 ProductService 單元測試於 backend/tests/MarsShopee.Tests.Unit/Services/ProductServiceTests.cs（UpdateProductAsync、已售出商品檢查邏輯）
- [ ] T081-2 [P] [US4] 撰寫 ProductExtensions 單元測試於 backend/tests/MarsShopee.Tests.Unit/Extensions/ProductExtensionsTests.cs（UpdateFromRequest 方法）
- [ ] T081-3 [US4] 撰寫 ProductsController 整合測試於 backend/tests/MarsShopee.Tests.Integration/Controllers/ProductsControllerTests.cs（PUT /api/products/{id} 端點）
- [ ] T081-4 [US4] 撰寫商品編輯 E2E 測試於 backend/tests/MarsShopee.Tests.E2E/ProductEditFlowTests.cs（編輯流程與已售出警告顯示）

**檢查點**: 商品編輯功能完整可用，不影響其他使用者故事，測試涵蓋率達 80%

---

## Phase 7: User Story 5 - 記錄商品售出資訊（Priority: P3）

**目標**: 實現售出記錄功能（累加模式），自動更新最後售出時間與累計售出數量

**獨立測試**: 選擇任一商品，輸入售出價格與數量，驗證系統正確記錄並在商品詳細資料頁面顯示

### User Story 5 實作

- [ ] T082 [P] [US5] 建立 RecordSaleRequest DTO 於 backend/src/MarsShopee.Web/Models/Products/RecordSaleRequest.cs
- [ ] T083 [P] [US5] 建立 RecordSaleResponse DTO 於 backend/src/MarsShopee.Web/Models/Products/RecordSaleResponse.cs
- [ ] T084 [US5] 在 ProductService 中實作 RecordSaleAsync 方法（累加售出數量，更新最後售出時間與價格）
- [ ] T085 [US5] 在 RecordSaleAsync 方法中實作庫存不足警告邏輯（售出數量 > 庫存數量時回傳 warning）
- [ ] T086 [US5] 在 ProductsController 中實作 POST /api/products/{id}/sales 端點（接受 JSON，回傳累加結果）
- [ ] T087 [US5] 在 Details.cshtml 中加入「記錄售出」按鈕與模態對話框（Modal）
- [ ] T088 [US5] 在售出模態對話框中實作表單（售出數量、售出價格輸入欄位）
- [ ] T089 [US5] 在售出模態對話框中實作即時驗證（正整數、正數驗證）
- [ ] T090 [US5] 實作前端 JavaScript 邏輯呼叫 POST /api/products/{id}/sales（使用 Fetch API 或 jQuery AJAX）
- [ ] T091 [US5] 在 Details.cshtml 中顯示售出記錄資訊（最後售出時間、價格、累計數量）
- [ ] T092 [US5] 在售出成功後顯示庫存不足警告訊息（若 API 回傳 warning 欄位）

### User Story 5 測試任務

- [ ] T092-1 [P] [US5] 撰寫 ProductService 單元測試於 backend/tests/MarsShopee.Tests.Unit/Services/ProductServiceTests.cs（RecordSaleAsync、庫存不足警告邏輯）
- [ ] T092-2 [US5] 撰寫 ProductsController 整合測試於 backend/tests/MarsShopee.Tests.Integration/Controllers/ProductsControllerTests.cs（POST /api/products/{id}/sales 端點）
- [ ] T092-3 [US5] 撰寫售出記錄 E2E 測試於 backend/tests/MarsShopee.Tests.E2E/ProductSaleFlowTests.cs（完整售出流程與累加驗證）

**檢查點**: 所有使用者故事應完整可運作且互相獨立，測試涵蓋率達 80%

---

## Phase 8: 刪除商品功能（額外功能）

**目的**: 實現商品刪除功能（硬刪除）

- [ ] T093 [US4] 在 ProductService 中實作 DeleteProductAsync 方法
- [ ] T094 [US4] 在 ProductsController 中實作 DELETE /api/products/{id} 端點
- [ ] T095 [US4] 在 Details.cshtml 或 Edit.cshtml 中加入「刪除」按鈕
- [ ] T096 [US4] 實作前端刪除確認對話框（JavaScript confirm）
- [ ] T097 [US4] 在刪除商品時一併刪除對應的圖片檔案（File.Delete）

### Phase 8 測試任務

- [ ] T097-1 [P] 撰寫 ProductService 單元測試於 backend/tests/MarsShopee.Tests.Unit/Services/ProductServiceTests.cs（DeleteProductAsync、圖片檔案刪除）
- [ ] T097-2 [P] 撰寫 ProductsController 整合測試於 backend/tests/MarsShopee.Tests.Integration/Controllers/ProductsControllerTests.cs（DELETE /api/products/{id} 端點）
- [ ] T097-3 撰寫商品刪除 E2E 測試於 backend/tests/MarsShopee.Tests.E2E/ProductDeleteFlowTests.cs（刪除流程與確認對話框）

---

## Phase 9: Polish & Cross-Cutting Concerns（最終潤色）

**目的**: 影響多個使用者故事的改進項目

- [ ] T098 [P] 建立 HomeController 與 Index.cshtml（首頁，未登入時導向登入頁）
- [ ] T099 [P] 在 _Layout.cshtml 中加入導覽列（登入後顯示「商品列表」、「新增商品」、「登出」連結）
- [ ] T100 [P] 在所有 Razor Views 中統一套用繁體中文訊息（錯誤訊息、按鈕文字、標籤）
- [ ] T101 [P] 建立 appsettings.Testing.json 設定檔（Captcha:EnableValidation = false，供測試使用）
- [ ] T102 [P] 使用 Serilog 實作結構化日誌記錄（記錄登入、商品操作、錯誤）
- [ ] T103 在 Program.cs 中設定 Application Insights 或 Serilog Sinks（檔案或資料庫）
- [ ] T104 [P] 建立 API 文件（使用 Swagger/OpenAPI）於 MarsShopee.Web 專案
- [ ] T105 [P] 建立 README.md 於專案根目錄（含快速開始連結）
- [ ] T106 實作全域 CSS 樣式於 wwwroot/css/site.css（統一商品卡片、表單樣式）
- [ ] T107 [P] 實作 RWD 響應式設計測試（驗證 mobile、tablet、desktop 佈局）
- [ ] T108 實作 WCAG 2.1 AA 無障礙功能（alt text、keyboard navigation、color contrast）
- [ ] T109 執行 `dotnet format` 格式化所有程式碼
- [ ] T110 執行 quickstart.md 中的所有驗證步驟（確保文件正確性）

### Phase 9 測試任務

- [ ] T110-1 [P] 建立效能測試專案於 backend/tests/MarsShopee.Tests.Performance（使用 BenchmarkDotNet 或 NBomber）
- [ ] T110-2 [P] 撰寫商品列表分頁效能測試（驗證 2 秒內載入要求）
- [ ] T110-3 [P] 撰寫商品詳細資料頁面效能測試（驗證 1 秒內載入要求）
- [ ] T110-4 撰寫登入流程效能測試（驗證 30 秒內完成要求）
- [ ] T110-5 執行所有單元測試並驗證涵蓋率達 80% 以上（使用 `dotnet test --collect:"XPlat Code Coverage"`）
- [ ] T110-6 執行所有整合測試並驗證 API 端點正確性
- [ ] T110-7 執行所有 E2E 測試並驗證使用者流程完整性

---

## Dependencies & Execution Order（依賴關係與執行順序）

### Phase Dependencies（階段依賴）

- **Setup（Phase 1）**: 無依賴 - 可立即開始
- **Foundational（Phase 2）**: 依賴 Setup 完成 - **阻塞所有使用者故事**
- **User Stories（Phase 3+）**: 全部依賴 Foundational 完成
  - 使用者故事可平行進行（若有足夠人力）
  - 或依優先順序循序執行（P1 → P2 → P3）
- **Polish（Final Phase）**: 依賴所有期望完成的使用者故事

### User Story Dependencies（使用者故事依賴）

- **User Story 1（P1）**: Foundational 完成後即可開始 - 無其他故事依賴
- **User Story 2（P2）**: Foundational 完成後即可開始 - 無其他故事依賴（但實務上建議 US1 完成後測試登入功能）
- **User Story 3（P2）**: Foundational 完成後即可開始 - 無強制依賴，但建議 US2 完成後有商品資料可測試
- **User Story 4（P3）**: 需 US3 完成（編輯頁面導向需商品詳細資料頁面），可能與 US5 平行
- **User Story 5（P3）**: 需 US3 完成（售出記錄按鈕位於商品詳細資料頁面），可能與 US4 平行

### Within Each User Story（單一故事內部）

- Models/DTOs → Services → Controllers → Views
- 核心實作 → 整合邏輯 → UI 呈現
- 故事完成後再移至下一個優先權

### Parallel Opportunities（平行執行機會）

- Setup 階段所有標記 [P] 的任務可平行執行
- Foundational 階段所有標記 [P] 的任務可平行執行（Phase 2 內）
- Foundational 完成後，所有使用者故事可平行開始（若團隊容量允許）
- 單一故事內標記 [P] 的任務可平行執行（例如：多個 Models、多個 DTOs）
- 不同使用者故事可由不同團隊成員平行開發

---

## Parallel Example: User Story 1（平行範例：使用者故事 1）

```bash
# 平行建立 User Story 1 的所有 Models/DTOs：
Task: "建立 User 實體類別於 backend/src/MarsShopee.Core/Entities/User.cs"
Task: "建立 LoginRequest、LoginResponse DTO 於 backend/src/MarsShopee.Web/Models/Auth/"
Task: "建立 LoginViewModel 於 backend/src/MarsShopee.Web/Models/Auth/LoginViewModel.cs"

# 等待以上完成後，平行建立 Services：
Task: "建立 CaptchaService 類別於 backend/src/MarsShopee.Core/Services/CaptchaService.cs"
Task: "建立 AuthService 類別於 backend/src/MarsShopee.Core/Services/AuthService.cs"
```

---

## Parallel Example: User Story 2（平行範例：使用者故事 2）

```bash
# 平行建立 User Story 2 的所有 Models/DTOs：
Task: "建立 Product 實體類別於 backend/src/MarsShopee.Core/Entities/Product.cs"
Task: "建立 ProductDto、ProductRequest DTO 於 backend/src/MarsShopee.Web/Models/Products/"
Task: "建立 ProductCreateViewModel 於 backend/src/MarsShopee.Web/Models/Products/ProductCreateViewModel.cs"

# Services 與 Controller 需循序執行（有依賴關係）
```

---

## Implementation Strategy（實作策略）

### MVP First（僅實作 User Story 1）

1. 完成 Phase 1: Setup
2. 完成 Phase 2: Foundational（**關鍵** - 阻塞所有故事）
3. 完成 Phase 3: User Story 1
4. **停止並驗證**: 獨立測試 User Story 1
5. 若就緒，部署/展示

### Incremental Delivery（增量交付）

1. 完成 Setup + Foundational → 基礎建設就緒
2. 新增 User Story 1 → 獨立測試 → 部署/展示（**MVP！**）
3. 新增 User Story 2 → 獨立測試 → 部署/展示
4. 新增 User Story 3 → 獨立測試 → 部署/展示
5. 新增 User Story 4 → 獨立測試 → 部署/展示
6. 新增 User Story 5 → 獨立測試 → 部署/展示
7. 每個故事都增加價值且不破壞先前故事

### Parallel Team Strategy（平行團隊策略）

若有多位開發者：

1. 團隊共同完成 Setup + Foundational
2. Foundational 完成後：
   - 開發者 A: User Story 1（登入）
   - 開發者 B: User Story 2（新增商品）
   - 開發者 C: User Story 3（商品列表）
3. 故事獨立完成並整合

---

## Notes（注意事項）

- **[P] 任務** = 不同檔案、無依賴關係
- **[Story] 標籤** 將任務對應至特定使用者故事，便於追蹤
- 每個使用者故事應可獨立完成與測試
- 每完成一個任務或邏輯群組後進行 commit
- 可在任何檢查點停止以獨立驗證故事
- 避免：模糊的任務、相同檔案衝突、破壞獨立性的跨故事依賴

---

## Summary（總結）

### 任務統計

- **Phase 1（Setup）**: 11 個任務
- **Phase 2（Foundational）**: 13 個任務（**阻塞性**）
- **Phase 3（US1 - 登入）**: 17 個任務 + 4 個測試任務
- **Phase 4（US2 - 新增商品）**: 14 個任務 + 4 個測試任務
- **Phase 5（US3 - 商品列表與詳細）**: 15 個任務 + 4 個測試任務
- **Phase 6（US4 - 更新商品）**: 11 個任務 + 4 個測試任務
- **Phase 7（US5 - 記錄售出）**: 11 個任務 + 3 個測試任務
- **Phase 8（刪除商品）**: 5 個任務 + 3 個測試任務
- **Phase 9（Polish）**: 13 個任務 + 7 個測試任務

**總計**: 137 個任務（110 個實作任務 + 27 個測試任務）

### 每個使用者故事的任務數

- **User Story 1**: 17 個實作任務 + 4 個測試任務
- **User Story 2**: 14 個實作任務 + 4 個測試任務
- **User Story 3**: 15 個實作任務 + 4 個測試任務
- **User Story 4**: 11 個實作任務 + 4 個測試任務
- **User Story 5**: 11 個實作任務 + 3 個測試任務
- **Phase 8（刪除）**: 5 個實作任務 + 3 個測試任務

### 平行執行機會

- Setup 階段：8 個任務可平行
- Foundational 階段：8 個任務可平行
- User Stories（Foundational 後）：5 個故事可平行開發
- 單一故事內：Models/DTOs 通常可平行建立
- 測試任務：單元測試與整合測試可平行撰寫

### 每個故事的獨立測試標準

- **US1**: 正確的帳密與驗證碼可登入並導向主畫面，測試涵蓋率達 80%
- **US2**: 可完整填寫商品資訊並成功上架，測試涵蓋率達 80%
- **US3**: 可查看分頁商品列表並進入商品詳細資料頁面，測試涵蓋率達 80%
- **US4**: 可編輯商品並正確更新修改時間，測試涵蓋率達 80%
- **US5**: 可記錄售出並正確累加數量，測試涵蓋率達 80%

### 建議的 MVP 範圍

**僅 User Story 1（登入功能）** 作為最小可行產品，驗證：
- 技術堆疊可運作（.NET 9.0 + MSSQL + EF Core）
- Session 管理機制正常
- 驗證碼生成與驗證正確
- Razor Views 與 Bootstrap 整合無誤

完成 US1 後即可展示並收集回饋，再決定是否繼續實作 US2-US5。

---

## Format Validation（格式驗證）

✅ **所有任務皆遵循 Checklist 格式**:
- Checkbox: `- [ ]`
- Task ID: T001-T110（循序編號）
- [P] marker: 僅標記可平行任務
- [Story] label: Phase 3-7 的使用者故事任務皆有標記（US1-US5）
- Description: 包含明確的檔案路徑與動作描述

---

**任務清單生成完成**: 2025-12-18  
**狀態**: ✅ 可立即執行  
**分支**: `001-inventory-system`
