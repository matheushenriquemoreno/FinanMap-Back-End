using Domain.Compartilhamento.Entity;
using SharedDomain.Entity;

namespace Domain.Login.Interfaces;

/// <summary>
/// Regras centralizadas de isolamento multi-tenant (ownership) e permissão de escrita em modo compartilhado.
/// Evita replicação de checagens manuais nos serviços e garante retorno consistente (Forbidden / NotFound).
/// </summary>
public static class UsuarioLogadoExtensions
{
    public const string MensagemSemPermissaoEscrita = "Você não tem permissão para realizar esta ação no modo somente leitura.";

    public static bool PodeEditar(this IUsuarioLogado usuarioLogado)
        => !usuarioLogado.EmModoCompartilhado || usuarioLogado.PermissaoAtual == NivelPermissao.Editar;

    public static Result ValidarPermissaoEscrita(this IUsuarioLogado usuarioLogado)
        => usuarioLogado.PodeEditar()
            ? Result.Success()
            : Result.Failure(Error.Forbidden(MensagemSemPermissaoEscrita));

    public static Result<T> ValidarPermissaoEscrita<T>(this IUsuarioLogado usuarioLogado)
        => usuarioLogado.PodeEditar()
            ? Result.Success<T>(default!)
            : Result.Failure<T>(Error.Forbidden(MensagemSemPermissaoEscrita));

    public static bool PertenceAoContexto(this IUsuarioLogado usuarioLogado, IEntidadeDoUsuario? entidade)
        => entidade is not null
           && string.Equals(entidade.UsuarioId, usuarioLogado.IdContextoDados, StringComparison.Ordinal);

    public static Result ValidarAcessoLeitura(
        this IUsuarioLogado usuarioLogado,
        IEntidadeDoUsuario? entidade,
        string mensagemNaoEncontrado)
        => usuarioLogado.PertenceAoContexto(entidade)
            ? Result.Success()
            : Result.Failure(Error.NotFound(mensagemNaoEncontrado));

    public static Result<T> ValidarAcessoLeitura<T>(
        this IUsuarioLogado usuarioLogado,
        IEntidadeDoUsuario? entidade,
        string mensagemNaoEncontrado)
        => usuarioLogado.PertenceAoContexto(entidade)
            ? Result.Success<T>(default!)
            : Result.Failure<T>(Error.NotFound(mensagemNaoEncontrado));

    public static Result ValidarAcessoEscrita(
        this IUsuarioLogado usuarioLogado,
        IEntidadeDoUsuario? entidade,
        string mensagemNaoEncontrado)
    {
        var permissao = usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        return usuarioLogado.ValidarAcessoLeitura(entidade, mensagemNaoEncontrado);
    }

    public static Result<T> ValidarAcessoEscrita<T>(
        this IUsuarioLogado usuarioLogado,
        IEntidadeDoUsuario? entidade,
        string mensagemNaoEncontrado)
    {
        var permissao = usuarioLogado.ValidarPermissaoEscrita<T>();
        if (permissao.IsFailure)
            return permissao;

        return usuarioLogado.ValidarAcessoLeitura<T>(entidade, mensagemNaoEncontrado);
    }
}
