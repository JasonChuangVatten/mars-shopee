using System.ComponentModel.DataAnnotations;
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
    [Required(ErrorMessage = "商品名稱為必填欄位")]
    [StringLength(100, ErrorMessage = "商品名稱長度不能超過 100 字元")]
    public string Name { get; set; } = null!;
    
    [StringLength(500, ErrorMessage = "商品描述長度不能超過 500 字元")]
    public string? Description { get; set; }
    
    [Required(ErrorMessage = "庫存數量為必填欄位")]
    [Range(0, int.MaxValue, ErrorMessage = "庫存數量不能為負數")]
    public int Stock { get; set; }
    
    [Required(ErrorMessage = "商品價格為必填欄位")]
    [Range(0.01, double.MaxValue, ErrorMessage = "商品價格必須大於 0")]
    public decimal Price { get; set; }
    
    [StringLength(100, ErrorMessage = "儲存位置長度不能超過 100 字元")]
    public string? StorageLocation { get; set; }
    
    public IFormFile? Image { get; set; }
}
