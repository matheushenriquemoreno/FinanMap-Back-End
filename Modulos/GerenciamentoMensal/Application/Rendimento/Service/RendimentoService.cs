using Application.DTOs;
using Application.Interface;
using Application.Shared.Transacao.DTOs;
using Domain.Compartilhamento.Entity;
using Domain.Entity;
using Domain.Enum;
using Domain.Login.Interfaces;
using Domain.Relatorios.AcumuladoMensal;
using Domain.Relatorios.Entity;
using Domain.Repository;
using Mapster;

namespace Application.Service;

public class RendimentoService : IRendimentoService
{
    private readonly IRendimentoRepository _rendimentoRepository;
    private readonly ICategoriaRepository _categoriaRepository;
    private readonly IAcumuladoMensalReportRepository _acumuladoMensalReportRepository;
    private readonly IUsuarioLogado _usuarioLogado;

    public RendimentoService(IRendimentoRepository repository, ICategoriaRepository categoriaRepository, IAcumuladoMensalReportRepository acumuladoMensalReportRepository, IUsuarioLogado usuarioLogado)
    {
        _rendimentoRepository = repository;
        _categoriaRepository = categoriaRepository;
        _acumuladoMensalReportRepository = acumuladoMensalReportRepository;
        _usuarioLogado = usuarioLogado;
    }

    public async Task<Result<ResultRendimentoDTO>> Adicionar(CreateRendimentoDTO createDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultRendimentoDTO>();
        if (permissao.IsFailure)
            return permissao;

        Categoria? categoria = await _categoriaRepository.GetById(createDTO.CategoriaId);
        var acessoCategoria = _usuarioLogado.ValidarAcessoLeitura<ResultRendimentoDTO>(categoria, "Categoria informada não existe!");
        if (acessoCategoria.IsFailure)
            return acessoCategoria;

        Rendimento rendimento = new Rendimento(createDTO.Ano, createDTO.Mes, createDTO.Descricao, createDTO.Valor, categoria, _usuarioLogado.UsuarioContextoDados);

        await _rendimentoRepository.Add(rendimento);

        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(rendimento.Mes, rendimento.Ano, _usuarioLogado.IdContextoDados);

        ResultRendimentoDTO rendimentoDTO = ObterRendimentoDTO(rendimento, reportAcumulado);

        return Result.Success(rendimentoDTO);
    }

    public async Task<Result<ResultRendimentoDTO>> Atualizar(UpdateRendimentoDTO updateDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultRendimentoDTO>();
        if (permissao.IsFailure)
            return permissao;

        Rendimento rendimento = await _rendimentoRepository.GetById(updateDTO.Id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultRendimentoDTO>(rendimento, "Rendimento informado não existe!");
        if (acesso.IsFailure)
            return acesso;

        var categoriaResult = await ObterCategoriaParaAtualizacao(updateDTO.CategoriaId, rendimento.CategoriaId, TipoCategoria.Rendimento);

        if (categoriaResult.IsFailure)
            return Result.Failure<ResultRendimentoDTO>(categoriaResult.Error);

        rendimento.Atualizar(updateDTO.Descricao, updateDTO.Valor, categoriaResult.Value);

        await _rendimentoRepository.Update(rendimento);

        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(rendimento.Mes, rendimento.Ano, _usuarioLogado.IdContextoDados);

        ResultRendimentoDTO rendimentoDTO = ObterRendimentoDTO(rendimento, reportAcumulado);

        return Result.Success(rendimentoDTO);
    }

    public async Task<Result> Excluir(string id)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var rendimento = await _rendimentoRepository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(rendimento, "Rendimento informado não existe!");
        if (acesso.IsFailure)
            return acesso;

        await _rendimentoRepository.Delete(rendimento);

        return Result.Success();
    }

    public async Task<Result<ResultRendimentoDTO>> ObterPeloID(string id)
    {
        var rendimento = await _rendimentoRepository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultRendimentoDTO>(rendimento, "Rendimento informado não existe!");
        if (acesso.IsFailure)
            return acesso;

        return Result.Success(rendimento.Adapt<ResultRendimentoDTO>());
    }

    public async Task<List<ResultRendimentoDTO>> ObterRendimentoMes(int mes, int ano)
    {
        var rendimentos = await _rendimentoRepository.ObterPeloMes(mes, ano, _usuarioLogado.IdContextoDados);

        return rendimentos.Select(x => ObterRendimentoDTO(x)).ToList();
    }

    public async Task<Result<ResultRendimentoDTO>> AtualizarValor(UpdateValorTransacaoDTO updateValorTransacaoDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultRendimentoDTO>();
        if (permissao.IsFailure)
            return permissao;

        Rendimento rendimento = await _rendimentoRepository.GetById(updateValorTransacaoDTO.Id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultRendimentoDTO>(rendimento, "Rendimento informado não existe!");
        if (acesso.IsFailure)
            return acesso;

        rendimento.AtualizarValor(updateValorTransacaoDTO.Valor);

        await _rendimentoRepository.Update(rendimento);

        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(rendimento.Mes, rendimento.Ano, _usuarioLogado.IdContextoDados);

        return Result.Success(ObterRendimentoDTO(rendimento, reportAcumulado));
    }


    #region metodos privado
    private static ResultRendimentoDTO ObterRendimentoDTO(Rendimento rendimento, AcumuladoMensalReport? reportAcumulado = null)
    {
        var result = new ResultRendimentoDTO()
        {
            Ano = rendimento.Ano,
            Mes = rendimento.Mes,
            CategoriaNome = rendimento.Categoria?.Nome,
            CategoriaId = rendimento.Categoria?.Id,
            Id = rendimento.Id,
            Descricao = rendimento.Descricao,
            Valor = rendimento.Valor,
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
            return Result.Failure<Categoria>(Error.Validation("Categoria informada inválida para rendimento."));

        return Result.Success(categoria);
    }
    #endregion
}
