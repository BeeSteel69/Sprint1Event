using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;

namespace Sprint1;

/// <summary>
/// Middleware для глобальной обработки исключений
/// </summary>
public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    /// <summary>
    /// Конструктор
    /// </summary>
    /// <param name="next"></param>
    /// <param name="problemDetailsService"></param>
    /// <param name="logger"></param>
    public GlobalExceptionHandlingMiddleware(
        RequestDelegate next,
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    /// <summary>
    /// Ключевой метод, который обрабатывает HTTP запрос
    /// </summary>
    /// <param name="httpContext"></param>
    /// <returns></returns>
    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await _next(httpContext);
        }
        catch (Exception ex)
        {
            await HandleException(httpContext, ex);
        }
    }

    private async Task HandleException(HttpContext httpContext, Exception ex)
    {
        _logger.LogError(
            ex,
            "Unhandled exception. Method={Method}, Path={Path}",
            httpContext.Request.Method,
            httpContext.Request.Path);

        if (httpContext.Response.HasStarted)
        {
            return;
        }

        var detail = ex switch
        {
            ValidationException or InvalidOperationException or KeyNotFoundException or NoAvailableSeatsException => ex.Message,
            _ => "Произошла внутренняя ошибка сервера. Обратитесь в поддержку, указав traceId."
        };


        var statusCode = MapStatusCode(ex);

        httpContext.Response.StatusCode = statusCode;

        var error = new ProblemDetails
        {
            Status = statusCode,
            Title = ReasonPhrases.GetReasonPhrase(statusCode),
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        await _problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = error,
            Exception = ex
        });
    }

    private static int MapStatusCode(Exception ex)
        => ex switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            InvalidOperationException or KeyNotFoundException => StatusCodes.Status404NotFound,
            NoAvailableSeatsException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };
}