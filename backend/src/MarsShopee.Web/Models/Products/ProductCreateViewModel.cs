using System.ComponentModel.DataAnnotations;

namespace MarsShopee.Web.Models.Products;

public class ProductCreateViewModel
{
    [Required(ErrorMessage = "商品名稱為必填")]
    [MaxLength(200, ErrorMessage = "商品名稱最多 200 字元")]
    public string Name { get; set; } = null!;

    [MaxLength(2000, ErrorMessage = "商品說明最多 2000 字元")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "庫存數量為必填")]
    [Range(0, int.MaxValue, ErrorMessage = "庫存數量必須大於等於 0")]
    public int Stock { get; set; }

    [Required(ErrorMessage = "商品價格為必填")]
    [Range(0.01, double.MaxValue, ErrorMessage = "商品價格必須大於 0")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "存放位置為必填")]
    [MaxLength(100, ErrorMessage = "存放位置最多 100 字元")]
    public string StorageLocation { get; set; } = null!;

    [Required(ErrorMessage = "商品圖片為必填")]
    public IFormFile? Image { get; set; }
}
