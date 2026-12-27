using Application.DTOs;
using Application.Interface;
using Application.MetaFinanceira.DTOs;
using Application.MetaFinanceira.Interface;
using Application.Shared.Transacao.DTOs;
using Domain.Compartilhamento.Entity;
using Domain.Entity;
using Domain.Enum;
using Domain.Login.Interfaces;
using Domain.Relatorios.AcumuladoMensal;
using Domain.Relatorios.Entity;
using Domain.Repository;

namespace Application.Service;

public class InvestimentoService : IInvestimentoService
{
    private readonly IInvestimentoRepository _investimentoRepository;
    private readonly ICategoriaRepository _categoriaRepository;
    private readonly IAcumuladoMensalReportRepository _acumuladoMensalReportRepository;
    private readonly IUsuarioLogado _usuarioLogado;
    private readonly IMetaFinanceiraService _metaFinanceiraService;

    public InvestimentoService(
        IAcumuladoMensalReportRepository acumuladoMensalReportRepository,
        IInvestimentoRepository investimentoRepository,
        ICategoriaRepository categoriaRepository,
        IUsuarioLogado usuarioLogado,
        IMetaFinanceiraService metaFinanceiraService)
    {
        _acumuladoMensalReportRepository = acumuladoMensalReportRepository;
        _investimentoRepository = investimentoRepository;
        _categoriaRepository = categoriaRepository;
        _usuarioLogado = usuarioLogado;
        _metaFinanceiraService = metaFinanceiraService;
    }

    public async Task<Result<ResultInvestimentoDTO>> Adicionar(CreateInvestimentoDTO createDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultInvestimentoDTO>();
        if (permissao.IsFailure)
            return permissao;

        Categoria categoria = await _categoriaRepository.GetById(createDTO.CategoriaId);
        var acessoCategoria = _usuarioLogado.ValidarAcessoLeitura<ResultInvestimentoDTO>(categoria, "Categoria informada não existe!");
        if (acessoCategoria.IsFailure)
            return acessoCategoria;

        if (!string.IsNullOrEmpty(createDTO.MetaFinanceiraId))
        {
            var metaResult = await _metaFinanceiraService.ObterPeloID(createDTO.MetaFinanceiraId);
            if (metaResult.IsFailure)
                return Result.Failure<ResultInvestimentoDTO>(metaResult.Error);
        }

        Investimento investimento = new(createDTO.Ano, createDTO.Mes, createDTO.Descricao, createDTO.Valor, categoria, _usuarioLogado.UsuarioContextoDados);

        await _investimentoRepository.Add(investimento);

        if (!string.IsNullOrEmpty(createDTO.MetaFinanceiraId))
        {
            var contribuicaoResult = await _metaFinanceiraService.AdicionarContribuicao(
                createDTO.MetaFinanceiraId,
                new ContribuicaoDTO
                {
                    Valor = investimento.Valor,
                    Data = DateTime.Now,
                    InvestimentoId = investimento.Id,
                    NomeInvestimento = investimento.Descricao
                });

            if (contribuicaoResult.IsFailure)
            {
                await _investimentoRepository.Delete(investimento);
                return Result.Failure<ResultInvestimentoDTO>(contribuicaoResult.Error);
            }
        }

        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(investimento.Mes, investimento.Ano, _usuarioLogado.IdContextoDados);

        ResultInvestimentoDTO rendimentoDTO = ObterResultInvestimentoDTO(investimento, reportAcumulado);

        return Result.Success(rendimentoDTO);
    }

    public async Task<Result<ResultInvestimentoDTO>> Atualizar(UpdateInvestimentoDTO updateDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultInvestimentoDTO>();
        if (permissao.IsFailure)
            return permissao;

        Investimento investimento = await _investimentoRepository.GetById(updateDTO.Id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultInvestimentoDTO>(investimento, "Investimento informado não existe!");
        if (acesso.IsFailure)
            return acesso;

        var categoriaResult = await ObterCategoriaParaAtualizacao(updateDTO.CategoriaId, investimento.CategoriaId, TipoCategoria.Investimento);

        if (categoriaResult.IsFailure)
            return Result.Failure<ResultInvestimentoDTO>(categoriaResult.Error);

        investimento.Atualizar(updateDTO.Descricao, updateDTO.Valor, categoriaResult.Value);

        await _investimentoRepository.Update(investimento);

        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(investimento.Mes, investimento.Ano, _usuarioLogado.IdContextoDados);

        return Result.Success(ObterResultInvestimentoDTO(investimento, reportAcumulado));
    }

    public async Task<Result> Excluir(string id)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var investimento = await _investimentoRepository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(investimento, "Investimento informado não existente");
        if (acesso.IsFailure)
            return acesso;

        await _investimentoRepository.Delete(investimento);

        return Result.Success();
    }

    public async Task<Result<ResultInvestimentoDTO>> ObterPeloID(string id)
    {
        var investimento = await _investimentoRepository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultInvestimentoDTO>(investimento, "Investimento informado não existente");
        if (acesso.IsFailure)
            return acesso;

        return Result.Success(ObterResultInvestimentoDTO(investimento));
    }

    public async Task<List<ResultInvestimentoDTO>> ObterMesAno(int mes, int ano)
    {
        var despesas = await _investimentoRepository.ObterPeloMes(mes, ano, _usuarioLogado.IdContextoDados);

        return despesas.Select(x => ObterResultInvestimentoDTO(x)).ToList();
    }

    public async Task<Result<ResultInvestimentoDTO>> AtualizarValor(UpdateValorTransacaoDTO updateValorTransacaoDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultInvestimentoDTO>();
        if (permissao.IsFailure)
            return permissao;

        var investimento = await _investimentoRepository.GetById(updateValorTransacaoDTO.Id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultInvestimentoDTO>(investimento, "Investimento informado não existe!");
        if (acesso.IsFailure)
            return acesso;

        investimento.AtualizarValor(updateValorTransacaoDTO.Valor);

        await _investimentoRepository.Update(investimento);

        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(investimento.Mes, investimento.Ano, _usuarioLogado.IdContextoDados);

        return Result.Success(ObterResultInvestimentoDTO(investimento, reportAcumulado));
    }

    private ResultInvestimentoDTO ObterResultInvestimentoDTO(Investimento investimento, AcumuladoMensalReport? reportAcumulado = null)
    {
        var result = new ResultInvestimentoDTO()
        {
            Ano = investimento.Ano,
            Mes = investimento.Mes,
            CategoriaNome = investimento.Categoria?.Nome,
            CategoriaId = investimento.CategoriaId,
            Id = investimento.Id,
            Descricao = investimento.Descricao,
            Valor = investimento.Valor,
            ReportAcumulado = reportAcumulado
        };

        return result;
    }

    private async Task<Result<Categoria>> ObterCategoriaParaAtualizacao(string categoriaIdInformada, string categoriaIdAtual, TipoCategoria tipoEsperado)
    {
        var categoriaId = string.IsNullOrWhiteSpace(categoriaIdInformada)
            ? categoriaIdAtual
            : categoriaIdInformada;

        var categoria = await _categoriaRepository.GetById(categoriaId);

        if (!_usuarioLogado.PertenceAoContexto(categoria))
            return Result.Failure<Categoria>(Error.NotFound("Categoria informada não existe!"));

        if (categoria.Tipo != tipoEsperado)
            return Result.Failure<Categoria>(Error.Validation("Categoria informada inválida para investimento."));

        return Result.Success(categoria);
    }
}
