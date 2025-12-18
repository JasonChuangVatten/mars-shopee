using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;

namespace MarsShopee.Tests.Performance;

/// <summary>
/// 商品列表分頁效能測試 (T110-2)
/// 驗證目標: 2 秒內載入要求
/// </summary>
public class ProductListPerformanceTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProductListPerformanceTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task ProductList_ShouldLoadWithin2Seconds_FirstPage()
    {
        // Arrange
        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await _client.GetAsync("/api/products?pageNumber=1&pageSize=25");
        stopwatch.Stop();

        // Assert
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Unauthorized);
        Assert.True(stopwatch.ElapsedMilliseconds < 2000, 
            $"載入時間 {stopwatch.ElapsedMilliseconds}ms 超過 2000ms 限制");
    }

    [Fact]
    public async Task ProductList_ShouldLoadWithin2Seconds_WithSearch()
    {
        // Arrange
        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await _client.GetAsync("/api/products?pageNumber=1&pageSize=25&searchTerm=測試");
        stopwatch.Stop();

        // Assert
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Unauthorized);
        Assert.True(stopwatch.ElapsedMilliseconds < 2000, 
            $"搜尋載入時間 {stopwatch.ElapsedMilliseconds}ms 超過 2000ms 限制");
    }

    [Fact]
    public async Task ProductList_AverageLoadTime_ShouldBeLessThan1Second()
    {
        // Arrange
        const int iterations = 10;
        var loadTimes = new List<long>();

        // Act
        for (int i = 0; i < iterations; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var response = await _client.GetAsync($"/api/products?pageNumber={i % 5 + 1}&pageSize=25");
            stopwatch.Stop();
            
            if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                loadTimes.Add(stopwatch.ElapsedMilliseconds);
            }
        }

        // Assert
        var averageTime = loadTimes.Average();
        Assert.True(averageTime < 1000, 
            $"平均載入時間 {averageTime}ms 超過 1000ms 目標");
    }

    [Fact]
    public async Task ProductList_ConcurrentRequests_ShouldHandleLoad()
    {
        // Arrange
        const int concurrentRequests = 50;
        var tasks = new List<Task<HttpResponseMessage>>();

        // Act
        var stopwatch = Stopwatch.StartNew();
        for (int i = 0; i < concurrentRequests; i++)
        {
            tasks.Add(_client.GetAsync($"/api/products?pageNumber={i % 10 + 1}&pageSize=25"));
        }

        var responses = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        var successfulResponses = responses.Count(r => r.IsSuccessStatusCode || 
            r.StatusCode == System.Net.HttpStatusCode.Unauthorized);
        
        Assert.True(successfulResponses >= concurrentRequests * 0.95, 
            $"成功處理 {successfulResponses}/{concurrentRequests} 個併發請求");
        
        Assert.True(stopwatch.ElapsedMilliseconds < 10000, 
            $"併發請求總時間 {stopwatch.ElapsedMilliseconds}ms 超過 10000ms 限制");
    }
}
