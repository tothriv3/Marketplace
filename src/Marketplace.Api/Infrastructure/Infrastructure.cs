using System.Security.Claims;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Infrastructure;

/// <summary>Ошибка бизнес-логики с HTTP-кодом. Превращается в JSON { "error": "..." }.</summary>
public class ApiException : Exception
{
    public int StatusCode { get; }

    public ApiException(int statusCode, string message) : base(message) => StatusCode = statusCode;

    public static ApiException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
    public static ApiException NotFound(string message) => new(StatusCodes.Status404NotFound, message);
    public static ApiException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
    public static ApiException Forbidden(string message) => new(StatusCodes.Status403Forbidden, message);
    public static ApiException Unauthorized(string message) => new(StatusCodes.Status401Unauthorized, message);
}

/// <summary>Единая обработка ошибок: клиент всегда получает понятный текст.</summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException ex)
        {
            await WriteError(context, ex.StatusCode, ex.Message);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Ошибка сохранения в БД");
            await WriteError(context, StatusCodes.Status409Conflict,
                "Не удалось сохранить данные: нарушено ограничение базы данных.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Необработанная ошибка");
            await WriteError(context, StatusCodes.Status500InternalServerError, "Внутренняя ошибка сервера.");
        }
    }

    private static Task WriteError(HttpContext context, int status, string message)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new ErrorResponse { Error = message });
    }
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id текущего пользователя из JWT (claim "sub").</summary>
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue("sub");
        return int.TryParse(value, out var id)
            ? id
            : throw ApiException.Unauthorized("Требуется авторизация.");
    }
}
