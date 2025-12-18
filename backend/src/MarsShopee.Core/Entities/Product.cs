namespace MarsShopee.Core.Entities;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int Stock { get; set; }
    public decimal Price { get; set; }
    public string? ImagePath { get; set; }
    public string? StorageLocation { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? SoldQuantity { get; set; }
    public decimal? LastSoldPrice { get; set; }
    public DateTime? LastSoldAt { get; set; }
}
