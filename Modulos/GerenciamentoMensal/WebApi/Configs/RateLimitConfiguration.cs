using System.Threading.RateLimiting;
using Domain.Entity;
using WebApi.Configs.Models;

namespace WebApi.Configs;

public static class RateLimitConfiguration
{
    public const string PoliticaLoginEnvio = "LoginEnvio";
    public const string PoliticaLoginValidacao = "LoginValidacao";
    public const string PoliticaCompartilhamentoConvite = "CompartilhamentoConvite";

    public static IServiceCollection AddPoliticasRateLimit(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(
                    ApiResultError.Create("Muitas requisições. Aguarde um momento e tente novamente."),
                    cancellationToken);
            };

            options.AddPolicy(PoliticaLoginEnvio, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ObterChaveIp(httpContext),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            options.AddPolicy(PoliticaLoginValidacao, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ObterChaveIp(httpContext),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            options.AddPolicy(PoliticaCompartilhamentoConvite, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ObterChaveUsuarioOuIp(httpContext),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromHours(1),
                        QueueLimit = 0
                    }));
        });

        return services;
    }

    private static string ObterChaveIp(HttpContext httpContext)
        => httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";

    private static string ObterChaveUsuarioOuIp(HttpContext httpContext)
    {
        var usuarioId = httpContext.User?.Claims
            .FirstOrDefault(x => x.Type == nameof(Usuario.Id))
            ?.Value;

        return !string.IsNullOrWhiteSpace(usuarioId)
            ? $"usuario:{usuarioId}"
            : $"ip:{ObterChaveIp(httpContext)}";
    }
}
