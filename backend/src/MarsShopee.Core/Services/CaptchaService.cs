using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace MarsShopee.Core.Services;

public class CaptchaService
{
    private const int Width = 200;
    private const int Height = 80;
    private const string SessionKey = "CaptchaCode";
    private const string AttemptsKey = "CaptchaAttempts";
    private readonly bool _enableValidation;

    public CaptchaService(IConfiguration configuration)
    {
        _enableValidation = configuration.GetValue<bool>("Captcha:EnableValidation", true);
    }

    public (string Code, byte[] ImageBytes) GenerateCaptcha()
    {
        var code = Random.Shared.Next(100000, 999999).ToString();

        using var image = new Image<Rgba32>(Width, Height);

        image.Mutate(ctx =>
        {
            ctx.Fill(Color.White);

            var font = SystemFonts.CreateFont("Arial", 36, FontStyle.Bold);

            var textOptions = new RichTextOptions(font)
            {
                Origin = new PointF(20, 20),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };

            ctx.DrawText(textOptions, code, Color.Black);

            for (int i = 0; i < 5; i++)
            {
                var x1 = Random.Shared.Next(0, Width);
                var y1 = Random.Shared.Next(0, Height);
                var x2 = Random.Shared.Next(0, Width);
                var y2 = Random.Shared.Next(0, Height);
                ctx.DrawLine(Color.Gray, 1, new PointF(x1, y1), new PointF(x2, y2));
            }

            for (int i = 0; i < 50; i++)
            {
                var x = Random.Shared.Next(0, Width);
                var y = Random.Shared.Next(0, Height);
                ctx.FillPolygon(Color.LightGray, new PointF[] {
                    new PointF(x, y),
                    new PointF(x + 2, y),
                    new PointF(x + 2, y + 2),
                    new PointF(x, y + 2)
                });
            }
        });

        using var ms = new MemoryStream();
        image.SaveAsPng(ms);
        return (code, ms.ToArray());
    }

    public void StoreCaptchaCode(ISession session, string code)
    {
        session.SetString(SessionKey, code);
        session.SetInt32(AttemptsKey, 0);
    }

    public bool ValidateCaptcha(ISession session, string inputCode)
    {
        // Bypass validation in test mode with code "000000"
        if (!_enableValidation && inputCode == "000000")
        {
            // Reset attempts on successful validation (even in test mode)
            session.Remove(AttemptsKey);
            session.Remove(SessionKey);
            return true;
        }

        var storedCode = session.GetString(SessionKey);
        var attempts = session.GetInt32(AttemptsKey) ?? 0;

        if (string.IsNullOrEmpty(storedCode))
        {
            return false;
        }

        attempts++;
        session.SetInt32(AttemptsKey, attempts);

        if (storedCode == inputCode)
        {
            session.Remove(SessionKey);
            session.Remove(AttemptsKey);
            return true;
        }

        if (attempts >= 3)
        {
            session.Remove(SessionKey);
            session.Remove(AttemptsKey);
        }

        return false;
    }

    public int GetAttempts(ISession session)
    {
        return session.GetInt32(AttemptsKey) ?? 0;
    }

    public void ResetCaptcha(ISession session)
    {
        session.Remove(SessionKey);
        session.Remove(AttemptsKey);
    }
}
