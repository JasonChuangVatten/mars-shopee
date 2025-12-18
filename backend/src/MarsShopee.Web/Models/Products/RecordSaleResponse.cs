namespace MarsShopee.Web.Models.Products;

public class RecordSaleResponse
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public int RecordedQuantity { get; set; }
    public decimal RecordedPrice { get; set; }
    public int NewTotalSoldQuantity { get; set; }
    public DateTime LastSoldAt { get; set; }
    public string? Warning { get; set; }
}
