using Application.Login.DTOs;

namespace Application.Login.Interfaces;

public interface ILoginService
{
    Task<Result> Login(LoginDTO login);
    Task<Result<ResultLoginDTO>> VerificarCodigoEmailValido(CodigoLoginDTO codigoLoginDTO);
    Task<Result> CriarUsuario(CreateUsuarioDTO login);
    Task<Result<ResultLoginDTO>> RefreshToken(RefreshTokenRequestDTO refreshTokenDTO);
    Task<Result> Logout(string refreshToken, string usuarioId);
    Task<Result> LogoutAll(string usuarioId);
}
