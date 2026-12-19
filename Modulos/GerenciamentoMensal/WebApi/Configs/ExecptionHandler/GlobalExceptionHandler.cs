using Microsoft.AspNetCore.Diagnostics;
using WebApi.Configs.Models;

namespace WebApi.Configs.ExecptionHandler
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;
        private readonly IHostEnvironment _environment;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var statusCode = StatusCodes.Status500InternalServerError;
            _logger.LogError(
                exception,
                "Erro nao tratado em {Method} {Path}. TraceId: {TraceId}. StatusCode: {StatusCode}. Message: {Message}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                httpContext.TraceIdentifier,
                statusCode,
                exception.Message);

            var apiError = _environment.IsDevelopment()
                ? ApiResultError.Create(exception.Message)
                : ApiResultError.Create(Error.MensagemErroInternoPadrao);

            if (_environment.IsDevelopment() && exception.InnerException is not null)
                apiError.AddErro(exception.InnerException.Message);

            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response
                .WriteAsJsonAsync(apiError, cancellationToken);

            return true;
        }
    }
}
