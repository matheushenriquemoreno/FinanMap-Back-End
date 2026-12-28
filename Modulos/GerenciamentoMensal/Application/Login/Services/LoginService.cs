using Application.Email.Interfaces;
using Application.Login.DTOs;
using Application.Login.Interfaces;
using Domain.Entity;
using Domain.Event;
using Domain.Exceptions;
using Domain.Login.Entity;
using Domain.Login.Repository;
using Domain.Repository;
using MediatR;
using Microsoft.Extensions.Logging;
using SharedDomain.Exceptions;
using SharedDomain.Security;
using SharedDomain.Validator;

namespace Application.Login.Services;

public class LoginService : ILoginService
{
    private readonly ICodigoLoginRepository _codigoLoginRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IUsuarioEmailService _emailService;
    private readonly IServiceJWT _serviceJWT;
    private readonly IMediator _mediator;
    private readonly ILogger<LoginService> _logger;
    private static readonly TimeSpan CooldownReenvioCodigo = TimeSpan.FromSeconds(60);
    private const string MessageCodigoExpirado = "Codigo informado invalido, ou expirado.";
    private const string MessageRefreshTokenInvalido = "Refresh token invalido ou expirado.";
    private const string MessageCooldownCodigo = "Aguarde 1 minuto antes de solicitar um novo código.";

    public LoginService(
        ICodigoLoginRepository codigoLoginRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUsuarioEmailService emailService,
        IUsuarioRepository usuarioRepository,
        IServiceJWT serviceJWT,
        IMediator mediator,
        ILogger<LoginService> logger)
    {
        _codigoLoginRepository = codigoLoginRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _emailService = emailService;
        _usuarioRepository = usuarioRepository;
        _serviceJWT = serviceJWT;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Result> Login(LoginDTO login)
    {
        try
        {
            var emailNormalizado = NormalizarEmail(login?.Email);
            if (!EmailValidator.IsValidEmail(emailNormalizado))
            {
                _logger.LogWarning("Tentativa de login com e-mail invalido.");
                return Result.Failure(Error.NotFound("E-mail invalido!"));
            }

            Usuario usuario = await _usuarioRepository.GetByEmail(emailNormalizado);

            if (usuario is null)
            {
                _logger.LogWarning("Tentativa de login para e-mail nao cadastrado.");
                return Result.Failure(Error.NotFound("Certifique de ter realizado o cadastro!"));
            }

            var cooldownResult = await ValidarCooldownEnvioCodigo(usuario.Email);
            if (cooldownResult.IsFailure)
                return cooldownResult;

            await _codigoLoginRepository.DeleteByEmailAsync(usuario.Email);
            var codigo = CodigoLogin.Create(usuario.Email);

            await _codigoLoginRepository.Add(codigo);
            _logger.LogInformation("Codigo de login solicitado para o usuario {UsuarioId}", usuario.Id);

            return await EnviarCodigoLogin(false, usuario, codigo);
        }
        catch (Exception ex) when (ex is not DomainValidatorException)
        {
            return Result.Failure(Error.Exception(ex));
        }
    }

    public async Task<Result<ResultLoginDTO>> VerificarCodigoEmailValido(CodigoLoginDTO codigoLoginDTO)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(codigoLoginDTO?.Email) || string.IsNullOrWhiteSpace(codigoLoginDTO.Codigo))
                return Result.Failure<ResultLoginDTO>(Error.NotFound(MessageCodigoExpirado));

            var emailNormalizado = NormalizarEmail(codigoLoginDTO.Email);
            var codigoNormalizado = codigoLoginDTO.Codigo.Trim().ToUpperInvariant();
            var codigoHash = TokenSecurityHelper.ComputarHashSha256(codigoNormalizado);

            // Consumo atômico: impede replay concorrente e validação de código expirado/bloqueado
            var codigoLogin = await _codigoLoginRepository.ConsumirCodigoValidoAsync(emailNormalizado, codigoHash);

            if (codigoLogin == null)
            {
                await _codigoLoginRepository.RegistrarTentativaFalhaAsync(emailNormalizado);
                _logger.LogWarning("Tentativa de validar codigo de login invalido ou expirado.");
                return Result.Failure<ResultLoginDTO>(Error.NotFound(MessageCodigoExpirado));
            }

            var usuario = await _usuarioRepository.GetByEmail(codigoLogin.Email);
            if (usuario is null)
                return Result.Failure<ResultLoginDTO>(Error.NotFound(MessageCodigoExpirado));

            var result = await GerarTokensParaUsuario(usuario);
            _logger.LogInformation("Login realizado com sucesso para o usuario {UsuarioId}", usuario.Id);
            return Result.Success(result);
        }
        catch (Exception ex) when (ex is not DomainValidatorException)
        {
            return Result.Failure<ResultLoginDTO>(Error.Exception(ex));
        }
    }

    public async Task<Result<ResultLoginDTO>> RefreshToken(RefreshTokenRequestDTO refreshTokenDTO)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(refreshTokenDTO?.RefreshToken))
                return Result.Failure<ResultLoginDTO>(Error.NotFound(MessageRefreshTokenInvalido));

            var tokenHash = TokenSecurityHelper.ComputarHashSha256(refreshTokenDTO.RefreshToken);

            // Rotação atômica: FindOneAndDelete garante uso único mesmo sob requisições concorrentes.
            // Tokens legados (GUID em texto claro, anteriores ao hash SHA-256) são aceitos uma única vez
            // para migração silenciosa das sessões já existentes; em seguida são substituídos por token com hash.
            var refreshToken = Domain.Login.Entity.RefreshToken.EhTokenLegado(refreshTokenDTO.RefreshToken)
                ? await _refreshTokenRepository.ConsumirLegadoEmTextoClaroAsync(refreshTokenDTO.RefreshToken)
                : await _refreshTokenRepository.ConsumirPorTokenHashAsync(tokenHash);

            if (refreshToken == null)
                return Result.Failure<ResultLoginDTO>(Error.NotFound(MessageRefreshTokenInvalido));

            var usuario = await _usuarioRepository.GetById(refreshToken.UsuarioId);

            if (usuario is null)
                return Result.Failure<ResultLoginDTO>(Error.NotFound(MessageRefreshTokenInvalido));

            var result = await GerarTokensParaUsuario(usuario);
            return Result.Success(result);
        }
        catch (Exception ex) when (ex is not DomainValidatorException)
        {
            return Result.Failure<ResultLoginDTO>(Error.Exception(ex));
        }
    }

    public async Task<Result> Logout(string refreshToken, string usuarioId)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(refreshToken) && !string.IsNullOrWhiteSpace(usuarioId))
            {
                if (Domain.Login.Entity.RefreshToken.EhTokenLegado(refreshToken))
                {
                    await _refreshTokenRepository.DeleteLegadoEmTextoClaroAsync(refreshToken, usuarioId);
                }
                else
                {
                    var tokenHash = TokenSecurityHelper.ComputarHashSha256(refreshToken);
                    await _refreshTokenRepository.DeleteByTokenHashAndUsuarioIdAsync(tokenHash, usuarioId);
                }
            }

            return Result.Success();
        }
        catch (Exception ex) when (ex is not DomainValidatorException)
        {
            return Result.Failure(Error.Exception(ex));
        }
    }

    public async Task<Result> LogoutAll(string usuarioId)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(usuarioId))
                await _refreshTokenRepository.DeleteByUsuarioId(usuarioId);

            return Result.Success();
        }
        catch (Exception ex) when (ex is not DomainValidatorException)
        {
            return Result.Failure(Error.Exception(ex));
        }
    }

    public async Task<Result> CriarUsuario(CreateUsuarioDTO usuarioDTO)
    {
        try
        {
            var emailNormalizado = NormalizarEmail(usuarioDTO?.Email);
            Usuario usuario = await _usuarioRepository.GetByEmail(emailNormalizado);

            if (usuario is not null)
            {
                _logger.LogWarning("Tentativa de cadastro com e-mail ja existente.");
                return Result.Failure(Error.Validation("E-mail já cadastrado!"));
            }

            var cooldownResult = await ValidarCooldownEnvioCodigo(emailNormalizado);
            if (cooldownResult.IsFailure)
                return cooldownResult;

            usuario = new Usuario(usuarioDTO.Nome, emailNormalizado);
            await _usuarioRepository.Add(usuario);
            await _mediator.Publish(new UsuarioCriadoEvent(usuario));
            _logger.LogInformation("Novo cadastro realizado para o usuario {UsuarioId}", usuario.Id);

            await _codigoLoginRepository.DeleteByEmailAsync(usuario.Email);
            var codigo = CodigoLogin.Create(usuario.Email);
            await _codigoLoginRepository.Add(codigo);

            return await EnviarCodigoLogin(true, usuario, codigo);
        }
        catch (RegistroDuplicadoException)
        {
            return Result.Failure(Error.Validation("E-mail já cadastrado!"));
        }
        catch (Exception ex) when (ex is not DomainValidatorException)
        {
            return Result.Failure(Error.Exception(ex));
        }
    }

    private async Task<Result> ValidarCooldownEnvioCodigo(string emailNormalizado)
    {
        var ultimoCodigo = await _codigoLoginRepository.ObterMaisRecentePorEmailAsync(emailNormalizado);
        if (ultimoCodigo is not null && (DateTime.UtcNow - ultimoCodigo.DataCriacao) < CooldownReenvioCodigo)
            return Result.Failure(Error.Validation(MessageCooldownCodigo));

        return Result.Success();
    }

    private static string NormalizarEmail(string email)
        => email?.Trim().ToLowerInvariant() ?? string.Empty;

    private async Task<ResultLoginDTO> GerarTokensParaUsuario(Usuario usuario)
    {
        // Gera JWT (CPU-bound, sem I/O) antes de ir ao banco
        var tokenAcess = _serviceJWT.CriarToken(usuario);
        var novoRefreshToken = Domain.Login.Entity.RefreshToken.Create(usuario.Id);

        // Persiste apenas o hash do refresh token; devolve o valor em claro uma única vez
        await _refreshTokenRepository.Add(novoRefreshToken);

        return new ResultLoginDTO(tokenAcess, novoRefreshToken.TokenEmClaro, usuario.Nome);
    }

    private async Task<Result> EnviarCodigoLogin(bool primeiroLogin, Usuario usuario, CodigoLogin codigo)
    {
        Result resultEmailEnviado = await _emailService.EnviarEmailParaLogin(primeiroLogin, usuario.Email, codigo);

        if (resultEmailEnviado.IsSucess)
        {
            return Result.Success();
        }

        await _codigoLoginRepository.Delete(codigo);
        return Result.Failure();
    }

}
