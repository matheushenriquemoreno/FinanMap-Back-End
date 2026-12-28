using Domain.Login.Entity;

namespace Domain.Login.Repository;

public interface IRefreshTokenRepository
{
    Task<RefreshToken> Add(RefreshToken entity);
    Task<RefreshToken> GetByToken(string token);
    Task Delete(RefreshToken entity);
    Task DeleteByUsuarioId(string usuarioId);
    Task<RefreshToken> ConsumirPorTokenHashAsync(string tokenHash);
    Task<RefreshToken> ConsumirLegadoEmTextoClaroAsync(string tokenEmTextoClaro);
    Task DeleteByTokenHashAndUsuarioIdAsync(string tokenHash, string usuarioId);
    Task DeleteLegadoEmTextoClaroAsync(string tokenEmTextoClaro, string usuarioId);
}
