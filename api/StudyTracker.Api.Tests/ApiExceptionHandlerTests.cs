using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Hosting;

namespace StudyTracker.Api.Tests;

public class ApiExceptionHandlerTests
{
    private readonly RecordingProblemDetailsService problemDetails = new();
    private readonly ApiExceptionHandler handler;

    public ApiExceptionHandlerTests()
    {
        handler = new ApiExceptionHandler(problemDetails, NullLogger<ApiExceptionHandler>.Instance);
    }

    [Theory]
    [InlineData(nameof(ValidationException), StatusCodes.Status400BadRequest)]
    [InlineData(nameof(NotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(nameof(ConflictException), StatusCodes.Status409Conflict)]
    [InlineData(nameof(UnauthorizedException), StatusCodes.Status401Unauthorized)]
    [InlineData(nameof(InvalidOperationException), StatusCodes.Status500InternalServerError)]
    public async Task MapsExceptionToStatusCode(string exceptionType, int expectedStatus)
    {
        var context = await HandleAsync(CreateException(exceptionType));

        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.Equal(expectedStatus, problemDetails.Last?.Status);
    }

    [Fact]
    public async Task PutsFieldErrorsIntoProblemDetails()
    {
        await HandleAsync(new ValidationException("note", "Максимум 100 символов"));

        var errors = Assert.IsType<Dictionary<string, string[]>>(problemDetails.Last?.Extensions["errors"]);
        Assert.Equal(["Максимум 100 символов"], errors["note"]);
    }

    [Fact]
    public async Task HidesDetailsOfUnexpectedException()
    {
        await HandleAsync(new InvalidOperationException("секретные подробности"));

        Assert.Equal("Внутренняя ошибка сервера", problemDetails.Last?.Title);
        Assert.DoesNotContain("секретные подробности", problemDetails.Last?.Title);
    }

    private async Task<DefaultHttpContext> HandleAsync(Exception exception)
    {
        var context = new DefaultHttpContext();
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);
        Assert.True(handled);
        return context;
    }

    private static Exception CreateException(string exceptionType)
    {
        return exceptionType switch
        {
            nameof(ValidationException) => new ValidationException("note", "Ошибка в поле"),
            nameof(NotFoundException) => new NotFoundException("Не найдено"),
            nameof(ConflictException) => new ConflictException("Конфликт"),
            nameof(UnauthorizedException) => new UnauthorizedException("Нет входа"),
            _ => new InvalidOperationException("Неожиданная ошибка"),
        };
    }

    /// <summary>Вместо записи в ответ запоминает описание ошибки, которое передал обработчик.</summary>
    private sealed class RecordingProblemDetailsService : IProblemDetailsService
    {
        public ProblemDetails? Last { get; private set; }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            Last = context.ProblemDetails;
            context.HttpContext.Response.StatusCode = context.ProblemDetails.Status
                ?? StatusCodes.Status500InternalServerError;
            return ValueTask.FromResult(true);
        }

        public async ValueTask WriteAsync(ProblemDetailsContext context)
        {
            await TryWriteAsync(context);
        }
    }
}
