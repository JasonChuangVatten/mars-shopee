# Feature Specification: 商品列表頁面更新 (Product List View Update)

**Feature Branch**: `001-product-list-update`  
**Created**: 2025-12-24  
**Status**: Draft  
**Input**: 商品列表頁，取消預覽圖片，並加上商品流水編號。

**Language Requirement**: This specification MUST be written in Traditional Chinese (zh-TW) per Constitution Principle V.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - 瀏覽商品列表 (Priority: P1)

使用者進入商品列表頁面，能夠看到商品的流水編號，且不再顯示商品預覽圖片，以便更清晰地檢視商品資訊。

**Why this priority**: 這是本次功能更新的核心需求，直接影響使用者瀏覽體驗。

**Independent Test**: 可以直接進入 `/Products` 頁面進行驗證。

**Acceptance Scenarios**:

1. **Given** 使用者已登入並位於商品列表頁面 (`/Products`), **When** 檢視商品卡片, **Then** 商品卡片中不應顯示商品圖片。
2. **Given** 使用者已登入並位於商品列表頁面, **When** 檢視商品卡片, **Then** 每個商品卡片應顯示該商品的流水編號 (ID)。
3. **Given** 系統中有多個商品, **When** 瀏覽列表, **Then** 版面配置應保持整齊 (Grid Layout)，不會因為移除圖片而跑版。

## Functional Requirements *(mandatory)*

1. **移除商品圖片顯示**: 在商品列表的卡片視圖中，移除 `<img>` 標籤或相關圖片顯示元件。
2. **新增商品編號顯示**: 在商品卡片中 (例如標題上方或下方)，新增顯示商品的唯一流水編號 (Product ID)。
3. **版面調整**: 確保移除圖片後，卡片的高度或內容排版仍然美觀且一致。

## Success Criteria *(mandatory)*

1. **圖片移除**: 所有商品卡片皆不顯示預覽圖片。
2. **編號顯示**: 所有商品卡片皆清楚顯示正確的商品編號。
3. **頁面載入**: 頁面載入正常，無 JavaScript 錯誤或破圖。

## Assumptions *(optional)*

*   商品流水編號即為資料庫中的 `Id` 欄位。
*   此變更僅針對「商品列表頁」(`/Products`)，不影響「商品詳情頁」(`/Products/Details/{id}`) 或「編輯頁」(`/Products/Edit/{id}`)。
*   現有的 Grid System (Bootstrap) 將繼續沿用。
