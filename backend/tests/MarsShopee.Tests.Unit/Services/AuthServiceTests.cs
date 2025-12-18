using MarsShopee.Core.Entities;
using MarsShopee.Infrastructure.Data;
using MarsShopee.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MarsShopee.Tests.Unit.Services;

public class AuthServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _authService = new AuthService(_context);

        SeedDatabase();
    }

    private void SeedDatabase()
    {
        var passwordHash = BCrypt.Net.BCrypt.HashPassword("!QAZ2wsx");
        _context.Users.Add(new User
        {
            Id = 1,
            Username = "mars",
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow
        });
        _context.SaveChanges();
    }

    [Fact]
    public async Task ValidateLoginAsync_WithValidCredentials_ShouldReturnTrue()
    {
        // Act
        var result = await _authService.ValidateLoginAsync("mars", "!QAZ2wsx");

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task ValidateLoginAsync_WithInvalidUsername_ShouldReturnFalse()
    {
        // Act
        var result = await _authService.ValidateLoginAsync("invalid", "!QAZ2wsx");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ValidateLoginAsync_WithInvalidPassword_ShouldReturnFalse()
    {
        // Act
        var result = await _authService.ValidateLoginAsync("mars", "wrongpassword");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void CreateSession_ShouldStoreUserInfoInSession()
    {
        // Arrange
        var session = new MockSession();

        // Act
        _authService.CreateSession(session, "mars", 1);

        // Assert
        Assert.Equal(1, _authService.GetUserId(session));
        Assert.Equal("mars", _authService.GetUsername(session));
        Assert.True(_authService.IsAuthenticated(session));
    }

    [Fact]
    public void ClearSession_ShouldRemoveAllSessionData()
    {
        // Arrange
        var session = new MockSession();
        _authService.CreateSession(session, "mars", 1);

        // Act
        _authService.ClearSession(session);

        // Assert
        Assert.False(_authService.IsAuthenticated(session));
        Assert.Null(_authService.GetUserId(session));
        Assert.Null(_authService.GetUsername(session));
    }

    [Fact]
    public void IsAuthenticated_WithoutSession_ShouldReturnFalse()
    {
        // Arrange
        var session = new MockSession();

        // Act
        var result = _authService.IsAuthenticated(session);

        // Assert
        Assert.False(result);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
