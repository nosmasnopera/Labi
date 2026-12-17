using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Hosting;

/// <summary>
/// Превращает исключения приложения в ответы с описанием ошибки (RFC 9457 Problem Details).
/// Контроллеры сами не обрабатывают ошибки: достаточно бросить исключение нужного типа.
/// </summary>
public sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            ValidationException validation => (StatusCodes.Status400BadRequest, validation.Message),
            NotFoundException notFound => (StatusCodes.Status404NotFound, notFound.Message),
            ConflictException conflict => (StatusCodes.Status409Conflict, conflict.Message),
            UnauthorizedException unauthorized => (StatusCodes.Status401Unauthorized, unauthorized.Message),
            _ => (StatusCodes.Status500InternalServerError, "Внутренняя ошибка сервера"),
        };

        // Непредвиденные ошибки записываются в журнал с подробностями.
        if (statusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Необработанное исключение при запросе {Path}", httpContext.Request.Path);

        var problemDetails = new ProblemDetails { Status = statusCode, Title = title };
        if (exception is ValidationException withErrors)
            problemDetails.Extensions["errors"] = withErrors.Errors;

        httpContext.Response.StatusCode = statusCode;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }
}
