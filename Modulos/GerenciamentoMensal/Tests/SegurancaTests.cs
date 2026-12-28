using System.Linq.Expressions;
using Application.DTOs;
using Application.Email.DTOs;
using Application.Email.Htmls;
using Application.Email.Interfaces;
using Application.Implementacoes;
using Application.Login.DTOs;
using Application.Login.Interfaces;
using Application.Login.Services;
using Application.MetaFinanceira.DTOs;
using Application.MetaFinanceira.Service;
using Application.ReplicarTransacao.DTOs;
using Application.ReplicarTransacao.Implementacoes;
using Application.Service;
using Application.Services;
using Application.Shared.Transacao.DTOs;
using Domain;
using Domain.Compartilhamento.Entity;
using Domain.Entity;
using Domain.Enum;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Login.Entity;
using Domain.Login.Interfaces;
using Domain.Login.Repository;
using Domain.MetaFinanceira.Repository;
using Domain.Relatorios.AcumuladoMensal;
using Domain.Relatorios.Entity;
using Domain.Repository;
using Infra.Data.Mongo.RepositoryBase;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using SharedDomain.Exceptions;
using SharedDomain.Security;
using Xunit;

namespace Tests;

public class SegurancaTests
{
    private const string UsuarioAId = "507f1f77bcf86cd799439011";
    private const string UsuarioBId = "507f1f77bcf86cd799439022";
    private const string CategoriaAId = "507f1f77bcf86cd799439031";
    private const string CategoriaBId = "507f1f77bcf86cd799439032";
    private const string RegistroBId = "507f1f77bcf86cd799439042";

    #region BE-SEC-01 — Isolamento Multi-Tenant e Somente Leitura

    [Fact]
    public async Task CategoriaService_UsuarioNaoAcessaNemAlteraCategoriaDeTerceiro()
    {
        var categoriaB = new Categoria("Privada", TipoCategoria.Despesa, UsuarioBId) { Id = CategoriaBId };
        var repo = new CategoriaRepoFake([categoriaB]);
        var service = new CategoriaService(repo, CriarUsuarioLogado(UsuarioAId));

        Assert.Equal(TypeError.NotFound, (await service.ObterPeloID(CategoriaBId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Atualizar(new UpdateCategoriaDTO { Id = CategoriaBId, Nome = "Hack" })).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Excluir(CategoriaBId)).Error.GetType());
        Assert.Equal("Privada", categoriaB.Nome);
        Assert.Single(repo.Itens);
    }

    [Fact]
    public async Task DespesaService_UsuarioNaoAcessaNemManipulaDespesaOuAgrupadoraDeTerceiro()
    {
        var usuarioB = CriarUsuario(UsuarioBId, "b@finanmap.com");
        var catB = new Categoria("Cat B", TipoCategoria.Despesa, UsuarioBId) { Id = CategoriaBId };
        var catA = new Categoria("Cat A", TipoCategoria.Despesa, UsuarioAId) { Id = CategoriaAId };
        var agrupadoraB = new Despesa(2026, 9, "Fatura B", 200m, catB, usuarioB) { Id = "507f1f77bcf86cd799439051" };
        agrupadoraB.MarcarDespesaComoAgrupadora();
        var filhaB = new Despesa(2026, 9, "Item B", 50m, catB, usuarioB) { Id = RegistroBId, DespesaOrigemId = "lote-b" };
        filhaB.AdicionarDespesaAgrupadora(agrupadoraB);

        var despesaRepo = new DespesaRepoFake([agrupadoraB, filhaB]);
        var categoriaRepo = new CategoriaRepoFake([catA, catB]);
        var service = new DespesaService(despesaRepo, categoriaRepo, new AcumuladoFake(), CriarUsuarioLogado(UsuarioAId));

        Assert.Equal(TypeError.NotFound, (await service.ObterPeloID(RegistroBId)).Error.GetType());
        Assert.Empty(await service.ObterDespesasDaAgrupadora(agrupadoraB.Id));
        Assert.Equal(TypeError.NotFound, (await service.MarcarComoPaga(RegistroBId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.DesmarcarComoPaga(RegistroBId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Excluir(RegistroBId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.AtualizarValor(new UpdateValorTransacaoDTO { Id = RegistroBId, Valor = 999m })).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Atualizar(new UpdateDespesaDTO { Id = RegistroBId, CategoriaId = CategoriaAId, Descricao = "X", Valor = 10m })).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.AtualizarDespesaEmLoteAsync(RegistroBId, new AtualizarLoteDespesaDTO { NovaCategoriaId = CategoriaAId, NovaDescricao = "X", NovoValor = 10m })).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.ExcluirDespesaEmLoteAsync(RegistroBId, ModificadorLote.ApenasEsta)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Adicionar(new CreateDespesaDTO { Ano = 2026, Mes = 9, Descricao = "X", Valor = 10m, CategoriaId = CategoriaBId })).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Adicionar(new CreateDespesaDTO { Ano = 2026, Mes = 9, Descricao = "X", Valor = 10m, CategoriaId = CategoriaAId, IdDespesaAgrupadora = agrupadoraB.Id })).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.LancarDespesaEmLoteAsync(new LancarDespesaLoteDTO { AnoInicial = 2026, MesInicial = 9, QuantidadeMeses = 2, Descricao = "X", ValorTotal = 20m, CategoriaId = CategoriaAId, IdDespesaAgrupadora = agrupadoraB.Id })).Error.GetType());
        Assert.False(filhaB.Paga);
        Assert.Equal(2, despesaRepo.Itens.Count);
    }

    [Fact]
    public async Task MetaFinanceiraService_UsuarioNaoAcessaNemManipulaMetaDeTerceiro()
    {
        var metaB = new MetaFinanceira("Reserva B", 1000m, DateTime.Today.AddDays(30), CategoriaIconeMeta.Viagem, CriarUsuario(UsuarioBId, "b@finanmap.com"))
        {
            Id = RegistroBId
        };
        metaB.AdicionarContribuicao(100m, DateTime.Today);
        var contribId = metaB.Contribuicoes.Single().Id;

        var repo = new MetaRepoFake([metaB]);
        var service = new MetaFinanceiraService(repo, CriarUsuarioLogado(UsuarioAId));

        Assert.Equal(TypeError.NotFound, (await service.ObterPeloID(RegistroBId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Atualizar(new UpdateMetaFinanceiraDTO { Id = RegistroBId, Nome = "Hack", ValorAlvo = 1m, DataLimite = DateTime.Today.AddDays(10) })).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Excluir(RegistroBId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Arquivar(RegistroBId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.Desarquivar(RegistroBId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.AdicionarContribuicao(RegistroBId, new ContribuicaoDTO { Valor = 50m, Data = DateTime.Today })).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.RemoverContribuicao(RegistroBId, contribId)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await service.EditarContribuicao(RegistroBId, new UpdateContribuicaoDTO { ContribuicaoId = contribId, Valor = 1m })).Error.GetType());
        Assert.Single(metaB.Contribuicoes);
        Assert.False(metaB.Arquivada);
    }

    [Fact]
    public async Task RendimentoEInvestimentoService_BloqueiamBolaEMetaDeTerceiro()
    {
        var usuarioB = CriarUsuario(UsuarioBId, "b@finanmap.com");
        var catA = new Categoria("Cat A", TipoCategoria.Investimento, UsuarioAId) { Id = CategoriaAId };
        var catB = new Categoria("Cat B", TipoCategoria.Rendimento, UsuarioBId) { Id = CategoriaBId };
        var catInvB = new Categoria("Cat Inv B", TipoCategoria.Investimento, UsuarioBId) { Id = "507f1f77bcf86cd799439033" };

        var rendB = new Rendimento(2026, 9, "Salario B", 5000m, catB, usuarioB) { Id = "507f1f77bcf86cd799439061" };
        var invB = new Investimento(2026, 9, "CDB B", 1000m, catInvB, usuarioB) { Id = "507f1f77bcf86cd799439062" };
        var metaB = new MetaFinanceira("Meta B", 5000m, DateTime.Today.AddDays(30), CategoriaIconeMeta.Educacao, usuarioB) { Id = "507f1f77bcf86cd799439063" };

        var rendRepo = new RendimentoRepoFake([rendB]);
        var invRepo = new InvestimentoRepoFake([invB]);
        var catRepo = new CategoriaRepoFake([catA, catB, catInvB]);
        var metaRepo = new MetaRepoFake([metaB]);
        var usuarioLogadoA = CriarUsuarioLogado(UsuarioAId);

        var rendService = new RendimentoService(rendRepo, catRepo, new AcumuladoFake(), usuarioLogadoA);
        var metaService = new MetaFinanceiraService(metaRepo, usuarioLogadoA);
        var invService = new InvestimentoService(new AcumuladoFake(), invRepo, catRepo, usuarioLogadoA, metaService);

        Assert.Equal(TypeError.NotFound, (await rendService.ObterPeloID(rendB.Id)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await rendService.Excluir(rendB.Id)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await rendService.Adicionar(new CreateRendimentoDTO { Ano = 2026, Mes = 9, Descricao = "X", Valor = 10m, CategoriaId = catB.Id })).Error.GetType());

        Assert.Equal(TypeError.NotFound, (await invService.ObterPeloID(invB.Id)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await invService.Excluir(invB.Id)).Error.GetType());
        Assert.Equal(TypeError.NotFound, (await invService.Adicionar(new CreateInvestimentoDTO { Ano = 2026, Mes = 9, Descricao = "X", Valor = 100m, CategoriaId = catA.Id, MetaFinanceiraId = metaB.Id })).Error.GetType());

        // Investimento vinculado a meta de terceiro não deve sequer ser persistido
        Assert.Single(invRepo.Itens);
        Assert.Empty(metaB.Contribuicoes);
    }

    [Fact]
    public async Task ReplicarTransacaoService_BloqueiaSomenteLeituraERegistroDeTerceiro()
    {
        var usuarioB = CriarUsuario(UsuarioBId, "b@finanmap.com");
        var catB = new Categoria("Cat B", TipoCategoria.Despesa, UsuarioBId) { Id = CategoriaBId };
        var despesaB = new Despesa(2026, 9, "Aluguel B", 1200m, catB, usuarioB) { Id = RegistroBId };

        var despesaRepo = new DespesaRepoFake([despesaB]);
        var rendRepo = new RendimentoRepoFake([]);
        var invRepo = new InvestimentoRepoFake([]);

        var dto = new ReplicarTransacoesPeriodoDTO
        {
            PeriodoInicial = new DateTime(2026, 10, 1),
            PeriodoFinal = new DateTime(2026, 11, 1),
            TipoTransacao = TipoTransacao.Despesa,
            IdRegistros = [RegistroBId]
        };

        var visualizador = new ReplicarTransacaoService(
            rendRepo, despesaRepo, invRepo,
            CriarUsuarioLogado(UsuarioAId, UsuarioBId, NivelPermissao.Visualizar));
        Assert.Equal(TypeError.Forbidden, (await visualizador.ReplicarTransacaoPeriodo(dto)).Error.GetType());

        var atacante = new ReplicarTransacaoService(
            rendRepo, despesaRepo, invRepo,
            CriarUsuarioLogado(UsuarioAId));
        Assert.Equal(TypeError.NotFound, (await atacante.ReplicarTransacaoPeriodo(dto)).Error.GetType());
        Assert.Single(despesaRepo.Itens);
    }

    [Fact]
    public void Transacao_PreencherCategoriaDeTerceiro_LancaDomainValidatorException()
    {
        var usuarioA = CriarUsuario(UsuarioAId, "a@finanmap.com");
        var catA = new Categoria("Cat A", TipoCategoria.Despesa, UsuarioAId) { Id = CategoriaAId };
        var catB = new Categoria("Cat B", TipoCategoria.Despesa, UsuarioBId) { Id = CategoriaBId };
        var despesa = new Despesa(2026, 9, "Mercado", 100m, catA, usuarioA);

        Assert.Throws<DomainValidatorException>(() => despesa.PreencherCategoria(catB));
    }

    [Fact]
    public void RepositoryMongoBase_ConstruirFiltroComProprietario_IncluiIdEUsuarioId()
    {
        var meta = new MetaFinanceira("Casa", 50000m, DateTime.Today.AddDays(30), CategoriaIconeMeta.Moradia, CriarUsuario(UsuarioAId, "a@finanmap.com"))
        {
            Id = RegistroBId
        };

        var filtro = RepositoryMongoBase<MetaFinanceira>.ConstruirFiltroComProprietario(meta);
        var serializer = BsonSerializer.SerializerRegistry.GetSerializer<MetaFinanceira>();
        var doc = filtro.Render(new RenderArgs<MetaFinanceira>(serializer, BsonSerializer.SerializerRegistry)).AsBsonDocument;

        Assert.Equal(UsuarioAId, doc["UsuarioId"].AsString);
        Assert.True(doc.Contains("_id"));
    }

    [Fact]
    public void RepositoryMongoBase_ConstruirFiltroComProprietario_DespesaUsaObjectId()
    {
        BsonClassMap.TryRegisterClassMap<Transacao>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
            cm.UnmapMember(m => m.Categoria);
            cm.UnmapMember(m => m.Usuario);
            cm.MapMember(m => m.CategoriaId).SetSerializer(new StringSerializer(BsonType.ObjectId));
            cm.MapMember(m => m.UsuarioId).SetSerializer(new StringSerializer(BsonType.ObjectId));
        });

        var usuario = CriarUsuario(UsuarioAId, "a@finanmap.com");
        var cat = new Categoria("Cat A", TipoCategoria.Despesa, UsuarioAId) { Id = CategoriaAId };
        var despesa = new Despesa(2026, 9, "Mercado", 100m, cat, usuario) { Id = RegistroBId };

        var filtro = RepositoryMongoBase<Despesa>.ConstruirFiltroComProprietario(despesa);
        var serializer = BsonSerializer.SerializerRegistry.GetSerializer<Despesa>();
        var doc = filtro.Render(new RenderArgs<Despesa>(serializer, BsonSerializer.SerializerRegistry)).AsBsonDocument;

        Assert.Equal(BsonType.ObjectId, doc["UsuarioId"].BsonType);
        Assert.Equal(new ObjectId(UsuarioAId), doc["UsuarioId"].AsObjectId);
        Assert.True(doc.Contains("_id"));
    }

    [Fact]
    public void ClassMap_CodigoLoginERefreshToken_NaoMapeiamSegredosEmTextoClaro()
    {
        BsonClassMap.TryRegisterClassMap<CodigoLogin>(cm =>
        {
            cm.AutoMap();
            cm.UnmapMember(x => x.Codigo);
            cm.MapMember(x => x.CodigoHash).SetIsRequired(true);
        });

        BsonClassMap.TryRegisterClassMap<RefreshToken>(cm =>
        {
            cm.AutoMap();
            cm.UnmapMember(x => x.TokenEmClaro);
            cm.MapMember(x => x.Token).SetIsRequired(true);
        });

        var codigo = CodigoLogin.Create("a@finanmap.com");
        var docCodigo = codigo.ToBsonDocument();
        Assert.False(docCodigo.Contains(nameof(CodigoLogin.Codigo)));
        Assert.True(docCodigo.Contains(nameof(CodigoLogin.CodigoHash)));

        var refresh = RefreshToken.Create(UsuarioAId);
        var docRefresh = refresh.ToBsonDocument();
        Assert.False(docRefresh.Contains(nameof(RefreshToken.TokenEmClaro)));
        Assert.Equal(refresh.Token, docRefresh[nameof(RefreshToken.Token)].AsString);
    }

    #endregion

    #region BE-SEC-02, BE-SEC-03, BE-SEC-06 — OTP, Refresh Token Atômico e Logout

    [Fact]
    public void CodigoLoginERefreshToken_ArmazenamApenasHash()
    {
        var codigo = CodigoLogin.Create("Usuario@FinanMap.com ");
        Assert.Equal(6, codigo.Codigo.Length);
        Assert.Equal("usuario@finanmap.com", codigo.Email);
        Assert.NotEqual(codigo.Codigo, codigo.CodigoHash);
        Assert.Equal(TokenSecurityHelper.ComputarHashSha256(codigo.Codigo), codigo.CodigoHash);
        Assert.Equal(5, CodigoLogin.MaxTentativasFalhas);
        Assert.True(codigo.CodigoValido("USUARIO@FINANMAP.COM", $" {codigo.Codigo.ToLowerInvariant()} "));
        Assert.False(codigo.CodigoValido("usuario@finanmap.com", "000000"));

        var refresh = RefreshToken.Create(UsuarioAId);
        Assert.False(string.IsNullOrWhiteSpace(refresh.TokenEmClaro));
        Assert.NotEqual(refresh.TokenEmClaro, refresh.Token);
        Assert.Equal(TokenSecurityHelper.ComputarHashSha256(refresh.TokenEmClaro), refresh.Token);
    }

    [Fact]
    public async Task LoginService_CooldownEInvalidacaoDeCodigoAnteriorEReplay()
    {
        var usuario = CriarUsuario(UsuarioAId, "teste@finanmap.com");
        var codigoRepo = new CodigoLoginRepoFake();
        var refreshRepo = new RefreshTokenRepoFake();
        var emailFake = new EmailServiceFake();
        var service = CriarLoginService(codigoRepo, refreshRepo, new UsuarioRepoFake([usuario]), emailFake);

        var primeiro = await service.Login(new LoginDTO(usuario.Email));
        Assert.True(primeiro.IsSucess);
        Assert.Single(codigoRepo.Itens);
        Assert.Equal(1, emailFake.Envios);

        // Segunda solicitação imediata deve ser bloqueada por cooldown sem enviar e-mail
        var segundo = await service.Login(new LoginDTO(usuario.Email));
        Assert.True(segundo.IsFailure);
        Assert.Equal(TypeError.Validation, segundo.Error.GetType());
        Assert.Equal(1, emailFake.Envios);

        // Código inválido incrementa tentativa falha
        var invalido = await service.VerificarCodigoEmailValido(new CodigoLoginDTO(usuario.Email, "XXXXXX"));
        Assert.True(invalido.IsFailure);
        Assert.Equal(1, codigoRepo.TentativasRegistradas);

        // Código válido é consumido atomicamente (uso único) e retorna TokenEmClaro
        var codigoGerado = emailFake.UltimoCodigo!;
        var valido = await service.VerificarCodigoEmailValido(new CodigoLoginDTO(usuario.Email, codigoGerado));
        Assert.True(valido.IsSucess);
        Assert.Single(refreshRepo.Itens);
        Assert.NotEqual(valido.Value.RefreshToken, refreshRepo.Itens[0].Token);

        // Replay do mesmo OTP deve falhar
        var replay = await service.VerificarCodigoEmailValido(new CodigoLoginDTO(usuario.Email, codigoGerado));
        Assert.True(replay.IsFailure);
        Assert.Equal(TypeError.NotFound, replay.Error.GetType());

        // Rotação atômica de refresh token: segundo uso do token antigo deve falhar
        var tokenAntigo = valido.Value.RefreshToken;
        var renovado = await service.RefreshToken(new RefreshTokenRequestDTO(tokenAntigo));
        Assert.True(renovado.IsSucess);
        var replayRefresh = await service.RefreshToken(new RefreshTokenRequestDTO(tokenAntigo));
        Assert.True(replayRefresh.IsFailure);

        // Logout revoga apenas o token do usuário
        Assert.True((await service.Logout(renovado.Value.RefreshToken, UsuarioAId)).IsSucess);
        Assert.Empty(refreshRepo.Itens);

        // LogoutAll revoga todos
        await refreshRepo.Add(RefreshToken.Create(UsuarioAId));
        await refreshRepo.Add(RefreshToken.Create(UsuarioAId));
        Assert.True((await service.LogoutAll(UsuarioAId)).IsSucess);
        Assert.Empty(refreshRepo.Itens);
    }

    [Fact]
    public async Task LoginService_RefreshToken_LegadoEmTextoClaroMigraParaHashSemQuebrarSessao()
    {
        var usuario = CriarUsuario(UsuarioAId, "teste@finanmap.com");
        var refreshRepo = new RefreshTokenRepoFake();
        var service = CriarLoginService(new CodigoLoginRepoFake(), refreshRepo, new UsuarioRepoFake([usuario]), new EmailServiceFake());

        // Token legado como era gravado antes do PR de segurança: GUID "N" em texto claro no campo Token
        var tokenLegado = Guid.NewGuid().ToString("N");
        Assert.True(RefreshToken.EhTokenLegado(tokenLegado));
        Assert.False(RefreshToken.EhTokenLegado(RefreshToken.Create(UsuarioAId).TokenEmClaro));
        Assert.False(RefreshToken.EhTokenLegado(RefreshToken.Create(UsuarioAId).Token));

        refreshRepo.Legados[tokenLegado] = RefreshToken.Create(UsuarioAId);

        var renovado = await service.RefreshToken(new RefreshTokenRequestDTO(tokenLegado));
        Assert.True(renovado.IsSucess);
        Assert.NotEqual(tokenLegado, renovado.Value.RefreshToken);
        Assert.Single(refreshRepo.Itens);
        Assert.Equal(TokenSecurityHelper.ComputarHashSha256(renovado.Value.RefreshToken), refreshRepo.Itens[0].Token);

        // Replay do token legado não deve funcionar (consumo atômico)
        var replay = await service.RefreshToken(new RefreshTokenRequestDTO(tokenLegado));
        Assert.True(replay.IsFailure);

        // Logout de token legado também remove o registro em texto claro
        refreshRepo.Legados[tokenLegado] = RefreshToken.Create(UsuarioAId);
        Assert.True((await service.Logout(tokenLegado, UsuarioAId)).IsSucess);
        Assert.Empty(refreshRepo.Legados);
    }

    [Fact]
    public async Task LoginService_CriarUsuario_TrataRegistroDuplicadoException()
    {
        var usuarioRepo = new UsuarioRepoFake([]) { LancarDuplicadoNoAdd = true };
        var service = CriarLoginService(new CodigoLoginRepoFake(), new RefreshTokenRepoFake(), usuarioRepo, new EmailServiceFake());

        var result = await service.CriarUsuario(new CreateUsuarioDTO("novo@finanmap.com", "Novo"));
        Assert.True(result.IsFailure);
        Assert.Equal(TypeError.Validation, result.Error.GetType());
        Assert.Equal("E-mail já cadastrado!", result.Error.Message);
    }

    #endregion

    #region BE-SEC-04 — HTML Injection em E-mails de Lembrete

    [Fact]
    public void CustoFixoLembreteHtmls_EscapaHtmlEEvitaSubstituicaoCruzada()
    {
        var html = CustoFixoLembreteHtmls.ObterHtmlLembrete(
            "<b>@itensHtml</b>",
            [new CustoFixoLembreteItem("<script>alert(1)</script>", 10)],
            TipoLembrete.DiaDoVencimento);

        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.DoesNotContain("<b>", html);
        Assert.Contains("&lt;b&gt;@itensHtml&lt;/b&gt;", html);
    }

    #endregion

    #region BE-SEC-05 — Sanitização de Exceções

    [Fact]
    public void ErrorException_NaoExpoeStackTraceNemMensagemInterna()
    {
        var ex = new InvalidOperationException("mongodb://admin:senha@segredo", new Exception("inner-secret"));
        var erro1 = Error.Exception(ex);
        var erro2 = Error.Exception("Contexto sensivel", ex);

        Assert.Equal(Error.MensagemErroInternoPadrao, erro1.Message);
        Assert.Equal(Error.MensagemErroInternoPadrao, erro2.Message);
        Assert.DoesNotContain("senha", erro1.Message);
        Assert.DoesNotContain("inner-secret", erro2.Message);
        Assert.Same(ex, erro1.ExceptionOriginal);
        Assert.Same(ex, erro2.ExceptionOriginal);
    }

    #endregion

    #region Helpers e Fakes

    private static Usuario CriarUsuario(string id, string email)
        => new("Usuário", email) { Id = id };

    private static UsuarioLogadoFake CriarUsuarioLogado(
        string id,
        string? contexto = null,
        NivelPermissao? permissao = null)
        => new(CriarUsuario(id, "user@finanmap.com"), contexto, permissao);

    private static LoginService CriarLoginService(
        CodigoLoginRepoFake codigoRepo,
        RefreshTokenRepoFake refreshRepo,
        UsuarioRepoFake usuarioRepo,
        EmailServiceFake emailFake)
        => new(
            codigoRepo,
            refreshRepo,
            emailFake,
            usuarioRepo,
            new JwtFake(),
            new MediatorFake(),
            NullLogger<LoginService>.Instance);

    private sealed class UsuarioLogadoFake(Usuario usuario, string? contexto, NivelPermissao? permissao) : IUsuarioLogado
    {
        public string Id => usuario.Id;
        public Usuario Usuario => usuario;
        public string IdContextoDados => contexto ?? usuario.Id;
        public Usuario UsuarioContextoDados => usuario;
        public bool EmModoCompartilhado => contexto is not null;
        public NivelPermissao? PermissaoAtual => permissao;
    }

    private sealed class CategoriaRepoFake(List<Categoria> itens) : ICategoriaRepository
    {
        public List<Categoria> Itens { get; } = itens;
        public Task<Categoria> Add(Categoria entity) { Itens.Add(entity); return Task.FromResult(entity); }
        public Task<List<Categoria>> Add(List<Categoria> entity) { Itens.AddRange(entity); return Task.FromResult(entity); }
        public bool CategoriaJaExiste(string nome, string idUsuario, TipoCategoria tipo) => false;
        public Task<bool> CategoriaPossuiVinculo(Categoria categoria) => Task.FromResult(false);
        public Task Delete(Categoria entity) { Itens.Remove(entity); return Task.CompletedTask; }
        public Task<Categoria> GetById(string id) => Task.FromResult(Itens.FirstOrDefault(x => x.Id == id)!);
        public Task<List<Categoria>> GetByIds(List<string> ids) => Task.FromResult(Itens.Where(x => ids.Contains(x.Id)).ToList());
        public IQueryable<Categoria> GetCategorias() => Itens.AsQueryable();
        public Task<List<Categoria>> GetCategorias(TipoCategoria tipoCategoria, string nome, string idUsuario) => Task.FromResult(Itens.Where(x => x.UsuarioId == idUsuario).ToList());
        public Task<IEnumerable<Categoria>> GetWhere(Expression<Func<Categoria, bool>> filtro) => Task.FromResult(Itens.AsQueryable().Where(filtro).AsEnumerable());
        public Task<Categoria> Update(Categoria entity) => Task.FromResult(entity);
    }

    private sealed class DespesaRepoFake(List<Despesa> itens) : IDespesaRepository
    {
        public List<Despesa> Itens { get; } = itens;
        public Task<Despesa> Add(Despesa entity) { Itens.Add(entity); return Task.FromResult(entity); }
        public Task<List<Despesa>> Add(List<Despesa> entity) { Itens.AddRange(entity); return Task.FromResult(entity); }
        public Task Delete(Despesa entity) { Itens.Remove(entity); return Task.CompletedTask; }
        public Task DeleteManyAsync(IEnumerable<Despesa> despesas) { foreach (var d in despesas.ToList()) Itens.Remove(d); return Task.CompletedTask; }
        public Task<Despesa> GetById(string id) => Task.FromResult(Itens.FirstOrDefault(x => x.Id == id)!);
        public Task<List<Despesa>> GetByIds(List<string> ids) => Task.FromResult(Itens.Where(x => ids.Contains(x.Id)).ToList());
        public Task<IEnumerable<Despesa>> GetDespesasDaAgrupadora(string idDespesaAgrupadora) => Task.FromResult(Itens.Where(x => x.IdDespesaAgrupadora == idDespesaAgrupadora));
        public Task<IEnumerable<Despesa>> GetDespesasDoLoteAsync(string despesaOrigemId) => Task.FromResult(Itens.Where(x => x.DespesaOrigemId == despesaOrigemId));
        public Task<IEnumerable<Despesa>> GetPeloMes(int mes, int ano, string usuarioId, string descricao) => Task.FromResult(Itens.Where(x => x.UsuarioId == usuarioId && x.Mes == mes && x.Ano == ano));
        public Task<decimal> GetValorTotalDespesasDaAgrupadora(string idDespesaAgrupadora) => Task.FromResult(Itens.Where(x => x.IdDespesaAgrupadora == idDespesaAgrupadora).Sum(x => x.Valor));
        public Task<IEnumerable<Despesa>> GetWhere(Expression<Func<Despesa, bool>> filtro) => Task.FromResult(Itens.AsQueryable().Where(filtro).AsEnumerable());
        public Task InsertManyAsync(IEnumerable<Despesa> despesas) { Itens.AddRange(despesas); return Task.CompletedTask; }
        public Task<IEnumerable<Despesa>> ObterPeloMes(int mes, int ano, string usuarioId) => Task.FromResult(Itens.Where(x => x.UsuarioId == usuarioId && x.Mes == mes && x.Ano == ano));
        public Task<Despesa> Update(Despesa entity) => Task.FromResult(entity);
        public Task UpdateManyAsync(IEnumerable<Despesa> despesas) => Task.CompletedTask;
    }

    private sealed class RendimentoRepoFake(List<Rendimento> itens) : IRendimentoRepository
    {
        public List<Rendimento> Itens { get; } = itens;
        public Task<Rendimento> Add(Rendimento entity) { Itens.Add(entity); return Task.FromResult(entity); }
        public Task<List<Rendimento>> Add(List<Rendimento> entity) { Itens.AddRange(entity); return Task.FromResult(entity); }
        public Task Delete(Rendimento entity) { Itens.Remove(entity); return Task.CompletedTask; }
        public Task<Rendimento> GetById(string id) => Task.FromResult(Itens.FirstOrDefault(x => x.Id == id)!);
        public Task<List<Rendimento>> GetByIds(List<string> ids) => Task.FromResult(Itens.Where(x => ids.Contains(x.Id)).ToList());
        public Task<IEnumerable<Rendimento>> GetWhere(Expression<Func<Rendimento, bool>> filtro) => Task.FromResult(Itens.AsQueryable().Where(filtro).AsEnumerable());
        public Task<IEnumerable<Rendimento>> ObterPeloMes(int mes, int ano, string usuarioId) => Task.FromResult(Itens.Where(x => x.UsuarioId == usuarioId && x.Mes == mes && x.Ano == ano));
        public Task<Rendimento> Update(Rendimento entity) => Task.FromResult(entity);
    }

    private sealed class InvestimentoRepoFake(List<Investimento> itens) : IInvestimentoRepository
    {
        public List<Investimento> Itens { get; } = itens;
        public Task<Investimento> Add(Investimento entity) { Itens.Add(entity); return Task.FromResult(entity); }
        public Task<List<Investimento>> Add(List<Investimento> entity) { Itens.AddRange(entity); return Task.FromResult(entity); }
        public Task Delete(Investimento entity) { Itens.Remove(entity); return Task.CompletedTask; }
        public Task<Investimento> GetById(string id) => Task.FromResult(Itens.FirstOrDefault(x => x.Id == id)!);
        public Task<List<Investimento>> GetByIds(List<string> ids) => Task.FromResult(Itens.Where(x => ids.Contains(x.Id)).ToList());
        public Task<IEnumerable<Investimento>> GetWhere(Expression<Func<Investimento, bool>> filtro) => Task.FromResult(Itens.AsQueryable().Where(filtro).AsEnumerable());
        public Task<IEnumerable<Investimento>> ObterPeloMes(int mes, int ano, string usuarioId) => Task.FromResult(Itens.Where(x => x.UsuarioId == usuarioId && x.Mes == mes && x.Ano == ano));
        public Task<Investimento> Update(Investimento entity) => Task.FromResult(entity);
    }

    private sealed class MetaRepoFake(List<MetaFinanceira> itens) : IMetaFinanceiraRepository
    {
        public List<MetaFinanceira> Itens { get; } = itens;
        public Task<MetaFinanceira> Add(MetaFinanceira entity) { Itens.Add(entity); return Task.FromResult(entity); }
        public Task<List<MetaFinanceira>> Add(List<MetaFinanceira> entity) { Itens.AddRange(entity); return Task.FromResult(entity); }
        public Task Delete(MetaFinanceira entity) { Itens.Remove(entity); return Task.CompletedTask; }
        public Task<MetaFinanceira> GetById(string id) => Task.FromResult(Itens.FirstOrDefault(x => x.Id == id)!);
        public Task<List<MetaFinanceira>> GetByIds(List<string> ids) => Task.FromResult(Itens.Where(x => ids.Contains(x.Id)).ToList());
        public Task<IEnumerable<MetaFinanceira>> GetWhere(Expression<Func<MetaFinanceira, bool>> filtro) => Task.FromResult(Itens.AsQueryable().Where(filtro).AsEnumerable());
        public Task<List<MetaFinanceira>> ObterPorUsuario(string usuarioId, bool? arquivadas = null) => Task.FromResult(Itens.Where(x => x.UsuarioId == usuarioId).ToList());
        public Task<MetaFinanceira> Update(MetaFinanceira entity) => Task.FromResult(entity);
    }

    private sealed class AcumuladoFake : IAcumuladoMensalReportRepository
    {
        public Task<AcumuladoMensalReport> Obter(int mes, int ano, string idUsuario) => Task.FromResult<AcumuladoMensalReport>(null!);
    }

    private sealed class CodigoLoginRepoFake : ICodigoLoginRepository
    {
        public List<CodigoLogin> Itens { get; } = [];
        public int TentativasRegistradas { get; private set; }
        public Task<CodigoLogin> Add(CodigoLogin entity) { Itens.Add(entity); return Task.FromResult(entity); }
        public Task Delete(CodigoLogin entity) { Itens.Remove(entity); return Task.CompletedTask; }
        public Task DeleteByEmailAsync(string email) { Itens.RemoveAll(x => x.Email == email.Trim().ToLowerInvariant()); return Task.CompletedTask; }
        public Task DeleteExpirados(string email) => Task.CompletedTask;
        public Task DeleteExpirados() => Task.CompletedTask;
        public Task<CodigoLogin> GetByCodigo(string codigo) => Task.FromResult(Itens.FirstOrDefault(x => x.CodigoHash == TokenSecurityHelper.ComputarHashSha256(codigo))!);
        public Task<CodigoLogin> GetByEmail(string email) => Task.FromResult(Itens.FirstOrDefault(x => x.Email == email.Trim().ToLowerInvariant())!);
        public Task<CodigoLogin> ObterMaisRecentePorEmailAsync(string email) => Task.FromResult(Itens.Where(x => x.Email == email.Trim().ToLowerInvariant()).OrderByDescending(x => x.DataCriacao).FirstOrDefault()!);
        public Task<CodigoLogin> ConsumirCodigoValidoAsync(string email, string codigoHash)
        {
            var item = Itens.FirstOrDefault(x => x.Email == email.Trim().ToLowerInvariant() && x.CodigoHash == codigoHash && !x.EstaExpirado() && x.TentativasFalhas < CodigoLogin.MaxTentativasFalhas);
            if (item is not null)
                Itens.Remove(item);
            return Task.FromResult(item!);
        }
        public Task RegistrarTentativaFalhaAsync(string email) { TentativasRegistradas++; return Task.CompletedTask; }
    }

    private sealed class RefreshTokenRepoFake : IRefreshTokenRepository
    {
        public List<RefreshToken> Itens { get; } = [];
        public Dictionary<string, RefreshToken> Legados { get; } = [];
        public Task<RefreshToken> Add(RefreshToken entity) { Itens.Add(entity); return Task.FromResult(entity); }
        public Task Delete(RefreshToken entity) { Itens.Remove(entity); return Task.CompletedTask; }
        public Task DeleteByTokenHashAndUsuarioIdAsync(string tokenHash, string usuarioId) { Itens.RemoveAll(x => x.Token == tokenHash && x.UsuarioId == usuarioId); return Task.CompletedTask; }
        public Task DeleteLegadoEmTextoClaroAsync(string tokenEmTextoClaro, string usuarioId)
        {
            if (Legados.TryGetValue(tokenEmTextoClaro, out var item) && item.UsuarioId == usuarioId)
                Legados.Remove(tokenEmTextoClaro);
            return Task.CompletedTask;
        }
        public Task DeleteByUsuarioId(string usuarioId) { Itens.RemoveAll(x => x.UsuarioId == usuarioId); return Task.CompletedTask; }
        public Task<RefreshToken> GetByToken(string token) => Task.FromResult(Itens.FirstOrDefault(x => x.Token == token)!);
        public Task<RefreshToken> ConsumirPorTokenHashAsync(string tokenHash)
        {
            var item = Itens.FirstOrDefault(x => x.Token == tokenHash && !x.EstaExpirado());
            if (item is not null)
                Itens.Remove(item);
            return Task.FromResult(item!);
        }
        public Task<RefreshToken> ConsumirLegadoEmTextoClaroAsync(string tokenEmTextoClaro)
        {
            if (Legados.TryGetValue(tokenEmTextoClaro, out var item) && !item.EstaExpirado())
            {
                Legados.Remove(tokenEmTextoClaro);
                return Task.FromResult(item);
            }
            return Task.FromResult<RefreshToken>(null!);
        }
    }

    private sealed class UsuarioRepoFake(List<Usuario> itens) : IUsuarioRepository
    {
        public bool LancarDuplicadoNoAdd { get; set; }
        public Task<Usuario> Add(Usuario entity)
        {
            if (LancarDuplicadoNoAdd)
                throw new RegistroDuplicadoException("E-mail já cadastrado!");
            itens.Add(entity);
            return Task.FromResult(entity);
        }
        public Task<List<Usuario>> Add(List<Usuario> entity) { itens.AddRange(entity); return Task.FromResult(entity); }
        public Task Delete(Usuario entity) { itens.Remove(entity); return Task.CompletedTask; }
        public Task<List<string>> FiltrarUsuariosComNotificacaoAtiva(List<string> usuarioIds) => Task.FromResult(usuarioIds);
        public Task<Usuario> GetByEmail(string email) => Task.FromResult(itens.FirstOrDefault(x => x.Email == email.Trim().ToLowerInvariant())!);
        public Task<Usuario> GetById(string id) => Task.FromResult(itens.FirstOrDefault(x => x.Id == id)!);
        public Task<List<Usuario>> GetByIds(List<string> ids) => Task.FromResult(itens.Where(x => ids.Contains(x.Id)).ToList());
        public Task<IEnumerable<Usuario>> GetWhere(Expression<Func<Usuario, bool>> filtro) => Task.FromResult(itens.AsQueryable().Where(filtro).AsEnumerable());
        public Task<Usuario> Update(Usuario entity) => Task.FromResult(entity);
    }

    private sealed class EmailServiceFake : IUsuarioEmailService
    {
        public int Envios { get; private set; }
        public string? UltimoCodigo { get; private set; }
        public Task<Result> EnviarEmailParaLogin(bool primeiroLogin, string email, CodigoLogin codigo)
        {
            Envios++;
            UltimoCodigo = codigo.Codigo;
            return Task.FromResult(Result.Success());
        }
    }

    private sealed class JwtFake : IServiceJWT
    {
        public string CriarToken(Usuario usuario) => $"jwt-{usuario.Id}";
    }

    private sealed class MediatorFake : IMediator
    {
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task Publish(object notification, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification => Task.CompletedTask;
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => Task.CompletedTask;
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    #endregion
}
