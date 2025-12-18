using MarsShopee.Core.Entities;
using MarsShopee.Core.Models;

namespace MarsShopee.Core.Extensions;

public static class ProductExtensions
{
    public static ProductDto ToDto(this Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Stock = product.Stock,
            Price = product.Price,
            ImageUrl = product.ImagePath != null ? $"/uploads/products/{Path.GetFileName(product.ImagePath)}" : null,
            StorageLocation = product.StorageLocation,
            CreatedAt = product.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            UpdatedAt = product.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss"),
            SoldQuantity = product.SoldQuantity,
            LastSoldPrice = product.LastSoldPrice,
            LastSoldAt = product.LastSoldAt?.ToString("yyyy-MM-dd HH:mm:ss"),
            HasSoldRecord = product.SoldQuantity.HasValue && product.SoldQuantity > 0
        };
    }

    public static Product ToEntity(this ProductRequest request)
    {
        return new Product
        {
            Name = request.Name,
            Description = request.Description,
            Stock = request.Stock,
            Price = request.Price,
            StorageLocation = request.StorageLocation,
            CreatedAt = DateTime.UtcNow
        };
    }

    public static void UpdateFromRequest(this Product product, ProductRequest request)
    {
        product.Name = request.Name;
        product.Description = request.Description;
        product.Stock = request.Stock;
        product.Price = request.Price;
        product.StorageLocation = request.StorageLocation;
        product.UpdatedAt = DateTime.UtcNow;
    }
}
