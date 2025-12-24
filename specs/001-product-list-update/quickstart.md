# Quickstart: 商品列表頁面更新

## 驗證步驟

1.  **啟動應用程式**:
    ```bash
    cd backend/src/MarsShopee.Web
    dotnet run
    ```

2.  **登入系統**:
    - 訪問 `https://localhost:5001/Auth/Login`
    - 帳號: `mars`
    - 密碼: `!QAZ2wsx`
    - 驗證碼: `000000`

3.  **瀏覽商品列表**:
    - 點擊導覽列的「商品列表」或訪問 `https://localhost:5001/Products`

4.  **驗證變更**:
    - **檢查圖片**: 確認商品卡片中**沒有**顯示商品圖片。
    - **檢查編號**: 確認每個商品卡片中顯示了「商品編號: X」。
    - **檢查排版**: 確認 Grid 排版整齊，沒有跑版。

## 自動化測試

執行 E2E 測試以驗證變更：

```bash
dotnet test backend/tests/MarsShopee.Tests.E2E/MarsShopee.Tests.E2E.csproj --filter "FullyQualifiedName~ProductList"
```
