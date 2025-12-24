# Research: 商品列表頁面更新

**Feature**: 商品列表頁面更新 (001-product-list-update)
**Status**: Completed

## Technical Context

### Current Implementation
- **File**: `backend/src/MarsShopee.Web/Views/Products/Index.cshtml`
- **Structure**: Uses a Bootstrap grid system (`.row`, `.col`).
- **Card Content**: Currently displays `<img>`, `<h5>` (Name), `<p>` (Description), Price, and Stock.
- **Data Source**: `ProductListViewModel` containing a list of `ProductDto`. `ProductDto` already has the `Id` property.

### Proposed Changes
1.  **View Update (`Index.cshtml`)**:
    - Remove the `<img>` tag within `.card`.
    - Add a display for `@product.Id`. A good place would be inside `.card-body`, perhaps as a small text above the title or in the footer.
    - *Decision*: Place ID at the top of `.card-body` using `<small class="text-muted">商品編號: @product.Id</small>`.

2.  **Test Update (`ProductListFlowTests.cs`)**:
    - Add a new test case `ProductList_ShouldShowId_And_NoImage()` to verify the requirements.
    - Verify that `.card-img-top` selectors do not find elements.
    - Verify that text matching "商品編號: " exists.

## Decisions

- **Decision**: Remove `<img>` tag completely from the list view card.
  - **Rationale**: Requirement explicitly states "取消預覽圖片" (Cancel/Remove preview image).
- **Decision**: Add Product ID display.
  - **Rationale**: Requirement states "加上商品流水編號".
- **Decision**: Use `ProductDto.Id` as the serial number.
  - **Rationale**: It is the unique identifier available in the model.

## Alternatives Considered

- **Alternative**: Hide image with CSS.
  - **Reason for Rejection**: Cleaner to remove the markup if it's not needed, reducing page size.
- **Alternative**: Use a table layout instead of grid.
  - **Reason for Rejection**: Requirement implies keeping the list view (grid), just changing card content. Changing to table would be a larger UI overhaul not requested.

## Unknowns & Clarifications

- **Resolved**: `ProductDto` already contains `Id`, so no backend changes are needed.
