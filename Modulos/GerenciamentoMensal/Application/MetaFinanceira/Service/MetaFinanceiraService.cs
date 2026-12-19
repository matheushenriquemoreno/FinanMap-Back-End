using Application.MetaFinanceira.DTOs;
using Application.MetaFinanceira.Interface;
using Domain.Compartilhamento.Entity;
using Domain.Entity;
using Domain.Exceptions;
using Domain.Login.Interfaces;
using Domain.MetaFinanceira.Repository;

namespace Application.MetaFinanceira.Service;

public class MetaFinanceiraService : IMetaFinanceiraService
{
    private readonly IMetaFinanceiraRepository _repository;
    private readonly IUsuarioLogado _usuarioLogado;

    public MetaFinanceiraService(
        IMetaFinanceiraRepository repository,
        IUsuarioLogado usuarioLogado)
    {
        _repository = repository;
        _usuarioLogado = usuarioLogado;
    }

    private const string MensagemNaoEncontrada = "Meta financeira não encontrada.";

    public async Task<Result<ResultMetaFinanceiraDTO>> Adicionar(CreateMetaFinanceiraDTO dto)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultMetaFinanceiraDTO>();
        if (permissao.IsFailure)
            return permissao;

        var categoria = (CategoriaIconeMeta)dto.Categoria;

        var meta = new Domain.Entity.MetaFinanceira(
            dto.Nome, dto.ValorAlvo, dto.DataLimite,
            categoria, _usuarioLogado.UsuarioContextoDados);

        await _repository.Add(meta);

        return Result.Success(MapearParaDTO(meta));
    }

    public async Task<Result<ResultMetaFinanceiraDTO>> Atualizar(UpdateMetaFinanceiraDTO dto)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultMetaFinanceiraDTO>();
        if (permissao.IsFailure)
            return permissao;

        var meta = await _repository.GetById(dto.Id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultMetaFinanceiraDTO>(meta, MensagemNaoEncontrada);
        if (acesso.IsFailure)
            return acesso;

        var categoria = (CategoriaIconeMeta)dto.Categoria;
        meta.Atualizar(dto.Nome, dto.ValorAlvo, dto.DataLimite, categoria);

        await _repository.Update(meta);

        return Result.Success(MapearParaDTO(meta));
    }

    public async Task<Result> Excluir(string id)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var meta = await _repository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(meta, MensagemNaoEncontrada);
        if (acesso.IsFailure)
            return acesso;

        await _repository.Delete(meta);
        return Result.Success();
    }

    public async Task<Result<ResultMetaFinanceiraDTO>> ObterPeloID(string id)
    {
        var meta = await _repository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultMetaFinanceiraDTO>(meta, MensagemNaoEncontrada);
        if (acesso.IsFailure)
            return acesso;

        return Result.Success(MapearParaDTO(meta));
    }

    public async Task<List<ResultMetaFinanceiraDTO>> ObterTodas(bool? arquivadas = null)
    {
        var metas = await _repository.ObterPorUsuario(_usuarioLogado.IdContextoDados, arquivadas);
        return metas
            .OrderBy(m => m.Concluida)
            .ThenByDescending(m => m.DataCriacao)
            .Select(MapearParaDTO)
            .ToList();
    }

    public async Task<ResumoMetasDTO> ObterResumo(bool? arquivadas = null)
    {
        // O resumo segue o mesmo filtro da listagem: as contagens refletem
        // somente as metas do conjunto filtrado.
        var metas = await _repository.ObterPorUsuario(_usuarioLogado.IdContextoDados, arquivadas);

        return new ResumoMetasDTO
        {
            TotalMetas = metas.Sum(m => m.ValorAlvo),
            TotalInvestido = metas.Sum(m => m.ValorAtual),
            PercentualGeral = metas.Sum(m => m.ValorAlvo) > 0
                ? (metas.Sum(m => m.ValorAtual) / metas.Sum(m => m.ValorAlvo)) * 100
                : 0,
            MetasConcluidas = metas.Count(m => m.Concluida),
            TotalDeMetasAtivas = metas.Count
        };
    }

    public async Task<Result> Arquivar(string id)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var meta = await _repository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(meta, MensagemNaoEncontrada);
        if (acesso.IsFailure)
            return acesso;

        meta.Arquivar();
        await _repository.Update(meta);

        return Result.Success();
    }

    public async Task<Result> Desarquivar(string id)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var meta = await _repository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(meta, MensagemNaoEncontrada);
        if (acesso.IsFailure)
            return acesso;

        meta.Desarquivar();
        await _repository.Update(meta);

        return Result.Success();
    }

    public async Task<Result<ResultContribuicaoDTO>> AdicionarContribuicao(string metaId, ContribuicaoDTO dto)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultContribuicaoDTO>();
        if (permissao.IsFailure)
            return permissao;

        var meta = await _repository.GetById(metaId);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultContribuicaoDTO>(meta, MensagemNaoEncontrada);
        if (acesso.IsFailure)
            return acesso;

        if (meta.Arquivada)
            return Result.Failure<ResultContribuicaoDTO>(
                Error.Validation("Não é possível registrar contribuição em uma meta arquivada."));

        var notificacao = meta.AdicionarContribuicao(dto.Valor, dto.Data, dto.Descricao, dto.InvestimentoId, dto.NomeInvestimento);

        await _repository.Update(meta);

        var resultado = new ResultContribuicaoDTO
        {
            MetaAtualizada = MapearParaDTO(meta),
            Notificacao = notificacao != null ? new NotificacaoMetaDTO
            {
                Tipo = notificacao.Tipo.ToString(),
                Mensagem = notificacao.Mensagem
            } : null
        };

        return Result.Success(resultado);
    }

    public async Task<Result> RemoverContribuicao(string metaId, string contribuicaoId)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var meta = await _repository.GetById(metaId);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(meta, MensagemNaoEncontrada);
        if (acesso.IsFailure)
            return acesso;

        meta.RemoverContribuicao(contribuicaoId);
        await _repository.Update(meta);

        return Result.Success();
    }

    public async Task<Result<ResultContribuicaoDTO>> EditarContribuicao(string metaId, UpdateContribuicaoDTO dto)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultContribuicaoDTO>();
        if (permissao.IsFailure)
            return permissao;

        if (string.IsNullOrWhiteSpace(dto.ContribuicaoId))
            return Result.Failure<ResultContribuicaoDTO>(
                Error.Validation("O ID da contribuição é obrigatório."));

        var meta = await _repository.GetById(metaId);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultContribuicaoDTO>(meta, MensagemNaoEncontrada);
        if (acesso.IsFailure)
            return acesso;

        try
        {
            meta.EditarContribuicao(dto.ContribuicaoId, dto.Valor, dto.Descricao);
        }
        catch (DomainValidatorException ex)
        {
            return Result.Failure<ResultContribuicaoDTO>(Error.Validation(ex.Message));
        }

        await _repository.Update(meta);

        var resultado = new ResultContribuicaoDTO
        {
            MetaAtualizada = MapearParaDTO(meta),
            Notificacao = null
        };

        return Result.Success(resultado);
    }

    private ResultMetaFinanceiraDTO MapearParaDTO(Domain.Entity.MetaFinanceira meta)
    {
        return new ResultMetaFinanceiraDTO
        {
            Id = meta.Id,
            Nome = meta.Nome,
            ValorAlvo = meta.ValorAlvo,
            DataLimite = meta.DataLimite,
            Categoria = meta.Categoria,
            ValorAtual = meta.ValorAtual,
            PercentualProgresso = Math.Round(meta.PercentualProgresso, 1),
            Concluida = meta.Concluida,
            Arquivada = meta.Arquivada,
            DiasRestantes = Math.Max(0, (meta.DataLimite - DateTime.Today).Days),
            ValorFaltante = Math.Max(0, meta.ValorAlvo - meta.ValorAtual),
            Contribuicoes = meta.Contribuicoes
                .OrderByDescending(c => c.Data)
                .Select(c => new ContribuicaoResultDTO
                {
                    Id = c.Id,
                    Valor = c.Valor,
                    Data = c.Data,
                    Descricao = c.Descricao,
                    InvestimentoId = c.InvestimentoId,
                    NomeInvestimento = c.NomeInvestimento,
                    Origem = c.Origem.ToString()
                }).ToList(),
            DataCriacao = meta.DataCriacao
        };
    }
}
