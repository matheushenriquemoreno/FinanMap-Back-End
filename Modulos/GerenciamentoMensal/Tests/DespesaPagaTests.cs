using System.Linq.Expressions;
using Application.DTOs;
using Application.Services;
using Domain.Compartilhamento.Entity;
using Domain.Entity;
using Domain.Enum;
using Domain.Enums;
using Domain.Login.Interfaces;
using Domain.Relatorios.AcumuladoMensal;
using Domain.Relatorios.Entity;
using Domain.Repository;
using Xunit;

namespace Tests;

// Cobertura da funcionalidade "despesa paga / não paga", no molde de
// MetaFinanceiraArquivamentoTests: marcar/desmarcar persiste, é idempotente,
// inexistente retorna NotFound e visualizador recebe Forbidden.
// Regras de escopo confirmadas:
// - Paga é apenas informativo na listagem e não afeta totais/contagens.
// - Marcar a agrupadora como paga não persiste Paga nas filhas; as filhas
//   são consideradas pagas apenas visualmente (via Agrupadora no DTO).
// - Despesa nova, em lote ou replicada nasce com Paga = false.
public class DespesaPagaTests
{
    [Fact]
    public void DespesaNova_NasceNaoPaga()
    {
        var despesa = CriarDespesa("despesa-1", 2026, 9, "Aluguel", 1000m);

        Assert.False(despesa.Paga);
    }

    [Fact]
    public async Task MarcarComoPaga_DespesaExistente_PersistePaga()
    {
        var fixture = CriarFixture();
        var service = fixture.CriarService();

        var resultado = await service.MarcarComoPaga("despesa-1");

        Assert.True(resultado.IsSucess);
        Assert.True(fixture.Repositorio.Get("despesa-1").Paga);
        Assert.Equal(["despesa-1"], fixture.Repositorio.IdsAtualizados);
    }

    [Fact]
    public async Task DesmarcarComoPaga_DespesaPaga_RetornaANaoPaga()
    {
        var fixture = CriarFixture();
        fixture.Repositorio.Get("despesa-1").MarcarComoPaga();
        var service = fixture.CriarService();

        var resultado = await service.DesmarcarComoPaga("despesa-1");

        Assert.True(resultado.IsSucess);
        Assert.False(fixture.Repositorio.Get("despesa-1").Paga);
    }

    [Fact]
    public async Task MarcarComoPaga_DuasVezes_MantemPaga()
    {
        var fixture = CriarFixture();
        var service = fixture.CriarService();

        Assert.True((await service.MarcarComoPaga("despesa-1")).IsSucess);
        var repeticao = await service.MarcarComoPaga("despesa-1");

        Assert.True(repeticao.IsSucess);
        Assert.True(fixture.Repositorio.Get("despesa-1").Paga);
    }

    [Fact]
    public async Task DesmarcarComoPaga_DespesaNaoPaga_MantemNaoPaga()
    {
        var fixture = CriarFixture();
        var service = fixture.CriarService();

        var resultado = await service.DesmarcarComoPaga("despesa-1");

        Assert.True(resultado.IsSucess);
        Assert.False(fixture.Repositorio.Get("despesa-1").Paga);
    }

    [Fact]
    public async Task MarcarComoPaga_DespesaInexistente_RetornaNotFound()
    {
        var fixture = CriarFixture();
        var service = fixture.CriarService();

        var resultado = await service.MarcarComoPaga("despesa-inexistente");

        Assert.True(resultado.IsFailure);
        Assert.Equal(TypeError.NotFound, resultado.Error.GetType());
        Assert.Empty(fixture.Repositorio.IdsAtualizados);
    }

    [Fact]
    public async Task DesmarcarComoPaga_DespesaInexistente_RetornaNotFound()
    {
        var fixture = CriarFixture();
        var service = fixture.CriarService();

        var resultado = await service.DesmarcarComoPaga("despesa-inexistente");

        Assert.True(resultado.IsFailure);
        Assert.Equal(TypeError.NotFound, resultado.Error.GetType());
    }

    [Fact]
    public async Task Visualizador_NaoMarcaNemDesmarcaComoPaga()
    {
        var fixture = CriarFixture();
        var usuario = new Usuario("Visualizador", "visualizador@finanmap.com") { Id = "usuario-2" };
        var service = new DespesaService(
            fixture.Repositorio,
            new CategoriaRepositoryFake(fixture.Categoria),
            new AcumuladoMensalReportRepositoryFake(),
            new UsuarioLogadoFake(usuario, "usuario-1", NivelPermissao.Visualizar));

        var marcar = await service.MarcarComoPaga("despesa-1");
        var desmarcar = await service.DesmarcarComoPaga("despesa-1");

        Assert.Equal(TypeError.Forbidden, marcar.Error.GetType());
        Assert.Equal(TypeError.Forbidden, desmarcar.Error.GetType());
        Assert.False(fixture.Repositorio.Get("despesa-1").Paga);
        Assert.Empty(fixture.Repositorio.IdsAtualizados);
    }

    [Fact]
    public async Task ObterMesAno_RetornaFlagPagaNaListagem()
    {
        var fixture = CriarFixture();
        fixture.Repositorio.Get("despesa-1").MarcarComoPaga();
        var service = fixture.CriarService();

        var despesas = await service.ObterMesAno(9, 2026, null);

        Assert.Equal(2, despesas.Count);
        Assert.True(despesas.Single(d => d.Id == "despesa-1").Paga);
        Assert.False(despesas.Single(d => d.Id == "despesa-2").Paga);
    }

    [Fact]
    public async Task ObterDespesasDaAgrupadora_FilhaDeAgrupadoraPaga_ConsideradaPagaSemPersistir()
    {
        var fixture = CriarFixtureComAgrupadora();
        var service = fixture.CriarService();

        await service.MarcarComoPaga("agrupadora-1");

        // Só a agrupadora foi persistida como paga; a filha continua
        // com Paga = false na entidade...
        Assert.True(fixture.Repositorio.Get("agrupadora-1").Paga);
        Assert.False(fixture.Repositorio.Get("filha-1").Paga);
        Assert.Equal(["agrupadora-1"], fixture.Repositorio.IdsAtualizados);

        // ...mas o DTO da filha a considera paga, via agrupadora.
        var filhas = await service.ObterDespesasDaAgrupadora("agrupadora-1");

        Assert.Single(filhas);
        Assert.True(filhas[0].Paga);
        Assert.True(filhas[0].Agrupadora.Paga);
    }

    [Fact]
    public async Task MarcarComoPaga_NaoAlteraValorNemAtualizaFilhas()
    {
        var fixture = CriarFixtureComAgrupadora();
        var service = fixture.CriarService();

        var resultado = await service.MarcarComoPaga("agrupadora-1");

        Assert.True(resultado.IsSucess);
        Assert.Equal(3000m, fixture.Repositorio.Get("agrupadora-1").Valor);
        Assert.Equal(100m, fixture.Repositorio.Get("filha-1").Valor);
        Assert.Equal(["agrupadora-1"], fixture.Repositorio.IdsAtualizados);
    }

    [Fact]
    public void Clone_DespesaPaga_NasceNaoPaga()
    {
        var despesa = CriarDespesa("despesa-1", 2026, 9, "Aluguel", 1000m);
        despesa.MarcarComoPaga();

        var clone = despesa.Clone();

        Assert.True(despesa.Paga);
        Assert.False(clone.Paga);
        Assert.Equal(string.Empty, clone.Id);
    }

    [Fact]
    public void Clone_AgrupadoraPaga_NasceNaoPaga()
    {
        var agrupadora = CriarDespesa("agrupadora-1", 2026, 9, "Cartão", 3000m);
        agrupadora.MarcarDespesaComoAgrupadora();
        agrupadora.MarcarComoPaga();

        var clone = agrupadora.Clone();

        Assert.False(clone.Paga);
    }

    private static Despesa CriarDespesa(string id, int ano, int mes, string descricao, decimal valor)
    {
        var usuario = new Usuario("Usuário Teste", "usuario@finanmap.com") { Id = "usuario-1" };
        var categoria = new Categoria("Moradia", TipoCategoria.Despesa, usuario.Id) { Id = "categoria-id" };
        return new Despesa(ano, mes, descricao, valor, categoria, usuario) { Id = id };
    }

    private static DespesaServiceFixture CriarFixture()
    {
        var usuario = new Usuario("Usuário Teste", "usuario@finanmap.com") { Id = "usuario-1" };
        var categoria = new Categoria("Moradia", TipoCategoria.Despesa, usuario.Id) { Id = "categoria-id" };
        var despesas = new List<Despesa>
        {
            new Despesa(2026, 9, "Aluguel", 1000m, categoria, usuario) { Id = "despesa-1" },
            new Despesa(2026, 9, "Internet", 150m, categoria, usuario) { Id = "despesa-2" }
        };
        return new DespesaServiceFixture(usuario, categoria, despesas);
    }

    private static DespesaServiceFixture CriarFixtureComAgrupadora()
    {
        var usuario = new Usuario("Usuário Teste", "usuario@finanmap.com") { Id = "usuario-1" };
        var categoria = new Categoria("Cartão", TipoCategoria.Despesa, usuario.Id) { Id = "categoria-id" };
        var agrupadora = new Despesa(2026, 9, "Cartão", 3000m, categoria, usuario) { Id = "agrupadora-1" };
        agrupadora.MarcarDespesaComoAgrupadora();
        var filha = new Despesa(2026, 9, "Compra", 100m, categoria, usuario) { Id = "filha-1" };
        filha.AdicionarDespesaAgrupadora(agrupadora);
        filha.Agrupadora = agrupadora;
        return new DespesaServiceFixture(usuario, categoria, [agrupadora, filha]);
    }

    private sealed class DespesaServiceFixture(
        Usuario usuario,
        Categoria categoria,
        List<Despesa> despesas)
    {
        public Categoria Categoria { get; } = categoria;
        public DespesaRepositoryFake Repositorio { get; } = new(despesas);

        public DespesaService CriarService()
        {
            return new DespesaService(
                Repositorio,
                new CategoriaRepositoryFake(Categoria),
                new AcumuladoMensalReportRepositoryFake(),
                new UsuarioLogadoFake(usuario));
        }
    }

    private sealed class UsuarioLogadoFake(
        Usuario usuario,
        string? contexto = null,
        NivelPermissao? permissao = null) : IUsuarioLogado
    {
        public string Id => usuario.Id;
        public Usuario Usuario => usuario;
        public string IdContextoDados => contexto ?? usuario.Id;
        public Usuario UsuarioContextoDados => usuario;
        public bool EmModoCompartilhado => contexto is not null;
        public NivelPermissao? PermissaoAtual => permissao;
    }

    private sealed class DespesaRepositoryFake(List<Despesa> despesas) : IDespesaRepository
    {
        public List<Despesa> Despesas { get; } = despesas;
        public List<string> IdsAtualizados { get; } = [];

        public Despesa Get(string id) => Despesas.Single(d => d.Id == id);

        public Task<Despesa> Add(Despesa entity)
        {
            Despesas.Add(entity);
            return Task.FromResult(entity);
        }

        public Task<List<Despesa>> Add(List<Despesa> entity)
        {
            Despesas.AddRange(entity);
            return Task.FromResult(entity);
        }

        public Task Delete(Despesa entity)
        {
            Despesas.RemoveAll(d => d.Id == entity.Id);
            return Task.CompletedTask;
        }

        public Task DeleteManyAsync(IEnumerable<Despesa> despesas)
        {
            var ids = despesas.Select(d => d.Id).ToHashSet();
            Despesas.RemoveAll(d => ids.Contains(d.Id));
            return Task.CompletedTask;
        }

        public Task<IEnumerable<Despesa>> GetDespesasDaAgrupadora(string idDespesaAgrupadora)
            => Task.FromResult(Despesas.Where(d => d.IdDespesaAgrupadora == idDespesaAgrupadora));

        public Task<IEnumerable<Despesa>> GetDespesasDoLoteAsync(string despesaOrigemId)
            => Task.FromResult(Despesas.Where(d => d.DespesaOrigemId == despesaOrigemId));

        public Task<Despesa> GetById(string id)
            => Task.FromResult(Despesas.SingleOrDefault(d => d.Id == id)!);

        public Task<List<Despesa>> GetByIds(List<string> ids)
            => Task.FromResult(Despesas.Where(d => ids.Contains(d.Id)).ToList());

        public Task<IEnumerable<Despesa>> GetPeloMes(int mes, int ano, string usuarioId, string descricao)
            => Task.FromResult(Despesas.Where(d => d.Mes == mes && d.Ano == ano).AsEnumerable());

        public Task<decimal> GetValorTotalDespesasDaAgrupadora(string idDespesaAgrupadora)
            => Task.FromResult(Despesas.Where(d => d.IdDespesaAgrupadora == idDespesaAgrupadora).Sum(d => d.Valor));

        public Task<IEnumerable<Despesa>> GetWhere(Expression<Func<Despesa, bool>> filtro)
            => Task.FromResult(Despesas.AsQueryable().Where(filtro).AsEnumerable());

        public Task InsertManyAsync(IEnumerable<Despesa> despesas)
        {
            Despesas.AddRange(despesas);
            return Task.CompletedTask;
        }

        public Task<IEnumerable<Despesa>> ObterPeloMes(int mes, int ano, string usuarioId)
            => Task.FromResult(Despesas.Where(d => d.Mes == mes && d.Ano == ano).AsEnumerable());

        public Task<Despesa> Update(Despesa entity)
        {
            var indice = Despesas.FindIndex(d => d.Id == entity.Id);
            if (indice >= 0)
                Despesas[indice] = entity;
            IdsAtualizados.Add(entity.Id);
            return Task.FromResult(entity);
        }

        public Task UpdateManyAsync(IEnumerable<Despesa> despesas)
        {
            foreach (var despesa in despesas)
            {
                var indice = Despesas.FindIndex(d => d.Id == despesa.Id);
                if (indice >= 0)
                    Despesas[indice] = despesa;
                IdsAtualizados.Add(despesa.Id);
            }
            return Task.CompletedTask;
        }
    }

    private sealed class CategoriaRepositoryFake(Categoria categoria) : ICategoriaRepository
    {
        public Task<Categoria> Add(Categoria entity) => Task.FromResult(entity);
        public Task<List<Categoria>> Add(List<Categoria> entity) => Task.FromResult(entity);
        public bool CategoriaJaExiste(string nome, string idUsuario, TipoCategoria tipo) => false;
        public Task<bool> CategoriaPossuiVinculo(Categoria Categoria) => Task.FromResult(false);
        public Task Delete(Categoria entity) => Task.CompletedTask;
        public Task<Categoria> GetById(string id) => Task.FromResult(id == categoria.Id ? categoria : null!);
        public Task<List<Categoria>> GetByIds(List<string> ids) => Task.FromResult(ids.Contains(categoria.Id) ? new List<Categoria> { categoria } : []);
        public IQueryable<Categoria> GetCategorias() => new[] { categoria }.AsQueryable();
        public Task<List<Categoria>> GetCategorias(TipoCategoria tipoCategoria, string nome, string idUsuario) => Task.FromResult(new List<Categoria> { categoria });
        public Task<IEnumerable<Categoria>> GetWhere(Expression<Func<Categoria, bool>> filtro) => Task.FromResult(new[] { categoria }.AsQueryable().Where(filtro).AsEnumerable());
        public Task<Categoria> Update(Categoria entity) => Task.FromResult(entity);
    }

    private sealed class AcumuladoMensalReportRepositoryFake : IAcumuladoMensalReportRepository
    {
        public Task<AcumuladoMensalReport> Obter(int mes, int ano, string idUsuario)
            => Task.FromResult<AcumuladoMensalReport>(null!);
    }
}
