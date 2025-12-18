using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;

namespace MarsShopee.Tests.Performance;

/// <summary>
/// 登入流程效能測試 (T110-4)
/// 驗證目標: 30 秒內完成要求
/// </summary>
public class LoginFlowPerformanceTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public LoginFlowPerformanceTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false // 避免自動跳轉影響效能測量
        });
    }

    [Fact]
    public async Task LoginFlow_CaptchaGeneration_ShouldBeWithin1Second()
    {
        // Arrange
        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await _client.GetAsync("/api/auth/captcha");
        stopwatch.Stop();

        // Assert
        Assert.True(response.IsSuccessStatusCode);
        Assert.True(stopwatch.ElapsedMilliseconds < 1000, 
            $"驗證碼生成時間 {stopwatch.ElapsedMilliseconds}ms 超過 1000ms 限制");
    }

    [Fact]
    public async Task LoginFlow_LoginRequest_ShouldBeWithin2Seconds()
    {
        // Arrange
        var loginRequest = new
        {
            Username = "mars",
            Password = "!QAZ2wsx",
            CaptchaCode = "123456"
        };

        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        stopwatch.Stop();

        // Assert
        Assert.NotNull(response);
        Assert.True(stopwatch.ElapsedMilliseconds < 2000, 
            $"登入請求時間 {stopwatch.ElapsedMilliseconds}ms 超過 2000ms 限制");
    }

    [Fact]
    public async Task LoginFlow_CompleteFlow_ShouldBeWithin30Seconds()
    {
        // Arrange
        var stopwatch = Stopwatch.StartNew();

        // Act - Step 1: 取得驗證碼
        var captchaResponse = await _client.GetAsync("/api/auth/captcha");
        Assert.True(captchaResponse.IsSuccessStatusCode);

        // Act - Step 2: 提交登入表單
        var loginRequest = new
        {
            Username = "mars",
            Password = "!QAZ2wsx",
            CaptchaCode = "123456"
        };
        
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        
        stopwatch.Stop();

        // Assert
        Assert.NotNull(loginResponse);
        Assert.True(stopwatch.ElapsedMilliseconds < 30000, 
            $"完整登入流程時間 {stopwatch.ElapsedMilliseconds}ms 超過 30000ms 限制");
    }

    [Fact]
    public async Task LoginFlow_AverageLoginTime_ShouldBeLessThan1Second()
    {
        // Arrange
        const int iterations = 10;
        var loginTimes = new List<long>();

        // Act
        for (int i = 0; i < iterations; i++)
        {
            var loginRequest = new
            {
                Username = "mars",
                Password = "!QAZ2wsx",
                CaptchaCode = "123456"
            };

            var stopwatch = Stopwatch.StartNew();
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
            stopwatch.Stop();

            loginTimes.Add(stopwatch.ElapsedMilliseconds);
        }

        // Assert
        var averageTime = loginTimes.Average();
        Assert.True(averageTime < 1000, 
            $"平均登入時間 {averageTime}ms 超過 1000ms 目標");
    }

    [Fact]
    public async Task LoginFlow_ConcurrentLoginRequests_ShouldHandleLoad()
    {
        // Arrange
        const int concurrentRequests = 20;
        var tasks = new List<Task<HttpResponseMessage>>();

        var loginRequest = new
        {
            Username = "mars",
            Password = "!QAZ2wsx",
            CaptchaCode = "123456"
        };

        // Act
        var stopwatch = Stopwatch.StartNew();
        for (int i = 0; i < concurrentRequests; i++)
        {
            tasks.Add(_client.PostAsJsonAsync("/api/auth/login", loginRequest));
        }

        var responses = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        var processedRequests = responses.Count(r => r != null);
        Assert.True(processedRequests >= concurrentRequests * 0.95, 
            $"成功處理 {processedRequests}/{concurrentRequests} 個併發登入請求");
        
        Assert.True(stopwatch.ElapsedMilliseconds < 10000, 
            $"併發登入請求總時間 {stopwatch.ElapsedMilliseconds}ms 超過 10000ms 限制");
    }

    [Fact]
    public async Task LoginFlow_LogoutRequest_ShouldBeWithin500Ms()
    {
        // Arrange
        var stopwatch = Stopwatch.StartNew();

        // Act
        var response = await _client.PostAsync("/api/auth/logout", null);
        stopwatch.Stop();

        // Assert
        Assert.NotNull(response);
        Assert.True(stopwatch.ElapsedMilliseconds < 500, 
            $"登出請求時間 {stopwatch.ElapsedMilliseconds}ms 超過 500ms 限制");
    }
}
