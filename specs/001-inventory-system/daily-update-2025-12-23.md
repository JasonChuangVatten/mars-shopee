# 每日更新報告 (2025-12-23)

**日期**: 2025-12-23 14:37 (GMT+8)  
**分支**: `001-inventory-system`  
**狀態**: 🟡 進行中

---

## 📊 完成的工作

### ✅ P0: 修正整合測試登入問題 (已完成)

**提交**: `3274d73`

**修正內容**:
1. 修正 API 路由配置
   - `AuthApiController`: 使用明確路由 `[Route("api/auth")]`
   - `ProductsApiController`: 使用明確路由 `[Route("api/products")]`

2. 修正測試數據庫共享問題
   - CustomWebApplicationFactory 使用靜態共享數據庫名稱
   - 確保所有測試使用同一個內存數據庫實例

3. 修正驗證碼測試邏輯
   - 使用正確的無效驗證碼 (999999)
   - 改進測試繞過模式下的 Session 清理

**測試結果**:
- ✅ AuthControllerTests: 7/7 通過

---

### ✅ P2: 更新 API 文件和修正前端視圖路徑 (已完成)

**提交**: `0bb6818`

**完成內容**:
1. 更新 API 規格文件
   - `contracts/api-specs.md`: 添加變更說明和更新日期
   - 確認所有路由為標準 RESTful 格式

2. 更新實作計畫
   - `plan.md`: 添加實作狀態更新章節
   - 記錄 P0 修正內容和解決方案

3. 創建詳細修正報告
   - `api-route-fix-2025-12-23.md`: 完整的問題分析與解決方案文檔

4. 修正前端視圖 API 路徑
   - `Views/Auth/Login.cshtml`: `/api/authapi/*` → `/api/auth/*`
   - `Views/Products/*.cshtml`: `/api/productsapi/*` → `/api/products/*`

**驗證結果**:
- ✅ 所有視圖中的 API 路徑已同步
- ✅ 無殘留舊路徑

---

## 🟡 進行中的工作

### P1: 更新整合測試 API 路徑 (部分完成)

**當前狀態**:
- ✅ AuthControllerTests: 7/7 通過
- ⚠️ ProductsControllerTests: 15/37 通過，22 失敗

**主要問題**:
所有 ProductsControllerTests 失敗都是因為返回 `401 Unauthorized`，而不是預期的狀態碼。

**根本原因分析**:
測試中的 `GetAuthenticatedClientAsync()` 方法創建了新的 HttpClient 並執行登入，但似乎登入的 Session 沒有正確保持。

**失敗的測試類型**:
1. 需要身份驗證的測試返回 401
   - `PostProduct_WithoutImage_ShouldReturnBadRequest`
   - `PostProduct_WithInvalidImageFormat_ShouldReturnBadRequest`
   - `PostProduct_WithValidData_ShouldReturnCreated`
   - 等等...

**成功的測試**:
- `PostProduct_WithoutAuthentication_ShouldReturnUnauthorized` ✅
- `DeleteProduct_WithoutAuthentication_ShouldReturnUnauthorized` ✅
- 等等 (測試預期 401 的案例)

---

## 🔍 待調查問題

### 問題 1: ProductsControllerTests 登入失敗

**觀察**:
```csharp
private async Task<HttpClient> GetAuthenticatedClientAsync()
{
    var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    await client.GetAsync("/api/auth/captcha");
    
    var loginRequest = new
    {
        username = "mars",
        password = "!QAZ2wsx",
        captchaCode = "000000" // Using test bypass
    };

    var response = await client.PostAsJsonAsync("/api/auth/login", loginRequest);
    response.EnsureSuccessStatusCode(); // 這裡沒有拋出異常，說明登入成功
    
    return client;
}
```

**已驗證的事實**:
1. ✅ AuthControllerTests 中使用完全相同的登入方式，測試通過
2. ✅ 登入 API `/api/auth/login` 路徑正確
3. ✅ `response.EnsureSuccessStatusCode()` 沒有拋出異常
4. ❌ 但後續 API 調用仍然返回 401

**可能的原因**:
1. Session Cookie 配置問題
   - 可能 Cookie 的 Domain 或 Path 不匹配
   - 可能 SameSite 或 Secure 設置影響測試

2. 測試執行順序問題
   - 不同測試類共享同一個 Factory
   - 可能存在狀態污染

3. CustomWebApplicationFactory 配置問題
   - Session middleware 配置
   - Cookie 配置

---

## 📋 當前測試狀態總結

### 整合測試總體情況

```
總計: 44 個測試
成功: 15 個
失敗: 29 個
跳過: 0 個
```

### 按測試類別分組

#### AuthControllerTests: 7/7 ✅
- GetCaptcha_ShouldReturnPngImage ✅
- Login_WithInvalidModelState_ShouldReturnBadRequest ✅
- Login_WithInvalidCaptcha_ShouldReturnBadRequest ✅
- Login_WithInvalidCredentials_ShouldReturnUnauthorized ✅
- Login_WithValidCredentials_ShouldReturnSuccess ✅
- Logout_ShouldReturnSuccess ✅
- GetCaptcha_AfterThreeFailedAttempts_ShouldGenerateNewCaptcha ✅

#### ProductsControllerTests: 15/37 ⚠️

**成功的測試** (15個 - 主要是測試 401 的案例):
- PostProduct_WithoutAuthentication_ShouldReturnUnauthorized ✅
- PutProduct_WithoutAuthentication_ShouldReturnUnauthorized ✅
- PostSale_WithoutAuthentication_ShouldReturnUnauthorized ✅
- GetProducts_WithoutAuthentication_ShouldReturnUnauthorized ✅
- GetProductById_WithoutAuthentication_ShouldReturnUnauthorized ✅
- DeleteProduct_WithoutAuthentication_ShouldReturnUnauthorized ✅
- ... (其他預期 401 的測試)

**失敗的測試** (22個 - 需要身份驗證但返回 401):
- PostProduct_WithValidData_ShouldReturnCreated ❌
- PostProduct_WithoutImage_ShouldReturnBadRequest ❌
- PostProduct_WithInvalidImageFormat_ShouldReturnBadRequest ❌
- PutProduct_WithValidData_ShouldReturnSuccess ❌
- PutProduct_WithNewImage_ShouldUpdateImage ❌
- PostSale_WithValidData_ShouldReturnSuccess ❌
- GetProducts_WithDefaultParameters_ShouldReturnPagedResults ❌
- GetProductById_WithValidId_ShouldReturnProduct ❌
- DeleteProduct_WithValidId_ShouldReturnSuccess ❌
- ... (其他需要身份驗證的測試)

---

## 🎯 下一步行動

### 選項 A: 深入調查 Session 問題 (建議)

**步驟**:
1. 在 `GetAuthenticatedClientAsync()` 中添加調試輸出
   - 檢查登入響應的詳細內容
   - 驗證 Cookie 是否正確設置

2. 檢查 CustomWebApplicationFactory 的 Session 配置
   - 對比 Testing 環境和 Development 環境的差異
   - 確認 Session Cookie 設置

3. 嘗試在單個測試中驗證
   - 創建一個簡單的測試：登入 → 立即調用受保護的 API
   - 確認是否是測試設計的問題

### 選項 B: 暫時跳過並繼續 P3 (不建議)

如果 Session 問題太複雜，可以：
1. 標記失敗的測試為 `Skip`
2. 創建 Issue 記錄問題
3. 繼續執行 P3 (E2E 測試和效能測試)

### 選項 C: 重構測試方法 (替代方案)

考慮不使用 Session，而是：
1. 直接在測試中設置 Session
2. 或使用測試專用的身份驗證繞過機制

---

## 📝 建議的立即行動

1. **優先級最高**: 調查 ProductsControllerTests 的登入問題
   - 添加詳細日誌
   - 驗證 Session Cookie 是否正確傳遞
   - 檢查 CustomWebApplicationFactory 配置

2. **完成後**: 更新整合測試文檔
   - 記錄解決方案
   - 更新測試最佳實踐

3. **最後**: 執行 P3 任務
   - E2E 測試
   - 效能測試

---

## 📊 Git 提交歷史

### 最近的提交

1. **0bb6818** - `docs: P2 - 更新 API 文件和修正前端視圖路徑`
   - 更新 API 規格文件
   - 修正所有前端視圖的 API 路徑
   - 創建詳細的修正報告

2. **3274d73** - `fix(tests): P0 - 修正整合測試登入問題`
   - 修正 API 路由配置
   - 修正測試數據庫共享問題
   - 修正驗證碼測試邏輯

---

## 🗂️ 文件清單

### 新增的文件
- `specs/001-inventory-system/api-route-fix-2025-12-23.md` - API 路由修正報告
- `specs/001-inventory-system/daily-update-2025-12-23.md` - 本報告

### 修改的文件
- `specs/001-inventory-system/contracts/api-specs.md` - 更新 API 路由說明
- `specs/001-inventory-system/plan.md` - 添加實作狀態更新
- `backend/src/MarsShopee.Web/Controllers/AuthApiController.cs` - 路由修正
- `backend/src/MarsShopee.Web/Controllers/ProductsApiController.cs` - 路由修正
- `backend/src/MarsShopee.Core/Services/CaptchaService.cs` - 改進 Session 清理
- `backend/tests/MarsShopee.Tests.Integration/CustomWebApplicationFactory.cs` - 共享數據庫
- `backend/tests/MarsShopee.Tests.Integration/Controllers/AuthControllerTests.cs` - 測試邏輯修正
- `backend/src/MarsShopee.Web/Views/Auth/Login.cshtml` - API 路徑修正
- `backend/src/MarsShopee.Web/Views/Products/*.cshtml` - API 路徑修正

---

## 💡 學習點

1. **API 路由設計**: 使用明確的 `[Route]` 屬性比依賴控制器名稱更可靠
2. **測試隔離**: 共享的內存數據庫需要仔細管理以避免測試間的狀態污染
3. **文檔重要性**: 詳細的問題記錄有助於未來的調試和知識傳承

---

**報告產生時間**: 2025-12-23 14:37 GMT+8  
**下次更新**: 解決 ProductsControllerTests 問題後  
**負責人**: AI Assistant  
**狀態**: 🟡 等待調查 Session 問題
