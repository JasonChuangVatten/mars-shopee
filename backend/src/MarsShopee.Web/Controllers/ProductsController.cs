using MarsShopee.Core.Extensions;
using MarsShopee.Core.Services;
using MarsShopee.Web.Filters;
using MarsShopee.Web.Models.Products;
using Microsoft.AspNetCore.Mvc;

namespace MarsShopee.Web.Controllers;

[RequireSession]
public class ProductsController : Controller
{
    private readonly ProductService _productService;

    public ProductsController(ProductService productService)
    {
        _productService = productService;
    }

    [HttpGet("/products/create")]
    public IActionResult Create()
    {
        return View(new ProductCreateViewModel());
    }

    [HttpGet("/products")]
    public async Task<IActionResult> Index(int pageNumber = 1, int pageSize = 25, string? searchTerm = null)
    {
        var result = await _productService.GetPagedProductsAsync(pageNumber, pageSize, searchTerm);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return View(new ProductListViewModel());
        }

        var productDtos = result.Products.Select(p => p.ToDto()).ToList();
        var totalPages = (int)Math.Ceiling((double)result.TotalCount / pageSize);

        var viewModel = new ProductListViewModel
        {
            Products = productDtos,
            CurrentPage = pageNumber,
            TotalPages = totalPages,
            PageSize = pageSize,
            TotalCount = result.TotalCount,
            SearchTerm = searchTerm
        };

        return View(viewModel);
    }

    [HttpGet("/products/details/{id}")]
    public async Task<IActionResult> Details(int id)
    {
        var result = await _productService.GetProductByIdAsync(id);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new ProductDetailViewModel
        {
            Product = result.Product!.ToDto()
        };

        return View(viewModel);
    }

    [HttpGet("/products/edit/{id}")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _productService.GetProductByIdAsync(id);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var product = result.Product!;
        var viewModel = new ProductEditViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Stock = product.Stock,
            Price = product.Price,
            StorageLocation = product.StorageLocation ?? string.Empty,
            CurrentImagePath = product.ImagePath,
            HasSoldRecord = product.SoldQuantity.HasValue && product.SoldQuantity > 0
        };

        return View(viewModel);
    }
}
