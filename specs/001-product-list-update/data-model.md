# Data Model: 商品列表頁面更新

**Feature**: 001-product-list-update

## Overview

No changes to the data model are required for this feature. The existing `Product` entity and `ProductDto` already contain the `Id` field which will be displayed.

## Entities

### Product (Existing)
- `Id`: Integer (PK) - Used as the serial number.
- `Name`: String
- `Description`: String
- `Stock`: Integer
- `Price`: Decimal
- `ImageUrl`: String (Will not be displayed in list view, but remains in data model for details view)
