using MarsShopee.Core.Extensions;
using MarsShopee.Core.Models;
using MarsShopee.Core.Services;
using MarsShopee.Web.Filters;
using MarsShopee.Web.Models;
using MarsShopee.Web.Models.Products;
using Microsoft.AspNetCore.Mvc;

namespace MarsShopee.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[RequireSession]
public class ProductsApiController : ControllerBase
{
    private readonly ProductService _productService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ProductsApiController> _logger;

    public ProductsApiController(
        ProductService productService, 
        IWebHostEnvironment environment,
        ILogger<ProductsApiController> logger)
    {
        _productService = productService;
        _environment = environment;
        _logger = logger;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> CreateProduct([FromForm] ProductRequest request)
    {
        _logger.LogInformation("開始建立商品: {ProductName}", request.Name);
        
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            _logger.LogWarning("商品資料驗證失敗: {Errors}", string.Join(", ", errors));
            return BadRequest(ApiResponse<ProductDto>.ErrorResult(
                "商品資料驗證失敗",
                new Dictionary<string, string[]> { { "validation", errors.ToArray() } }
            ));
        }

        if (request.Image == null)
        {
            _logger.LogWarning("商品圖片為空");
            return BadRequest(ApiResponse<ProductDto>.ErrorResult("商品圖片為必填"));
        }

        // 儲存圖片
        var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads", "products");
        var imageResult = await _productService.SaveProductImageAsync(request.Image);

        if (!imageResult.Success)
        {
            _logger.LogError("圖片上傳失敗: {Error}", imageResult.Error);
            return BadRequest(ApiResponse<ProductDto>.ErrorResult(imageResult.Error ?? "圖片上傳失敗"));
        }

        // 建立商品
        var createResult = await _productService.CreateProductAsync(
            request.Name,
            request.Description,
            request.Stock,
            request.Price,
            request.StorageLocation ?? string.Empty,
            imageResult.ImagePath!
        );

        if (!createResult.Success)
        {
            _logger.LogError("商品建立失敗: {Error}", createResult.Error);
            return BadRequest(ApiResponse<ProductDto>.ErrorResult(createResult.Error ?? "商品建立失敗"));
        }

        var productDto = createResult.Product!.ToDto();
        _logger.LogInformation("商品建立成功: {ProductId}, {ProductName}", productDto.Id, productDto.Name);

        return CreatedAtAction(
            nameof(CreateProduct),
            new { id = productDto.Id },
            ApiResponse<ProductDto>.SuccessResult(productDto, "商品建立成功")
        );
    }

    [HttpGet]
    public async Task<IActionResult> GetProducts(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? searchTerm = null)
    {
        _logger.LogInformation("查詢商品列表: Page={PageNumber}, PageSize={PageSize}, SearchTerm={SearchTerm}", 
            pageNumber, pageSize, searchTerm ?? "null");
        
        var result = await _productService.GetPagedProductsAsync(pageNumber, pageSize, searchTerm);

        if (!result.Success)
        {
            _logger.LogError("查詢商品失敗: {Error}", result.Error);
            return BadRequest(ApiResponse<object>.ErrorResult(result.Error ?? "查詢商品失敗"));
        }

        _logger.LogInformation("查詢商品成功: 共 {TotalCount} 筆, 本頁 {ProductCount} 筆", 
            result.TotalCount, result.Products.Count);
        
        var productDtos = result.Products.Select(p => p.ToDto()).ToList();
        var totalPages = (int)Math.Ceiling((double)result.TotalCount / pageSize);

        var response = new
        {
            products = productDtos,
            pageInfo = new
            {
                currentPage = pageNumber,
                pageSize,
                totalCount = result.TotalCount,
                totalPages,
                hasPreviousPage = pageNumber > 1,
                hasNextPage = pageNumber < totalPages
            }
        };

        return Ok(ApiResponse<object>.SuccessResult(response));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetProductById(int id)
    {
        _logger.LogInformation("查詢商品詳細資料: ProductId={ProductId}", id);
        
        var result = await _productService.GetProductByIdAsync(id);

        if (!result.Success)
        {
            if (result.Error == "商品不存在")
            {
                _logger.LogWarning("商品不存在: ProductId={ProductId}", id);
                return NotFound(ApiResponse<ProductDto>.ErrorResult("商品不存在"));
            }
            _logger.LogError("查詢商品失敗: ProductId={ProductId}, Error={Error}", id, result.Error);
            return BadRequest(ApiResponse<ProductDto>.ErrorResult(result.Error ?? "查詢商品失敗"));
        }

        _logger.LogInformation("查詢商品成功: ProductId={ProductId}, ProductName={ProductName}", 
            id, result.Product!.Name);
        
        var productDto = result.Product!.ToDto();
        return Ok(ApiResponse<ProductDto>.SuccessResult(productDto));
    }

    [HttpPut("{id}")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateProduct(int id, [FromForm] ProductRequest request)
    {
        _logger.LogInformation("開始更新商品: ProductId={ProductId}, ProductName={ProductName}", id, request.Name);
        
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            _logger.LogWarning("商品資料驗證失敗: {Errors}", string.Join(", ", errors));
            return BadRequest(ApiResponse<ProductDto>.ErrorResult(
                "商品資料驗證失敗",
                new Dictionary<string, string[]> { { "validation", errors.ToArray() } }
            ));
        }

        string? imagePath = null;

        // 如果有上傳新圖片，則處理圖片上傳
        if (request.Image != null)
        {
            _logger.LogInformation("商品 {ProductId} 有上傳新圖片", id);
            var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads", "products");
            var imageResult = await _productService.SaveProductImageAsync(request.Image);

            if (!imageResult.Success)
            {
                _logger.LogError("圖片上傳失敗: {Error}", imageResult.Error);
                return BadRequest(ApiResponse<ProductDto>.ErrorResult(imageResult.Error ?? "圖片上傳失敗"));
            }

            imagePath = imageResult.ImagePath;
        }

        // 更新商品
        var updateResult = await _productService.UpdateProductAsync(
            id,
            request.Name,
            request.Description,
            request.Stock,
            request.Price,
            request.StorageLocation ?? string.Empty,
            imagePath
        );

        if (!updateResult.Success)
        {
            if (updateResult.Error == "商品不存在")
            {
                _logger.LogWarning("商品不存在: ProductId={ProductId}", id);
                return NotFound(ApiResponse<ProductDto>.ErrorResult("商品不存在"));
            }
            _logger.LogError("商品更新失敗: ProductId={ProductId}, Error={Error}", id, updateResult.Error);
            return BadRequest(ApiResponse<ProductDto>.ErrorResult(updateResult.Error ?? "商品更新失敗"));
        }

        _logger.LogInformation("商品更新成功: ProductId={ProductId}, ProductName={ProductName}, Warning={Warning}", 
            id, updateResult.Product!.Name, updateResult.Warning ?? "無");
        
        var productDto = updateResult.Product!.ToDto();

        // 如果有警告訊息,加入回應中
        var response = updateResult.Warning != null
            ? ApiResponse<ProductDto>.SuccessResult(productDto, "商品更新成功", updateResult.Warning)
            : ApiResponse<ProductDto>.SuccessResult(productDto, "商品更新成功");

        return Ok(response);
    }

    [HttpPost("{id}/sales")]
    public async Task<IActionResult> RecordSale(int id, [FromBody] RecordSaleRequest request)
    {
        _logger.LogInformation("記錄商品售出: ProductId={ProductId}, Quantity={Quantity}, SoldPrice={SoldPrice}", 
            id, request.Quantity, request.SoldPrice);
        
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            _logger.LogWarning("售出資料驗證失敗: {Errors}", string.Join(", ", errors));
            return BadRequest(ApiResponse<RecordSaleResponse>.ErrorResult(
                "售出資料驗證失敗",
                new Dictionary<string, string[]> { { "validation", errors.ToArray() } }
            ));
        }

        // 記錄售出
        var recordResult = await _productService.RecordSaleAsync(
            id,
            request.Quantity,
            request.SoldPrice
        );

        if (!recordResult.Success)
        {
            if (recordResult.Error == "商品不存在")
            {
                _logger.LogWarning("商品不存在: ProductId={ProductId}", id);
                return NotFound(ApiResponse<RecordSaleResponse>.ErrorResult("商品不存在"));
            }
            _logger.LogError("記錄售出失敗: ProductId={ProductId}, Error={Error}", id, recordResult.Error);
            return BadRequest(ApiResponse<RecordSaleResponse>.ErrorResult(recordResult.Error ?? "記錄售出失敗"));
        }

        _logger.LogInformation("售出記錄成功: ProductId={ProductId}, Quantity={Quantity}, TotalSold={TotalSold}, Warning={Warning}", 
            id, request.Quantity, recordResult.Product!.SoldQuantity, recordResult.Warning ?? "無");
        
        var product = recordResult.Product!;
        var response = new RecordSaleResponse
        {
            ProductId = product.Id,
            ProductName = product.Name,
            RecordedQuantity = request.Quantity,
            RecordedPrice = request.SoldPrice,
            NewTotalSoldQuantity = product.SoldQuantity ?? 0,
            LastSoldAt = product.LastSoldAt ?? DateTime.UtcNow,
            Warning = recordResult.Warning
        };

        var apiResponse = recordResult.Warning != null
            ? ApiResponse<RecordSaleResponse>.SuccessResult(response, "售出記錄成功", recordResult.Warning)
            : ApiResponse<RecordSaleResponse>.SuccessResult(response, "售出記錄成功");

        return Ok(apiResponse);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        _logger.LogInformation("開始刪除商品: ProductId={ProductId}", id);
        
        var deleteResult = await _productService.DeleteProductAsync(id);

        if (!deleteResult.Success)
        {
            if (deleteResult.Error == "商品不存在")
            {
                _logger.LogWarning("商品不存在: ProductId={ProductId}", id);
                return NotFound(ApiResponse<object>.ErrorResult("商品不存在"));
            }
            _logger.LogError("商品刪除失敗: ProductId={ProductId}, Error={Error}", id, deleteResult.Error);
            return BadRequest(ApiResponse<object>.ErrorResult(deleteResult.Error ?? "商品刪除失敗"));
        }

        _logger.LogInformation("商品刪除成功: ProductId={ProductId}", id);
        return Ok(ApiResponse<object>.SuccessResult(null, "商品刪除成功"));
    }
}
