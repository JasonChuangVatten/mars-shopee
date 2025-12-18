using MarsShopee.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace MarsShopee.Web.Services;

public class AuthService
{
    private readonly ApplicationDbContext _context;
    private const string UserSessionKey = "UserId";
    private const string UsernameSessionKey = "Username";

    public AuthService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ValidateLoginAsync(string username, string password)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null)
        {
            return false;
        }

        return BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
    }

    public void CreateSession(ISession session, string username, int userId)
    {
        session.SetInt32(UserSessionKey, userId);
        session.SetString(UsernameSessionKey, username);
    }

    public void ClearSession(ISession session)
    {
        session.Clear();
    }

    public bool IsAuthenticated(ISession session)
    {
        return session.GetInt32(UserSessionKey).HasValue;
    }

    public int? GetUserId(ISession session)
    {
        return session.GetInt32(UserSessionKey);
    }

    public string? GetUsername(ISession session)
    {
        return session.GetString(UsernameSessionKey);
    }
}
