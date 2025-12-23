using MarsShopee.Core.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace MarsShopee.Tests.Unit.Services;

public class CaptchaServiceTests
{
    private readonly CaptchaService _captchaService;
    private readonly Mock<IConfiguration> _mockConfiguration;

    public CaptchaServiceTests()
    {
        _mockConfiguration = new Mock<IConfiguration>();
        
        // Mock the configuration section for Captcha:EnableValidation
        var mockSection = new Mock<IConfigurationSection>();
        mockSection.Setup(s => s.Value).Returns("true");
        _mockConfiguration.Setup(c => c.GetSection("Captcha:EnableValidation"))
            .Returns(mockSection.Object);
        
        _captchaService = new CaptchaService(_mockConfiguration.Object);
    }

    [Fact]
    public void GenerateCaptcha_ShouldReturnSixDigitCode()
    {
        // Act
        var (code, imageBytes) = _captchaService.GenerateCaptcha();

        // Assert
        Assert.NotNull(code);
        Assert.Equal(6, code.Length);
        Assert.All(code, c => Assert.True(char.IsDigit(c)));
    }

    [Fact]
    public void GenerateCaptcha_ShouldReturnValidPngImage()
    {
        // Act
        var (code, imageBytes) = _captchaService.GenerateCaptcha();

        // Assert
        Assert.NotNull(imageBytes);
        Assert.True(imageBytes.Length > 0);
        Assert.Equal(0x89, imageBytes[0]); // PNG signature
        Assert.Equal(0x50, imageBytes[1]);
        Assert.Equal(0x4E, imageBytes[2]);
        Assert.Equal(0x47, imageBytes[3]);
    }

    [Fact]
    public void ValidateCaptcha_WithCorrectCode_ShouldReturnTrue()
    {
        // Arrange
        var session = new MockSession();
        var code = "123456";
        _captchaService.StoreCaptchaCode(session, code);

        // Act
        var result = _captchaService.ValidateCaptcha(session, code);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void ValidateCaptcha_WithIncorrectCode_ShouldReturnFalse()
    {
        // Arrange
        var session = new MockSession();
        var code = "123456";
        _captchaService.StoreCaptchaCode(session, code);

        // Act
        var result = _captchaService.ValidateCaptcha(session, "654321");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void ValidateCaptcha_AfterThreeFailedAttempts_ShouldResetCaptcha()
    {
        // Arrange
        var session = new MockSession();
        var code = "123456";
        _captchaService.StoreCaptchaCode(session, code);

        // Act - 3 次錯誤嘗試
        _captchaService.ValidateCaptcha(session, "111111");
        _captchaService.ValidateCaptcha(session, "222222");
        _captchaService.ValidateCaptcha(session, "333333");

        // Assert - 驗證碼和嘗試次數都應該被清除
        Assert.Null(session.GetString("CaptchaCode"));
        Assert.Equal(0, _captchaService.GetAttempts(session)); // 已被重置為 0
    }

    [Fact]
    public void ResetCaptcha_ShouldClearSessionData()
    {
        // Arrange
        var session = new MockSession();
        _captchaService.StoreCaptchaCode(session, "123456");

        // Act
        _captchaService.ResetCaptcha(session);

        // Assert
        Assert.Null(session.GetString("CaptchaCode"));
        Assert.Equal(0, _captchaService.GetAttempts(session));
    }
}

public class MockSession : ISession
{
    private readonly Dictionary<string, byte[]> _sessionStorage = new();

    public string Id => "test-session-id";
    public bool IsAvailable => true;
    public IEnumerable<string> Keys => _sessionStorage.Keys;

    public void Clear() => _sessionStorage.Clear();

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task LoadAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public void Remove(string key) => _sessionStorage.Remove(key);

    public void Set(string key, byte[] value) => _sessionStorage[key] = value;

    public bool TryGetValue(string key, out byte[]? value)
    {
        return _sessionStorage.TryGetValue(key, out value);
    }
}
