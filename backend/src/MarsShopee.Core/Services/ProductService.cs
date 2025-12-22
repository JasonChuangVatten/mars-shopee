using MarsShopee.Core.Entities;
using MarsShopee.Core.Models;
using MarsShopee.Core.Repositories;
using Microsoft.AspNetCore.Http;

namespace MarsShopee.Core.Services;

public class ProductService
{
    private readonly IProductRepository _repository;
    private readonly string _uploadsPath;
    private const long MaxFileSize = 5 * 1024 * 1024; // 5MB
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif" };
    private static readonly string[] AllowedMimeTypes = { "image/jpeg", "image/png", "image/gif" };

    public ProductService(IProductRepository repository, string uploadsPath)
    {
        _repository = repository;
        _uploadsPath = uploadsPath;
    }

    public async Task<(bool Success, string? ImagePath, string? Error)> SaveProductImageAsync(IFormFile image)
    {
        // 驗證檔案大小
        if (image.Length > MaxFileSize)
        {
            return (false, null, "圖片檔案大小不可超過 5MB");
        }

        // 驗證副檔名
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return (false, null, "僅支援 JPG、JPEG、PNG、GIF 格式");
        }

        // 驗證 MIME Type
        if (!AllowedMimeTypes.Contains(image.ContentType.ToLowerInvariant()))
        {
            return (false, null, "無效的圖片格式");
        }

        try
        {
            // 確保上傳目錄存在
            Directory.CreateDirectory(_uploadsPath);

            // 生成唯一檔名
            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(_uploadsPath, fileName);

            // 儲存檔案
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }

            // 返回相對路徑
            var relativePath = $"/uploads/products/{fileName}";
            return (true, relativePath, null);
        }
        catch (Exception ex)
        {
            return (false, null, $"圖片儲存失敗: {ex.Message}");
        }
    }

    public async Task<(bool Success, Product? Product, string? Error)> CreateProductAsync(
        string name,
        string? description,
        int stock,
        decimal price,
        string storageLocation,
        string imagePath)
    {
        try
        {
            var product = new Product
            {
                Name = name,
                Description = description,
                Stock = stock,
                Price = price,
                StorageLocation = storageLocation,
                ImagePath = imagePath,
                CreatedAt = DateTime.UtcNow
            };

            await _repository.AddAsync(product);
            return (true, product, null);
        }
        catch (Exception ex)
        {
            return (false, null, $"商品建立失敗: {ex.Message}");
        }
    }

    public async Task<(bool Success, List<Product> Products, int TotalCount, string? Error)> GetPagedProductsAsync(
        int pageNumber = 1,
        int pageSize = 25,
        string? searchTerm = null)
    {
        try
        {
            if (pageNumber < 1)
            {
                pageNumber = 1;
            }

            if (pageSize < 1 || pageSize > 100)
            {
                pageSize = 25;
            }

            var products = await _repository.GetPagedAsync(pageNumber, pageSize, searchTerm);
            var totalCount = await _repository.GetTotalCountAsync(searchTerm);

            return (true, products.ToList(), totalCount, null);
        }
        catch (Exception ex)
        {
            return (false, new List<Product>(), 0, $"查詢商品失敗: {ex.Message}");
        }
    }

    public async Task<(bool Success, Product? Product, string? Error)> GetProductByIdAsync(int id)
    {
        try
        {
            var product = await _repository.GetByIdAsync(id);
            if (product == null)
            {
                return (false, null, "商品不存在");
            }

            return (true, product, null);
        }
        catch (Exception ex)
        {
            return (false, null, $"查詢商品失敗: {ex.Message}");
        }
    }

    public async Task<(bool Success, Product? Product, string? Warning, string? Error)> UpdateProductAsync(
        int id,
        string name,
        string? description,
        int stock,
        decimal price,
        string storageLocation,
        string? imagePath = null)
    {
        try
        {
            var product = await _repository.GetByIdAsync(id);
            if (product == null)
            {
                return (false, null, null, "商品不存在");
            }

            // 檢查是否已有售出記錄
            var hasSoldRecord = product.SoldQuantity.HasValue && product.SoldQuantity > 0;
            string? warning = hasSoldRecord ? "此商品已有售出記錄，修改資訊可能影響歷史資料的一致性" : null;

            // 更新商品資訊
            product.Name = name;
            product.Description = description;
            product.Stock = stock;
            product.Price = price;
            product.StorageLocation = storageLocation;
            product.UpdatedAt = DateTime.UtcNow;

            // 如果提供新圖片路徑，則更新
            if (!string.IsNullOrEmpty(imagePath))
            {
                product.ImagePath = imagePath;
            }

            await _repository.UpdateAsync(product);
            return (true, product, warning, null);
        }
        catch (Exception ex)
        {
            return (false, null, null, $"商品更新失敗: {ex.Message}");
        }
    }

    public async Task<(bool Success, Product? Product, string? Warning, string? Error)> RecordSaleAsync(
        int productId,
        int soldQuantity,
        decimal soldPrice)
    {
        try
        {
            var product = await _repository.GetByIdAsync(productId);
            if (product == null)
            {
                return (false, null, null, "商品不存在");
            }

            // 檢查庫存不足警告
            string? warning = null;
            if (soldQuantity > product.Stock)
            {
                warning = $"警告：售出數量 ({soldQuantity}) 超過目前庫存數量 ({product.Stock})";
            }

            // 扣減庫存
            product.Stock -= soldQuantity;
            
            // 確保庫存不會變成負數
            if (product.Stock < 0)
            {
                product.Stock = 0;
            }

            // 累加售出數量
            product.SoldQuantity = (product.SoldQuantity ?? 0) + soldQuantity;

            // 更新最後售出資訊
            product.LastSoldAt = DateTime.UtcNow;
            product.LastSoldPrice = soldPrice;

            await _repository.UpdateAsync(product);
            return (true, product, warning, null);
        }
        catch (Exception ex)
        {
            return (false, null, null, $"記錄售出失敗: {ex.Message}");
        }
    }

    public async Task<(bool Success, string? Error)> DeleteProductAsync(int id)
    {
        try
        {
            var product = await _repository.GetByIdAsync(id);
            if (product == null)
            {
                return (false, "商品不存在");
            }

            // 刪除商品圖片檔案
            if (!string.IsNullOrEmpty(product.ImagePath))
            {
                var imagePath = Path.Combine(_uploadsPath, Path.GetFileName(product.ImagePath));
                if (File.Exists(imagePath))
                {
                    try
                    {
                        File.Delete(imagePath);
                    }
                    catch
                    {
                        // 圖片刪除失敗不影響商品刪除
                    }
                }
            }

            await _repository.DeleteAsync(product);
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"商品刪除失敗: {ex.Message}");
        }
    }
}
