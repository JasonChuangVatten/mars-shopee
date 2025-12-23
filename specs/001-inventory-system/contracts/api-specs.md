# API Contracts: 電商庫存系統

**Feature**: 001-inventory-system  
**Date**: 2025-12-23 (Updated)  
**Architecture**: RESTful API  
**Format**: JSON  
**Framework**: ASP.NET Core 9.0 Web API (傳統 Controllers)

**最後更新**: 2025-12-23 - 修正 API 路由配置

---

## Overview

本文件定義電商庫存系統的所有 API 端點規格，包含請求格式、回應格式、狀態碼與錯誤處理。所有 API 遵循 RESTful 設計原則，使用 JSON 格式傳輸資料。

**Base URL**: `https://localhost:5001/api` (開發環境)

**Authentication**: Session-based（登入後透過 Cookie 維持狀態）

**重要變更**: 
- 2025-12-23: 修正控制器路由配置，使用明確的 `[Route]` 屬性
- API 路徑保持標準 RESTful 格式：`/api/auth/*` 和 `/api/products/*`
- 不再依賴控制器名稱自動生成路由

---

## Authentication APIs

### 1. 取得驗證碼圖片

**Endpoint**: `GET /api/auth/captcha`

**描述**: 產生並回傳一組 6 位數字驗證碼圖片，驗證碼儲存於 server-side session。

**Authentication**: None

**Request Headers**:
```
Accept: image/png
```

**Response**:
- **Status Code**: 200 OK
- **Content-Type**: `image/png`
- **Body**: PNG 圖片 binary data

**Behavior**:
- 每次請求產生新的驗證碼
- 驗證碼儲存於 Session（key: `CaptchaCode`）
- 圖片尺寸：200x80 pixels
- 連續錯誤 3 次後，前端應重新呼叫此 API 刷新驗證碼

**Example Request**:
```http
GET /api/auth/captcha HTTP/1.1
Host: localhost:5001
Accept: image/png
```

**Example Response**:
```
HTTP/1.1 200 OK
Content-Type: image/png
Content-Length: 4523

[PNG binary data]
```

---

### 2. 使用者登入

**Endpoint**: `POST /api/auth/login`

**描述**: 驗證使用者帳號、密碼與驗證碼，成功後建立 Session。

**Authentication**: None

**Request Headers**:
```
Content-Type: application/json
```

**Request Body**:
```json
{
  "username": "mars",
  "password": "!QAZ2wsx",
  "captchaCode": "123456"
}
```

**Request Schema**:
| 欄位 | 型別 | 必填 | 說明 |
|-----|------|------|------|
| username | string | ✅ | 使用者帳號（固定為 "mars"） |
| password | string | ✅ | 使用者密碼（固定為 "!QAZ2wsx"） |
| captchaCode | string | ✅ | 6 位數字驗證碼 |

**Response - Success**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "登入成功",
  "data": {
    "userId": 1,
    "username": "mars"
  }
}
```

**Response - Failure (帳密錯誤)**:
- **Status Code**: 401 Unauthorized
- **Body**:
```json
{
  "success": false,
  "message": "帳號或密碼錯誤",
  "errors": null
}
```

**Response - Failure (驗證碼錯誤)**:
- **Status Code**: 400 Bad Request
- **Body**:
```json
{
  "success": false,
  "message": "驗證碼錯誤",
  "errors": {
    "captchaCode": ["驗證碼不正確，請重新輸入"]
  }
}
```

**Response - Failure (驗證失敗)**:
- **Status Code**: 400 Bad Request
- **Body**:
```json
{
  "success": false,
  "message": "請求驗證失敗",
  "errors": {
    "username": ["帳號為必填欄位"],
    "password": ["密碼為必填欄位"],
    "captchaCode": ["驗證碼為必填欄位"]
  }
}
```

**Behavior**:
- 驗證成功後設定 Session：`UserId`, `Username`
- 驗證碼驗證後立即清除（防止重複使用）
- Session 逾時時間：30 分鐘（idle timeout）

**Example Request**:
```http
POST /api/auth/login HTTP/1.1
Host: localhost:5001
Content-Type: application/json

{
  "username": "mars",
  "password": "!QAZ2wsx",
  "captchaCode": "789012"
}
```

---

### 3. 使用者登出

**Endpoint**: `POST /api/auth/logout`

**描述**: 清除使用者 Session，登出系統。

**Authentication**: Required (Session)

**Request**: 無 Body

**Response - Success**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "登出成功"
}
```

**Example Request**:
```http
POST /api/auth/logout HTTP/1.1
Host: localhost:5001
Cookie: .AspNetCore.Session=CfDJ8...
```

---

## Product Management APIs

### 4. 取得商品列表（分頁）

**Endpoint**: `GET /api/products`

**描述**: 取得商品列表，支援分頁與搜尋。

**Authentication**: Required (Session)

**Query Parameters**:
| 參數 | 型別 | 必填 | 預設值 | 說明 |
|-----|------|------|--------|------|
| pageNumber | int | ❌ | 1 | 頁碼（從 1 開始） |
| pageSize | int | ❌ | 25 | 每頁筆數（固定 25，5x5 排列） |
| searchTerm | string | ❌ | null | 商品名稱搜尋關鍵字 |

**Response - Success**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "查詢成功",
  "data": {
    "items": [
      {
        "id": 1,
        "name": "商品 A",
        "stockQuantity": 100,
        "price": 299.00,
        "imageUrl": "/uploads/products/3fa85f64-5717-4562-b3fc-2c963f66afa6.jpg",
        "detailUrl": "/products/1"
      },
      {
        "id": 2,
        "name": "商品 B",
        "stockQuantity": 50,
        "price": 499.00,
        "imageUrl": "/uploads/products/7c9e6679-7425-40de-944b-e07fc1f90ae7.png",
        "detailUrl": "/products/2"
      }
    ],
    "pageNumber": 1,
    "pageSize": 25,
    "totalPages": 4,
    "totalCount": 87
  }
}
```

**Response - Empty List**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "查詢成功",
  "data": {
    "items": [],
    "pageNumber": 1,
    "pageSize": 25,
    "totalPages": 0,
    "totalCount": 0
  }
}
```

**Response - Unauthorized**:
- **Status Code**: 401 Unauthorized
- **Body**:
```json
{
  "success": false,
  "message": "請先登入系統"
}
```

**Example Request**:
```http
GET /api/products?pageNumber=2&searchTerm=筆記本 HTTP/1.1
Host: localhost:5001
Cookie: .AspNetCore.Session=CfDJ8...
```

---

### 5. 取得商品詳細資料

**Endpoint**: `GET /api/products/{id}`

**描述**: 取得指定商品的完整資訊。

**Authentication**: Required (Session)

**Path Parameters**:
| 參數 | 型別 | 必填 | 說明 |
|-----|------|------|------|
| id | int | ✅ | 商品 ID |

**Response - Success**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "查詢成功",
  "data": {
    "id": 1,
    "name": "商品 A",
    "description": "這是商品 A 的詳細說明文字",
    "imageUrl": "/uploads/products/3fa85f64-5717-4562-b3fc-2c963f66afa6.jpg",
    "stockQuantity": 100,
    "price": 299.00,
    "storageLocation": "倉庫 A 架 1-2-3",
    "createdAt": "2025-01-15 10:30:00",
    "updatedAt": "2025-01-20 14:25:00",
    "lastSoldAt": "2025-01-22 09:15:00",
    "lastSoldPrice": 289.00,
    "totalSoldQuantity": 15,
    "hasSoldRecord": true
  }
}
```

**Response - Not Found**:
- **Status Code**: 404 Not Found
- **Body**:
```json
{
  "success": false,
  "message": "找不到指定的商品"
}
```

**Example Request**:
```http
GET /api/products/1 HTTP/1.1
Host: localhost:5001
Cookie: .AspNetCore.Session=CfDJ8...
```

---

### 6. 新增商品

**Endpoint**: `POST /api/products`

**描述**: 新增一筆商品資料。

**Authentication**: Required (Session)

**Request Headers**:
```
Content-Type: multipart/form-data
```

**Request Body (FormData)**:
| 欄位 | 型別 | 必填 | 說明 |
|-----|------|------|------|
| name | string | ✅ | 商品名稱（最多 200 字元） |
| description | string | ❌ | 商品說明（最多 2000 字元） |
| image | file | ✅ | 商品圖片（JPG/PNG/GIF，最大 5MB） |
| stockQuantity | int | ✅ | 庫存數量（非負整數） |
| price | decimal | ✅ | 商品售價（正數，精確度 2 位） |
| storageLocation | string | ✅ | 存放位置（最多 100 字元） |

**Response - Success**:
- **Status Code**: 201 Created
- **Headers**: `Location: /api/products/123`
- **Body**:
```json
{
  "success": true,
  "message": "商品上架成功",
  "data": {
    "id": 123,
    "name": "新商品",
    "imageUrl": "/uploads/products/8d3e5f70-9876-1234-abcd-3e14f6a7b8c9.jpg"
  }
}
```

**Response - Validation Error**:
- **Status Code**: 400 Bad Request
- **Body**:
```json
{
  "success": false,
  "message": "請求驗證失敗",
  "errors": {
    "name": ["商品名稱為必填欄位"],
    "image": ["請上傳商品圖片"],
    "price": ["商品售價必須大於 0"]
  }
}
```

**Response - Image Upload Error**:
- **Status Code**: 400 Bad Request
- **Body**:
```json
{
  "success": false,
  "message": "圖片上傳失敗",
  "errors": {
    "image": ["圖片檔案不可超過 5MB"]
  }
}
```

**Example Request**:
```http
POST /api/products HTTP/1.1
Host: localhost:5001
Cookie: .AspNetCore.Session=CfDJ8...
Content-Type: multipart/form-data; boundary=----WebKitFormBoundary7MA4YWxkTrZu0gW

------WebKitFormBoundary7MA4YWxkTrZu0gW
Content-Disposition: form-data; name="name"

測試商品
------WebKitFormBoundary7MA4YWxkTrZu0gW
Content-Disposition: form-data; name="image"; filename="product.jpg"
Content-Type: image/jpeg

[binary data]
------WebKitFormBoundary7MA4YWxkTrZu0gW--
```

---

### 7. 更新商品資料

**Endpoint**: `PUT /api/products/{id}`

**描述**: 更新指定商品的資料，自動記錄修改時間。

**Authentication**: Required (Session)

**Path Parameters**:
| 參數 | 型別 | 必填 | 說明 |
|-----|------|------|------|
| id | int | ✅ | 商品 ID |

**Request Headers**:
```
Content-Type: multipart/form-data
```

**Request Body (FormData)**:
| 欄位 | 型別 | 必填 | 說明 |
|-----|------|------|------|
| name | string | ✅ | 商品名稱 |
| description | string | ❌ | 商品說明 |
| image | file | ❌ | 新的商品圖片（若不上傳則保留原圖） |
| stockQuantity | int | ✅ | 庫存數量 |
| price | decimal | ✅ | 商品售價 |
| storageLocation | string | ✅ | 存放位置 |

**Response - Success**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "商品資料更新成功",
  "data": {
    "id": 1,
    "updatedAt": "2025-01-25 16:45:00"
  }
}
```

**Response - With Warning (已有售出記錄)**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "商品資料更新成功",
  "warning": "此商品已有售出記錄，修改可能影響銷售統計",
  "data": {
    "id": 1,
    "updatedAt": "2025-01-25 16:45:00"
  }
}
```

**Response - Not Found**:
- **Status Code**: 404 Not Found
- **Body**:
```json
{
  "success": false,
  "message": "找不到指定的商品"
}
```

**Example Request**:
```http
PUT /api/products/1 HTTP/1.1
Host: localhost:5001
Cookie: .AspNetCore.Session=CfDJ8...
Content-Type: multipart/form-data

[FormData 內容同新增商品]
```

---

### 8. 刪除商品

**Endpoint**: `DELETE /api/products/{id}`

**描述**: 刪除指定商品（硬刪除，資料將永久移除）。

**Authentication**: Required (Session)

**Path Parameters**:
| 參數 | 型別 | 必填 | 說明 |
|-----|------|------|------|
| id | int | ✅ | 商品 ID |

**Response - Success**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "商品已刪除"
}
```

**Response - Not Found**:
- **Status Code**: 404 Not Found
- **Body**:
```json
{
  "success": false,
  "message": "找不到指定的商品"
}
```

**Example Request**:
```http
DELETE /api/products/1 HTTP/1.1
Host: localhost:5001
Cookie: .AspNetCore.Session=CfDJ8...
```

---

### 9. 記錄商品售出

**Endpoint**: `POST /api/products/{id}/sales`

**描述**: 記錄商品售出資訊，採累加模式更新售出數量與最後售出時間。

**Authentication**: Required (Session)

**Path Parameters**:
| 參數 | 型別 | 必填 | 說明 |
|-----|------|------|------|
| id | int | ✅ | 商品 ID |

**Request Headers**:
```
Content-Type: application/json
```

**Request Body**:
```json
{
  "soldQuantity": 5,
  "soldPrice": 289.00
}
```

**Request Schema**:
| 欄位 | 型別 | 必填 | 說明 |
|-----|------|------|------|
| soldQuantity | int | ✅ | 售出數量（正整數） |
| soldPrice | decimal | ✅ | 售出價格（正數） |

**Response - Success**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "售出記錄已更新",
  "data": {
    "productId": 1,
    "lastSoldAt": "2025-01-25 17:30:00",
    "lastSoldPrice": 289.00,
    "totalSoldQuantity": 20
  }
}
```

**Response - Validation Error**:
- **Status Code**: 400 Bad Request
- **Body**:
```json
{
  "success": false,
  "message": "請求驗證失敗",
  "errors": {
    "soldQuantity": ["售出數量必須大於 0"],
    "soldPrice": ["售出價格必須大於 0"]
  }
}
```

**Response - Stock Warning**:
- **Status Code**: 200 OK
- **Body**:
```json
{
  "success": true,
  "message": "售出記錄已更新",
  "warning": "售出數量 (5) 大於目前庫存 (3)，請注意庫存不足",
  "data": {
    "productId": 1,
    "lastSoldAt": "2025-01-25 17:30:00",
    "lastSoldPrice": 289.00,
    "totalSoldQuantity": 20
  }
}
```

**Example Request**:
```http
POST /api/products/1/sales HTTP/1.1
Host: localhost:5001
Cookie: .AspNetCore.Session=CfDJ8...
Content-Type: application/json

{
  "soldQuantity": 5,
  "soldPrice": 289.00
}
```

---

## Common Response Format

所有 API 回應統一使用以下格式：

### Success Response
```json
{
  "success": true,
  "message": "操作成功訊息",
  "data": { /* 回應資料 */ },
  "warning": "警告訊息（選用）"
}
```

### Error Response
```json
{
  "success": false,
  "message": "錯誤訊息",
  "errors": {
    "field1": ["錯誤說明 1", "錯誤說明 2"],
    "field2": ["錯誤說明 3"]
  }
}
```

---

## HTTP Status Codes

| 狀態碼 | 說明 | 使用情境 |
|--------|------|---------|
| 200 OK | 請求成功 | GET, PUT, DELETE 成功 |
| 201 Created | 資源建立成功 | POST 新增商品成功 |
| 400 Bad Request | 請求格式錯誤或驗證失敗 | 必填欄位缺失、資料格式錯誤 |
| 401 Unauthorized | 未授權（未登入或 Session 過期） | 需登入但未提供有效 Session |
| 404 Not Found | 資源不存在 | 查詢不存在的商品 ID |
| 500 Internal Server Error | 伺服器內部錯誤 | 資料庫連線失敗、未預期的例外 |

---

## Error Handling

### Global Exception Handler
```csharp
// Middleware 統一處理錯誤回應
app.UseExceptionHandler("/error");

app.Map("/error", (HttpContext context) =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var statusCode = exception switch
    {
        NotFoundException => 404,
        ValidationException => 400,
        UnauthorizedException => 401,
        _ => 500
    };
    
    return Results.Json(new
    {
        success = false,
        message = exception?.Message ?? "系統發生錯誤",
        errors = (object?)null
    }, statusCode: statusCode);
});
```

---

## Security Considerations

1. **Session Cookie 設定**:
   - `HttpOnly = true`（防止 XSS 攻擊）
   - `Secure = true`（生產環境強制 HTTPS）
   - `SameSite = Strict`（防止 CSRF 攻擊）

2. **檔案上傳驗證**:
   - 檢查檔案副檔名與 MIME Type
   - 限制檔案大小（5MB）
   - 使用 GUID 檔名避免路徑遍歷

3. **輸入驗證**:
   - 使用 Data Annotations 驗證請求資料
   - 使用 Fluent Validation（選用）加強驗證邏輯
   - 防止 SQL Injection（使用 EF Core Parameterized Queries）

4. **CORS 設定**（若前後端分離）:
   ```csharp
   app.UseCors(policy => policy
       .WithOrigins("https://localhost:3000")
       .AllowCredentials()
       .AllowAnyMethod()
       .AllowAnyHeader());
   ```

---

## Summary

本 API 規格涵蓋電商庫存系統的所有端點：
- ✅ **3 個身份驗證端點**：驗證碼生成、登入、登出
- ✅ **6 個商品管理端點**：列表查詢、詳細資料、新增、更新、刪除、記錄售出
- ✅ **統一回應格式**：便於前端解析與錯誤處理
- ✅ **完整的錯誤處理**：涵蓋驗證失敗、授權失敗、資源不存在等情境
- ✅ **安全性考量**：Session 安全設定、檔案上傳驗證、CSRF 防護

下一步：撰寫 quickstart.md（開發環境設定指南）。
