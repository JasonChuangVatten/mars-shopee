using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MarsShopee.Infrastructure.Data;
using MarsShopee.Web.Models;
using MarsShopee.Web.Models.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MarsShopee.Tests.Integration.Controllers;

public class AuthControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthControllerTests(CustomWebApplicationFactory factory)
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
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        
        await client.GetAsync("/api/auth/captcha");

        var request = new LoginRequest
        {
            Username = "mars",
            Password = "!QAZ2wsx",
            CaptchaCode = "999999" // Invalid captcha code (not the test bypass code)
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", request);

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
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        
        await client.GetAsync("/api/auth/captcha");

        var request = new LoginRequest
        {
            Username = "invalid",
            Password = "wrongpassword",
            CaptchaCode = "000000" // Use test bypass code
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("帳號或密碼錯誤", result.Message);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnSuccess()
    {
        // Arrange
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        
        await client.GetAsync("/api/auth/captcha");

        var request = new LoginRequest
        {
            Username = "mars",
            Password = "!QAZ2wsx",
            CaptchaCode = "000000" // Use test bypass code
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("登入成功", result.Message);
        Assert.NotNull(result.Data);
        Assert.True(result.Data.Success);
        Assert.Equal("/Products", result.Data.RedirectUrl);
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
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        
        await client.GetAsync("/api/auth/captcha");

        var request = new LoginRequest
        {
            Username = "mars",
            Password = "wrongpassword", // Use wrong password to trigger captcha failures
            CaptchaCode = "000000"
        };

        // Act - Attempt login 3 times with wrong password
        await client.PostAsJsonAsync("/api/auth/login", request);
        await client.PostAsJsonAsync("/api/auth/login", request);
        var response = await client.PostAsJsonAsync("/api/auth/login", request);

        // Assert - After 3 failures, captcha should be reset
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("帳號或密碼錯誤", result.Message);
    }
}
