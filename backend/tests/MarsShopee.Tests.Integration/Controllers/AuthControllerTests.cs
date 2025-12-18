using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MarsShopee.Web.Models;
using MarsShopee.Web.Models.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MarsShopee.Tests.Integration.Controllers;

public class AuthControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public AuthControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetCaptcha_ShouldReturnPngImage()
    {
        // Act
        var response = await _client.GetAsync("/api/auth/captcha");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);

        var content = await response.Content.ReadAsByteArrayAsync();
        Assert.True(content.Length > 0);
    }

    [Fact]
    public async Task Login_WithInvalidModelState_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = "",
            Password = "",
            CaptchaCode = ""
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithInvalidCaptcha_ShouldReturnBadRequest()
    {
        // Arrange
        await _client.GetAsync("/api/auth/captcha");

        var request = new LoginRequest
        {
            Username = "mars",
            Password = "!QAZ2wsx",
            CaptchaCode = "000000"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("驗證碼", result.Message);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        // Arrange
        var captchaResponse = await _client.GetAsync("/api/auth/captcha");
        var cookies = captchaResponse.Headers.GetValues("Set-Cookie");

        var clientWithCookies = _factory.CreateClient();
        foreach (var cookie in cookies)
        {
            clientWithCookies.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);
        }

        var request = new LoginRequest
        {
            Username = "invalid",
            Password = "wrongpassword",
            CaptchaCode = "123456"
        };

        // Act
        var response = await clientWithCookies.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task Logout_ShouldReturnSuccess()
    {
        // Act
        var response = await _client.PostAsync("/api/auth/logout", null);

        // Assert
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("登出成功", result.Message);
    }

    [Fact]
    public async Task GetCaptcha_AfterThreeFailedAttempts_ShouldGenerateNewCaptcha()
    {
        // Arrange
        var client = _factory.CreateClient();
        await client.GetAsync("/api/auth/captcha");

        var request = new LoginRequest
        {
            Username = "mars",
            Password = "!QAZ2wsx",
            CaptchaCode = "000000"
        };

        // Act - Attempt login 3 times with wrong captcha
        await client.PostAsJsonAsync("/api/auth/login", request);
        await client.PostAsJsonAsync("/api/auth/login", request);
        var response = await client.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("重新整理", result.Message);
    }
}
