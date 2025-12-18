using System.ComponentModel.DataAnnotations;

namespace MarsShopee.Web.Models.Products;

public class ProductEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "商品名稱為必填")]
    [StringLength(200, ErrorMessage = "商品名稱最多 200 字元")]
    public string Name { get; set; } = null!;

    [StringLength(2000, ErrorMessage = "商品說明最多 2000 字元")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "庫存數量為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "庫存數量必須為非負整數")]
    public int Stock { get; set; }

    [Required(ErrorMessage = "商品價格為必填")]
    [Range(0.01, double.MaxValue, ErrorMessage = "商品價格必須大於 0")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "存放位置為必填")]
    [StringLength(100, ErrorMessage = "存放位置最多 100 字元")]
    public string StorageLocation { get; set; } = null!;

    public IFormFile? Image { get; set; }

    public string? CurrentImagePath { get; set; }

    public bool HasSoldRecord { get; set; }
}
