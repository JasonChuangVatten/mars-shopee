using MarsShopee.Core.Services;
using MarsShopee.Web.Models;
using MarsShopee.Web.Models.Auth;
using MarsShopee.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace MarsShopee.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthApiController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly CaptchaService _captchaService;
    private readonly ILogger<AuthApiController> _logger;

    public AuthApiController(
        AuthService authService,
        CaptchaService captchaService,
        ILogger<AuthApiController> logger)
    {
        _authService = authService;
        _captchaService = captchaService;
        _logger = logger;
    }

    [HttpGet("captcha")]
    public IActionResult GetCaptcha()
    {
        try
        {
            var attempts = _captchaService.GetAttempts(HttpContext.Session);

            if (attempts >= 3)
            {
                _captchaService.ResetCaptcha(HttpContext.Session);
            }

            var (code, imageBytes) = _captchaService.GenerateCaptcha();
            _captchaService.StoreCaptchaCode(HttpContext.Session, code);

            return File(imageBytes, "image/png");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate captcha");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "驗證碼生成失敗"
            });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                );

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "請填寫完整資訊",
                    Errors = errors
                });
            }

            if (!_captchaService.ValidateCaptcha(HttpContext.Session, request.CaptchaCode))
            {
                var attempts = _captchaService.GetAttempts(HttpContext.Session);
                var message = attempts >= 3
                    ? "驗證碼錯誤次數過多，請重新整理驗證碼"
                    : "驗證碼錯誤，請重新輸入";

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = message
                });
            }

            var isValid = await _authService.ValidateLoginAsync(request.Username, request.Password);

            if (!isValid)
            {
                _captchaService.ResetCaptcha(HttpContext.Session);

                return Unauthorized(new ApiResponse<object>
                {
                    Success = false,
                    Message = "帳號或密碼錯誤"
                });
            }

            // Login successful - reset captcha attempts
            _captchaService.ResetCaptcha(HttpContext.Session);
            _authService.CreateSession(HttpContext.Session, request.Username, 1);

            return Ok(new ApiResponse<LoginResponse>
            {
                Success = true,
                Message = "登入成功",
                Data = new LoginResponse
                {
                    Success = true,
                    Message = "登入成功",
                    RedirectUrl = "/Products"
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed for user {Username}", request.Username);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "登入失敗，請稍後再試"
            });
        }
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        try
        {
            _authService.ClearSession(HttpContext.Session);

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "登出成功"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Logout failed");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "登出失敗"
            });
        }
    }
}
