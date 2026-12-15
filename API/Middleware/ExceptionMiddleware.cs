using System.Net;
using System.Text.Json;
using Application.Exceptions;
using Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace API.Middleware;

/// <summary>
/// Middleware global de manejo de excepciones que responde en formato ProblemDetails (RFC 7807)
/// sin exponer stack traces ni detalles internos.
/// </summary>
public sealed class ExceptionMiddleware(
    RequestDelegate next,
    ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail) = exception switch
        {
            DomainException domainEx => (HttpStatusCode.BadRequest, "Regla de negocio inválida", domainEx.Message),
            UnauthorizedException unauthorizedEx => (HttpStatusCode.Unauthorized, "No autorizado", unauthorizedEx.Message),
            ForbiddenException forbiddenEx => (HttpStatusCode.Forbidden, "Acceso denegado", forbiddenEx.Message),
            NotFoundException notFoundEx => (HttpStatusCode.NotFound, "Recurso no encontrado", notFoundEx.Message),
            ConflictException conflictEx => (HttpStatusCode.Conflict, "Conflicto de estado o unicidad", conflictEx.Message),
            _ => (HttpStatusCode.InternalServerError, "Error interno del servidor", "Ocurrió un error inesperado procesando la solicitud.")
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            var remoteIp = context.Connection.RemoteIpAddress?.ToString() ?? "local";
            logger.LogError(
                exception,
                "Error no controlado en {Method} {Path} TraceId={TraceId} RemoteIp={RemoteIp}",
                context.Request.Method,
                context.Request.Path.Value,
                context.TraceIdentifier,
                remoteIp);
        }

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
