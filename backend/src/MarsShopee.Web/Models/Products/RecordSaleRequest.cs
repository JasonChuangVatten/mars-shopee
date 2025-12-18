using System.ComponentModel.DataAnnotations;

namespace MarsShopee.Web.Models.Products;

public class RecordSaleRequest
{
    [Required(ErrorMessage = "售出數量為必填")]
    [Range(1, int.MaxValue, ErrorMessage = "售出數量必須為正整數")]
    public int Quantity { get; set; }

    [Required(ErrorMessage = "售出價格為必填")]
    [Range(0.01, double.MaxValue, ErrorMessage = "售出價格必須為正數")]
    public decimal SoldPrice { get; set; }
}
