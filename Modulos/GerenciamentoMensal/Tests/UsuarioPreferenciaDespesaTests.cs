using System.Linq.Expressions;
using Application.DTOs;
using Application.Implementacoes;
using Domain.Compartilhamento.Entity;
using Domain.Entity;
using Domain.Enums;
using Domain.Login.Interfaces;
using Domain.Repository;
using Infra.Data.Mongo.Mappings;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using Xunit;

namespace Tests;

public class UsuarioPreferenciaDespesaTests
{
    [Fact]
    public void UsuarioNovo_PreferenciaDespesaNasceFalse()
    {
        var usuario = CriarUsuario("usuario-novo");

        Assert.False(usuario.PermitirMarcarComoPagaEmMesesFuturos);
    }

    [Fact]
    public void DocumentoLegadoSemPreferenciaDespesa_UsaFalseEPreservaCampos()
    {
        new UsuarioMapping().RegisterMap(null!);
        var documentoLegado = new BsonDocument
        {
            { "Nome", "Usuário legado" },
            { "Email", "legado-despesa@finanmap.com" },
            { "AvatarId", "avatar-02" },
            { "ReceberNotificacoesCustosFixos", false }
        };

        var usuario = BsonSerializer.Deserialize<Usuario>(documentoLegado);
        var documentoAtualizado = usuario.ToBsonDocument();

        Assert.False(usuario.PermitirMarcarComoPagaEmMesesFuturos);
        Assert.Equal("Usuário legado", documentoAtualizado["Nome"].AsString);
        Assert.Equal("legado-despesa@finanmap.com", documentoAtualizado["Email"].AsString);
        Assert.Equal("avatar-02", documentoAtualizado["AvatarId"].AsString);
        Assert.False(documentoAtualizado["ReceberNotificacoesCustosFixos"].AsBoolean);
        Assert.False(documentoAtualizado["PermitirMarcarComoPagaEmMesesFuturos"].AsBoolean);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ObterConfiguracaoDespesa_RetornaValorPersistido(bool valor)
    {
        var usuario = CriarUsuario("usuario-config");
        usuario.PermitirMarcarComoPagaEmMesesFuturos = valor;
        var repositorio = new UsuarioRepositoryFake(usuario);
        var service = new ServiceUsuario(new UsuarioLogadoFake(usuario), repositorio);

        var configuracao = await service.ObterConfiguracaoDespesaAsync();

        Assert.Equal(valor, configuracao.PermitirMarcarComoPagaEmMesesFuturos);
        Assert.Equal("usuario-config", repositorio.IdConsultado);
    }

    [Fact]
    public async Task AtualizarConfiguracaoDespesa_PersisteSomentePreferenciaEPreservaCampos()
    {
        var usuario = CriarUsuario("usuario-config");
        usuario.AtualizarAvatar("avatar-03");
        usuario.ReceberNotificacoesCustosFixos = false;
        var repositorio = new UsuarioRepositoryFake(usuario);
        var service = new ServiceUsuario(new UsuarioLogadoFake(usuario), repositorio);

        var resultado = await service.AtualizarConfiguracaoDespesaAsync(new DespesaConfiguracaoDTO
        {
            PermitirMarcarComoPagaEmMesesFuturos = true
        });

        Assert.True(resultado.IsSucess);
        Assert.Same(usuario, repositorio.UsuarioAtualizado);
        Assert.Equal("usuario-config", repositorio.IdConsultado);
        Assert.True(usuario.PermitirMarcarComoPagaEmMesesFuturos);
        Assert.Equal("Usuário usuario-config", usuario.Nome);
        Assert.Equal("usuario-config@finanmap.com", usuario.Email);
        Assert.Equal("avatar-03", usuario.AvatarId);
        Assert.False(usuario.ReceberNotificacoesCustosFixos);

        var configuracao = await service.ObterConfiguracaoDespesaAsync();
        Assert.True(configuracao.PermitirMarcarComoPagaEmMesesFuturos);
    }

    [Fact]
    public async Task AtualizarConfiguracaoDespesa_False_DesligaPreferencia()
    {
        var usuario = CriarUsuario("usuario-config");
        usuario.PermitirMarcarComoPagaEmMesesFuturos = true;
        var repositorio = new UsuarioRepositoryFake(usuario);
        var service = new ServiceUsuario(new UsuarioLogadoFake(usuario), repositorio);

        var resultado = await service.AtualizarConfiguracaoDespesaAsync(new DespesaConfiguracaoDTO
        {
            PermitirMarcarComoPagaEmMesesFuturos = false
        });

        Assert.True(resultado.IsSucess);
        Assert.False(usuario.PermitirMarcarComoPagaEmMesesFuturos);
        Assert.False((await service.ObterConfiguracaoDespesaAsync()).PermitirMarcarComoPagaEmMesesFuturos);
    }

    [Fact]
    public async Task AtualizarConfiguracaoDespesa_UsuarioInexistente_RetornaNotFoundSemAtualizar()
    {
        var usuario = CriarUsuario("usuario-config");
        var repositorio = new UsuarioRepositoryFake(usuario) { RetornarNulo = true };
        var service = new ServiceUsuario(new UsuarioLogadoFake(usuario), repositorio);

        var resultado = await service.AtualizarConfiguracaoDespesaAsync(new DespesaConfiguracaoDTO
        {
            PermitirMarcarComoPagaEmMesesFuturos = true
        });

        Assert.True(resultado.IsFailure);
        Assert.Equal(TypeError.NotFound, resultado.Error.GetType());
        Assert.Null(repositorio.UsuarioAtualizado);
        Assert.False(usuario.PermitirMarcarComoPagaEmMesesFuturos);
    }

    [Fact]
    public async Task ConfiguracaoDespesa_EmModoCompartilhado_LeEGravaUsuarioAutenticado()
    {
        var usuarioAutenticado = CriarUsuario("usuario-autenticado");
        var proprietarioCompartilhado = CriarUsuario("proprietario-compartilhado");
        proprietarioCompartilhado.PermitirMarcarComoPagaEmMesesFuturos = true;
        var usuarioLogado = new UsuarioLogadoFake(usuarioAutenticado, proprietarioCompartilhado);
        var repositorio = new UsuarioRepositoryFake(usuarioAutenticado);
        var service = new ServiceUsuario(usuarioLogado, repositorio);

        var configuracaoInicial = await service.ObterConfiguracaoDespesaAsync();
        Assert.False(configuracaoInicial.PermitirMarcarComoPagaEmMesesFuturos);

        var resultado = await service.AtualizarConfiguracaoDespesaAsync(new DespesaConfiguracaoDTO
        {
            PermitirMarcarComoPagaEmMesesFuturos = true
        });

        Assert.True(resultado.IsSucess);
        Assert.Equal("usuario-autenticado", repositorio.IdConsultado);
        Assert.True(usuarioAutenticado.PermitirMarcarComoPagaEmMesesFuturos);
        Assert.True(proprietarioCompartilhado.PermitirMarcarComoPagaEmMesesFuturos);
        Assert.Same(usuarioAutenticado, repositorio.UsuarioAtualizado);
    }

    private static Usuario CriarUsuario(string id) =>
        new($"Usuário {id}", $"{id}@finanmap.com") { Id = id };

    private sealed class UsuarioLogadoFake(Usuario usuario, Usuario? usuarioContexto = null) : IUsuarioLogado
    {
        public string Id => usuario.Id;
        public Usuario Usuario => usuario;
        public string IdContextoDados => UsuarioContextoDados.Id;
        public Usuario UsuarioContextoDados => usuarioContexto ?? usuario;
        public bool EmModoCompartilhado => usuarioContexto is not null;
        public NivelPermissao? PermissaoAtual => EmModoCompartilhado ? NivelPermissao.Editar : null;
    }

    private sealed class UsuarioRepositoryFake(Usuario usuario) : IUsuarioRepository
    {
        public string? IdConsultado { get; private set; }
        public Usuario? UsuarioAtualizado { get; private set; }
        public bool RetornarNulo { get; init; }

        public Task<Usuario> GetById(string id)
        {
            IdConsultado = id;
            return Task.FromResult(RetornarNulo ? null! : usuario);
        }

        public Task<Usuario> Update(Usuario entity)
        {
            UsuarioAtualizado = entity;
            return Task.FromResult(entity);
        }

        public Task<Usuario> Add(Usuario entity) => throw new NotSupportedException();
        public Task<List<Usuario>> Add(List<Usuario> entity) => throw new NotSupportedException();
        public Task Delete(Usuario entity) => throw new NotSupportedException();
        public Task<List<Usuario>> GetByIds(List<string> ids) => throw new NotSupportedException();
        public Task<IEnumerable<Usuario>> GetWhere(Expression<Func<Usuario, bool>> filtro) =>
            throw new NotSupportedException();
        public Task<Usuario> GetByEmail(string email) => throw new NotSupportedException();
        public Task<List<string>> FiltrarUsuariosComNotificacaoAtiva(List<string> usuarioIds) =>
            throw new NotSupportedException();
    }
}
