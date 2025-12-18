using Microsoft.AspNetCore.Http;

namespace MarsShopee.Core.Models;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int Stock { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public string? StorageLocation { get; set; }
    public string CreatedAt { get; set; } = null!;
    public string? UpdatedAt { get; set; }
    public int? SoldQuantity { get; set; }
    public decimal? LastSoldPrice { get; set; }
    public string? LastSoldAt { get; set; }
    public bool HasSoldRecord { get; set; }
}

public class ProductRequest
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int Stock { get; set; }
    public decimal Price { get; set; }
    public string? StorageLocation { get; set; }
    public IFormFile? Image { get; set; }
}
