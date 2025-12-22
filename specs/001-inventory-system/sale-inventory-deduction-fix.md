# 記錄售出功能修正 - 庫存扣減

**日期**: 2025-12-22  
**問題**: 記錄售出時沒有扣減庫存  
**狀態**: ✅ **已修正**

---

## 問題描述

用戶反映記錄售出時，售出數量被累加但庫存沒有相應減少。

---

## 根本原因

### Before (問題)

**檔案**: `Core/Services/ProductService.cs`

```csharp
public async Task<(bool Success, Product? Product, string? Warning, string? Error)> RecordSaleAsync(
    int productId,
    int soldQuantity,
    decimal soldPrice)
{
    // ... 取得商品 ...
    
    // ❌ 只檢查庫存，但沒有扣減
    if (soldQuantity > product.Stock)
    {
        warning = $"警告：售出數量 ({soldQuantity}) 超過目前庫存數量 ({product.Stock})";
    }

    // ✅ 有累加售出數量
    product.SoldQuantity = (product.SoldQuantity ?? 0) + soldQuantity;
    
    // ❌ 沒有扣減庫存
    // product.Stock -= soldQuantity; // 缺少這行

    product.LastSoldAt = DateTime.UtcNow;
    product.LastSoldPrice = soldPrice;

    await _repository.UpdateAsync(product);
    return (true, product, warning, null);
}
```

**問題**:
- 售出數量正確累加
- 但庫存維持不變
- 導致商品可以無限售出

**範例**:
```
初始狀態: Stock = 100, SoldQuantity = 0
記錄售出 10 件後:
- Stock = 100 ❌ (應該是 90)
- SoldQuantity = 10 ✅

再記錄售出 20 件:
- Stock = 100 ❌ (應該是 70)
- SoldQuantity = 30 ✅
```

---

## 實施的修正

### After (修正)

```csharp
public async Task<(bool Success, Product? Product, string? Warning, string? Error)> RecordSaleAsync(
    int productId,
    int soldQuantity,
    decimal soldPrice)
{
    // ... 取得商品 ...
    
    // ✅ 檢查庫存不足警告
    string? warning = null;
    if (soldQuantity > product.Stock)
    {
        warning = $"警告：售出數量 ({soldQuantity}) 超過目前庫存數量 ({product.Stock})";
    }

    // ✅ 扣減庫存
    product.Stock -= soldQuantity;
    
    // ✅ 確保庫存不會變成負數
    if (product.Stock < 0)
    {
        product.Stock = 0;
    }

    // ✅ 累加售出數量
    product.SoldQuantity = (product.SoldQuantity ?? 0) + soldQuantity;

    // ✅ 更新最後售出資訊
    product.LastSoldAt = DateTime.UtcNow;
    product.LastSoldPrice = soldPrice;

    await _repository.UpdateAsync(product);
    return (true, product, warning, null);
}
```

---

## 修正邏輯說明

### 1. 庫存扣減

```csharp
product.Stock -= soldQuantity;
```

**說明**: 直接從當前庫存中扣減售出數量

### 2. 防止負數庫存

```csharp
if (product.Stock < 0)
{
    product.Stock = 0;
}
```

**說明**: 
- 如果售出數量超過庫存（超賣），庫存會變成負數
- 將負數歸零，避免資料不一致
- 同時保留警告訊息，通知使用者

### 3. 完整更新流程

```
1. 檢查售出數量 vs 庫存 → 生成警告（如果需要）
2. 扣減庫存 → product.Stock -= soldQuantity
3. 檢查並修正負數 → if (Stock < 0) Stock = 0
4. 累加售出數量 → SoldQuantity += soldQuantity
5. 更新售出資訊 → LastSoldAt, LastSoldPrice
6. 儲存到資料庫
```

---

## 測試案例

### 測試案例 1: 正常售出

**初始狀態**:
```
Stock: 50
SoldQuantity: 0
```

**操作**: 記錄售出 10 件，售價 89.99

**預期結果**:
```
Stock: 40 ✅ (50 - 10)
SoldQuantity: 10 ✅
LastSoldPrice: 89.99 ✅
Warning: null ✅
```

**測試**: `RecordSaleAsync_WithValidData_ShouldReturnSuccess` ✅ 通過

---

### 測試案例 2: 累計售出

**初始狀態**:
```
Stock: 50
SoldQuantity: 15 (已有售出記錄)
```

**操作**: 記錄售出 10 件

**預期結果**:
```
Stock: 40 ✅ (50 - 10)
SoldQuantity: 25 ✅ (15 + 10)
```

**測試**: `RecordSaleAsync_WithExistingSales_ShouldAccumulateQuantity` ✅ 通過

---

### 測試案例 3: 超賣情況

**初始狀態**:
```
Stock: 5
SoldQuantity: 10
```

**操作**: 記錄售出 20 件（超過庫存）

**預期結果**:
```
Stock: 0 ✅ (5 - 20 = -15 → 0)
SoldQuantity: 30 ✅ (10 + 20)
Warning: "警告：售出數量 (20) 超過目前庫存數量 (5)" ✅
```

**測試**: `RecordSaleAsync_WhenQuantityExceedsStock_ShouldReturnWarning` ✅ 通過

---

## 單元測試更新

### 更新的測試

#### 1. `RecordSaleAsync_WithValidData_ShouldReturnSuccess`

**新增斷言**:
```csharp
Assert.Equal(40, result.Product.Stock); // 50 - 10 = 40
```

#### 2. `RecordSaleAsync_WithExistingSales_ShouldAccumulateQuantity`

**新增斷言**:
```csharp
Assert.Equal(40, result.Product.Stock); // 50 - 10 = 40
```

#### 3. `RecordSaleAsync_WhenQuantityExceedsStock_ShouldReturnWarning`

**新增斷言**:
```csharp
Assert.Equal(0, result.Product.Stock); // 5 - 20 = -15 → 0 (不允許負數)
```

### 測試結果

```
✅ RecordSaleAsync_WithValidData_ShouldReturnSuccess - 通過
✅ RecordSaleAsync_WithExistingSales_ShouldAccumulateQuantity - 通過
✅ RecordSaleAsync_WhenQuantityExceedsStock_ShouldReturnWarning - 通過
✅ RecordSaleAsync_WithNonExistentProduct_ShouldReturnError - 通過
✅ RecordSaleAsync_WhenRepositoryThrowsException_ShouldReturnError - 通過

總計: 5/5 通過 (100%)
```

---

## 實際使用情境

### 情境 1: 正常庫存管理

```
商品: iPhone 15 Pro
初始庫存: 100

Day 1: 售出 10 件
  → Stock: 90, SoldQuantity: 10

Day 2: 售出 5 件
  → Stock: 85, SoldQuantity: 15

Day 3: 售出 8 件
  → Stock: 77, SoldQuantity: 23
```

### 情境 2: 即將缺貨警告

```
商品: MacBook Air
當前庫存: 3

售出 5 件:
  → Stock: 0 (3 - 5 = -2 → 0)
  → SoldQuantity: 5
  → Warning: "警告：售出數量 (5) 超過目前庫存數量 (3)"
  
使用者收到警告 → 立即補貨
```

### 情境 3: 線上線下同步

```
商品: AirPods Pro
線上庫存: 20

線上售出 15 件:
  → Stock: 5

實體店售出 10 件（透過系統記錄）:
  → Stock: 0 (5 - 10 = -5 → 0)
  → Warning: 超賣警告
  → 需要更新線上狀態為「缺貨」
```

---

## 資料庫影響

### 修正前後對比

#### Before (錯誤)

| ProductId | Stock | SoldQuantity | 操作 |
|-----------|-------|--------------|------|
| 1 | 100 | 0 | 初始狀態 |
| 1 | 100 ❌ | 10 | 售出 10 件 |
| 1 | 100 ❌ | 30 | 售出 20 件 |
| 1 | 100 ❌ | 50 | 售出 20 件 |

**問題**: Stock 永遠不變，資料不準確

#### After (修正)

| ProductId | Stock | SoldQuantity | 操作 |
|-----------|-------|--------------|------|
| 1 | 100 | 0 | 初始狀態 |
| 1 | 90 ✅ | 10 | 售出 10 件 |
| 1 | 70 ✅ | 30 | 售出 20 件 |
| 1 | 50 ✅ | 50 | 售出 20 件 |

**結果**: Stock 正確反映庫存變化

---

## 邊界情況處理

### 1. 庫存剛好售完

```
Stock: 10, 售出: 10
→ Stock: 0 ✅ (正常)
→ Warning: null ✅
```

### 2. 超賣 1 件

```
Stock: 10, 售出: 11
→ Stock: 0 ✅ (10 - 11 = -1 → 0)
→ Warning: "超過庫存" ✅
```

### 3. 大量超賣

```
Stock: 5, 售出: 100
→ Stock: 0 ✅ (5 - 100 = -95 → 0)
→ Warning: "超過庫存" ✅
```

### 4. 零庫存再售出

```
Stock: 0, 售出: 5
→ Stock: 0 ✅ (0 - 5 = -5 → 0)
→ Warning: "超過庫存" ✅
```

---

## 未來改進建議

### 1. 阻止超賣 (選項 A)

```csharp
if (soldQuantity > product.Stock)
{
    return (false, null, null, "庫存不足，無法記錄售出");
}
```

**優點**: 防止超賣
**缺點**: 可能影響現有業務流程（如預售）

### 2. 庫存預留機制 (選項 B)

```csharp
product.ReservedStock += soldQuantity;
product.AvailableStock = product.Stock - product.ReservedStock;
```

**優點**: 支援預售、訂單系統
**缺點**: 需要更複雜的庫存管理

### 3. 庫存歷史記錄 (選項 C)

```csharp
public class StockHistory
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int ChangeQuantity { get; set; } // 正數=補貨，負數=售出
    public int StockBefore { get; set; }
    public int StockAfter { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

**優點**: 完整追蹤庫存變化
**缺點**: 額外資料表和查詢

---

## 提交記錄

**Commit**: `1ca50b0`

```
修正記錄售出功能 - 扣減庫存

問題: 記錄售出時只累加 SoldQuantity，沒有扣減 Stock

修正內容:
1. ProductService.RecordSaleAsync 新增庫存扣減邏輯
   - product.Stock -= soldQuantity
   - 確保庫存不會變成負數 (最低為 0)

2. 更新單元測試驗證庫存扣減行為
   - RecordSaleAsync_WithValidData_ShouldReturnSuccess
   - RecordSaleAsync_WithExistingSales_ShouldAccumulateQuantity
   - RecordSaleAsync_WhenQuantityExceedsStock_ShouldReturnWarning

測試結果:
✅ 5 個 RecordSaleAsync 測試全部通過
✅ 庫存正確扣減
✅ 超賣時庫存降為 0 (不會變成負數)
✅ 警告訊息正常顯示
```

---

## 結論

記錄售出功能的庫存扣減問題已**完全修正**。現在系統會：

1. ✅ 正確扣減庫存數量
2. ✅ 累加售出數量
3. ✅ 防止庫存變成負數
4. ✅ 在超賣時顯示警告
5. ✅ 更新最後售出資訊

**測試驗證**: ✅ 5/5 單元測試通過  
**建置狀態**: ✅ 建置成功  
**功能狀態**: ✅ 記錄售出時正確扣減庫存

---

**報告產生時間**: 2025-12-22 15:22  
**修正內容**: 新增庫存扣減邏輯  
**提交記錄**: 1ca50b0
