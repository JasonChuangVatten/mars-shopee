using MarsShopee.Core.Models;

namespace MarsShopee.Web.Models.Products;

public class ProductListViewModel
{
    public List<ProductDto> Products { get; set; } = new();
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public string? SearchTerm { get; set; }

    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
}
