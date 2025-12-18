using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MarsShopee.Tests.Performance;

/// <summary>
/// 商品詳細資料頁面效能測試 (T110-3)
/// 驗證目標: 1 秒內載入要求
/// </summary>
public class ProductDetailPerformanceTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProductDetailPerformanceTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task ProductDetail_ShouldLoadWithin1Second()
    {
        // Arrange - 嘗試載入商品 ID 1
        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await _client.GetAsync("/api/products/1");
        stopwatch.Stop();

        // Assert
        Assert.True(response.IsSuccessStatusCode || 
                    response.StatusCode == System.Net.HttpStatusCode.NotFound ||
                    response.StatusCode == System.Net.HttpStatusCode.Unauthorized);
        
        Assert.True(stopwatch.ElapsedMilliseconds < 1000, 
            $"載入時間 {stopwatch.ElapsedMilliseconds}ms 超過 1000ms 限制");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(100)]
    public async Task ProductDetail_ShouldLoadWithin1Second_VariousIds(int productId)
    {
        // Arrange
        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await _client.GetAsync($"/api/products/{productId}");
        stopwatch.Stop();

        // Assert
        Assert.True(stopwatch.ElapsedMilliseconds < 1000, 
            $"商品 ID {productId} 載入時間 {stopwatch.ElapsedMilliseconds}ms 超過 1000ms 限制");
    }

    [Fact]
    public async Task ProductDetail_AverageLoadTime_ShouldBeLessThan500Ms()
    {
        // Arrange
        const int iterations = 20;
        var loadTimes = new List<long>();

        // Act
        for (int i = 1; i <= iterations; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var response = await _client.GetAsync($"/api/products/{i}");
            stopwatch.Stop();
            
            loadTimes.Add(stopwatch.ElapsedMilliseconds);
        }

        // Assert
        var averageTime = loadTimes.Average();
        Assert.True(averageTime < 500, 
            $"平均載入時間 {averageTime}ms 超過 500ms 目標");
    }

    [Fact]
    public async Task ProductDetail_ConcurrentRequests_ShouldHandleLoad()
    {
        // Arrange
        const int concurrentRequests = 30;
        var tasks = new List<Task<HttpResponseMessage>>();

        // Act
        var stopwatch = Stopwatch.StartNew();
        for (int i = 1; i <= concurrentRequests; i++)
        {
            tasks.Add(_client.GetAsync($"/api/products/{i % 10 + 1}"));
        }

        var responses = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        var successfulResponses = responses.Count(r => 
            r.IsSuccessStatusCode || 
            r.StatusCode == System.Net.HttpStatusCode.NotFound ||
            r.StatusCode == System.Net.HttpStatusCode.Unauthorized);
        
        Assert.True(successfulResponses >= concurrentRequests * 0.95, 
            $"成功處理 {successfulResponses}/{concurrentRequests} 個併發請求");
        
        Assert.True(stopwatch.ElapsedMilliseconds < 5000, 
            $"併發請求總時間 {stopwatch.ElapsedMilliseconds}ms 超過 5000ms 限制");
    }
}
