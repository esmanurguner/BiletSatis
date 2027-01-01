using System.Diagnostics;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SahneBilet.Domain.Exceptions;

namespace SahneBilet.API.Middleware;

/// <summary>
/// Tüm uygulama istisnalarını merkezi olarak yakalayıp tutarlı ProblemDetails JSON döndürür.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, detail) = MapException(exception);

        if (status >= 500)
        {
            _logger.LogError(exception, "Beklenmeyen sunucu hatası oluştu. TraceId: {TraceId}", httpContext.TraceIdentifier);
        }
        else
        {
            _logger.LogWarning("İstek işlenirken hata ({Status}): {Message}", status, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }

    private (int Status, string Title, string Detail) MapException(Exception exception) => exception switch
    {
        DomainException domainEx => (domainEx.StatusCode, domainEx.Title, domainEx.Message),
        ValidationException validationEx => (
            StatusCodes.Status400BadRequest,
            "Doğrulama hatası",
            string.Join(" ", validationEx.Errors.Select(e => e.ErrorMessage))),
        DbUpdateConcurrencyException => (
            StatusCodes.Status409Conflict,
            "Eşzamanlılık çakışması",
            "Seçilen koltuklardan biri az önce başka bir yolcu tarafından rezerve edildi. Lütfen koltuk haritasını yenileyiniz."),
        UnauthorizedAccessException => (
            StatusCodes.Status401Unauthorized,
            "Kimlik doğrulama gerekli",
            "Bu işlem için geçerli bir oturum açmanız gerekir."),
        _ => (
            StatusCodes.Status500InternalServerError,
            "Sunucu hatası",
            _environment.IsDevelopment()
                ? exception.Message
                : "Beklenmeyen bir sunucu hatası oluştu. Lütfen daha sonra tekrar deneyiniz.")
    };
}
