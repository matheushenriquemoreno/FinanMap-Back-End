using System.Text.Json;
using Application.Login.DTOs;
using Application.Login.Interfaces;
using Domain.Login.Interfaces;
using WebApi.Configs;

namespace WebApi.Controllers
{
    public static class Login
    {
        public static RouteGroupBuilder MapLoginEndpoints(this IEndpointRouteBuilder enpointRouteBuilder)
        {
            var group = enpointRouteBuilder.MapGroup("/api/login");

            group.MapPost("", async (ILoginService loginService, LoginDTO login) =>
            {
                var result = await loginService.Login(login);

                return result.MapResult();
            }).RequireRateLimiting(RateLimitConfiguration.PoliticaLoginEnvio);

            group.MapPost("/Create", async (ILoginService loginService, CreateUsuarioDTO login) =>
            {
                var result = await loginService.CriarUsuario(login);

                return result.MapResult();
            }).RequireRateLimiting(RateLimitConfiguration.PoliticaLoginEnvio);

            group.MapPost("/validate-code", async (ILoginService loginService, CodigoLoginDTO codigoLoginDTO) =>
            {
                var result = await loginService.VerificarCodigoEmailValido(codigoLoginDTO);

                return result.MapResult();
            }).RequireRateLimiting(RateLimitConfiguration.PoliticaLoginValidacao);

            group.MapPost("/refresh", async (ILoginService loginService, RefreshTokenRequestDTO refreshTokenDTO) =>
            {
                var result = await loginService.RefreshToken(refreshTokenDTO);

                return result.MapResult();
            }).RequireRateLimiting(RateLimitConfiguration.PoliticaLoginValidacao);

            group.MapPost("/logout", async (HttpRequest request, ILoginService loginService, IUsuarioLogado usuarioLogado) =>
            {
                string? refreshToken = null;
                if (request.ContentLength is null or > 0)
                {
                    try
                    {
                        var dto = await request.ReadFromJsonAsync<RefreshTokenRequestDTO>();
                        refreshToken = dto?.RefreshToken;
                    }
                    catch (JsonException)
                    {
                        // Corpo vazio ou inválido não impede resposta 200 idempotente de logout
                    }
                }

                var result = await loginService.Logout(refreshToken!, usuarioLogado.Id);
                return result.MapResult();
            }).RequireAuthorization();

            group.MapPost("/logout-all", async (ILoginService loginService, IUsuarioLogado usuarioLogado) =>
            {
                var result = await loginService.LogoutAll(usuarioLogado.Id);
                return result.MapResult();
            }).RequireAuthorization();

            return group;
        }
    }
}
