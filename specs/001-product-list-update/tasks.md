# Tasks: 商品列表頁面更新

**Feature**: 商品列表頁面更新 (001-product-list-update)
**Status**: In Progress

## Phase 1: Setup
- [x] T001 Verify project builds and server starts successfully `backend/src/MarsShopee.Web`

## Phase 2: Foundational
*(No foundational tasks required for this feature)*

## Phase 3: User Story 1 - 瀏覽商品列表 (P1)
**Goal**: 使用者能看到商品編號且不顯示圖片
**Test Criteria**: E2E test confirms ID visibility and Image absence

### Tests
- [x] T002 [US1] Add E2E test `ProductList_ShouldShowId_And_NoImage` to `backend/tests/MarsShopee.Tests.E2E/ProductListFlowTests.cs`

### Implementation
- [x] T003 [US1] Remove `<img>` tag from product card in `backend/src/MarsShopee.Web/Views/Products/Index.cshtml`
- [x] T004 [US1] Add Product ID display (`商品編號: @product.Id`) to `backend/src/MarsShopee.Web/Views/Products/Index.cshtml`

### Verification
- [x] T005 [US1] Run E2E tests to verify changes `dotnet test backend/tests/MarsShopee.Tests.E2E/MarsShopee.Tests.E2E.csproj`

## Final Phase: Polish & Cross-Cutting
- [x] T006 Verify grid layout remains consistent (visual check or manual verification)

## Dependencies
- US1 is independent.

## Parallel Execution
- T002 (Test) and T003/T004 (Implementation) can be done in parallel if TDD is not strictly enforced, but TDD is recommended.

## Implementation Strategy
1.  Write the failing test first (T002).
2.  Modify the view to remove image (T003).
3.  Modify the view to add ID (T004).
4.  Verify test passes (T005).
