using Application.DTOs;
using Application.Interfaces;
using Application.Shared.Transacao.DTOs;
using Domain.Compartilhamento.Entity;
using Domain.Entity;
using Domain.Enums;
using Domain.Login.Interfaces;
using Domain.Relatorios.AcumuladoMensal;
using Domain.Relatorios.Entity;
using Domain.Repository;
using System.Text.RegularExpressions;

namespace Application.Services;

public class DespesaService : IDespesaService
{
    private readonly IDespesaRepository _repository;
    private readonly ICategoriaRepository _categoriaRepository;
    private readonly IAcumuladoMensalReportRepository _acumuladoMensalReportRepository;
    private readonly IUsuarioLogado _usuarioLogado;
    private readonly DespesaAgrupamentoService _agrupamentoService;

    public DespesaService(IDespesaRepository repository, ICategoriaRepository categoriaRepository, IAcumuladoMensalReportRepository acumuladoMensalReportRepository, IUsuarioLogado usuarioLogado)
    {
        _repository = repository;
        _categoriaRepository = categoriaRepository;
        _acumuladoMensalReportRepository = acumuladoMensalReportRepository;
        _usuarioLogado = usuarioLogado;
        _agrupamentoService = new DespesaAgrupamentoService(repository);
    }

    public async Task<Result<ResultDespesaDTO>> Adicionar(CreateDespesaDTO createDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultDespesaDTO>();
        if (permissao.IsFailure)
            return permissao;

        Categoria? categoria = await _categoriaRepository.GetById(createDTO.CategoriaId);
        var acessoCategoria = _usuarioLogado.ValidarAcessoLeitura<ResultDespesaDTO>(categoria, "Categoria informada não existe!");
        if (acessoCategoria.IsFailure)
            return acessoCategoria;

        Despesa despesa = new Despesa(createDTO.Ano, createDTO.Mes, createDTO.Descricao, createDTO.Valor, categoria, _usuarioLogado.UsuarioContextoDados);

        if (!string.IsNullOrEmpty(createDTO.IdDespesaAgrupadora))
        {
            var despesaAgrupadora = await _repository.GetById(createDTO.IdDespesaAgrupadora);
            var acessoAgrupadora = _usuarioLogado.ValidarAcessoLeitura<ResultDespesaDTO>(despesaAgrupadora, "Despesa para realizar agrupamento não existe!");
            if (acessoAgrupadora.IsFailure)
                return acessoAgrupadora;

            var contextoAgrupadora = await _agrupamentoService.CapturarContextoAsync(despesaAgrupadora.Id);
            _agrupamentoService.Vincular(despesa, despesaAgrupadora);
            await _agrupamentoService.SincronizarAgrupadoraComFilhasPendentesAsync(contextoAgrupadora, [despesa]);
        }

        // A leitura do acumulado não pode ocorrer depois da inserção: se ela falhar,
        // a chamada precisa terminar sem deixar uma despesa órfã para o consumidor.
        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(despesa.Mes, despesa.Ano, _usuarioLogado.IdContextoDados);

        await _repository.Add(despesa);

        ResultDespesaDTO rendimentoDTO = ObterDespesaDTO(despesa, reportAcumulado);

        return Result.Success(rendimentoDTO);
    }

    public async Task<Result<ResultDespesaDTO>> Atualizar(UpdateDespesaDTO updateDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultDespesaDTO>();
        if (permissao.IsFailure)
            return permissao;

        var despesa = await _repository.GetById(updateDTO.Id);
        var acessoDespesa = _usuarioLogado.ValidarAcessoLeitura<ResultDespesaDTO>(despesa, "Despesa informada não existente");
        if (acessoDespesa.IsFailure)
            return acessoDespesa;

        Categoria categoria = await _categoriaRepository.GetById(updateDTO.CategoriaId);
        var acessoCategoria = _usuarioLogado.ValidarAcessoLeitura<ResultDespesaDTO>(categoria, "Categoria informada não existe!");
        if (acessoCategoria.IsFailure)
            return acessoCategoria;

        if (despesa.EhAgrupadora())
        {
            if (updateDTO.IdDespesaAgrupadora.PossuiValor())
                return Result.Failure<ResultDespesaDTO>(Error.NotFound("Despesa que e usada para agrupar outras, não pode ser vinculada a nenhuma outra."));

            var valorAgrupamento = await _repository.GetValorTotalDespesasDaAgrupadora(despesa.Id);

            if (valorAgrupamento > updateDTO.Valor)
                return Result.Failure<ResultDespesaDTO>(Error.Validation($"Valor informado menor que o total das despesas agrupadas, valor total: {valorAgrupamento}"));
        }

        var contextosAgrupadoras = new Dictionary<string, DespesaAgrupamentoContexto>();
        await CapturarAgrupadoraAfetada(contextosAgrupadoras, despesa.IdDespesaAgrupadora);

        var resultAgrupamento = await AtualizarAgrupamento(despesa, updateDTO, contextosAgrupadoras);
        if (resultAgrupamento.IsFailure)
            return Result.Failure<ResultDespesaDTO>(resultAgrupamento.Error);

        despesa.Descricao = updateDTO.Descricao;
        despesa.AtualizarValor(updateDTO.Valor);
        despesa.PreencherCategoria(categoria);

        await _repository.Update(despesa);

        await SincronizarAgrupadoras(contextosAgrupadoras.Values);

        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(despesa.Mes, despesa.Ano, _usuarioLogado.IdContextoDados);

        ResultDespesaDTO rendimentoDTO = ObterDespesaDTO(despesa, reportAcumulado);

        return Result.Success(rendimentoDTO);
    }

    private async Task<Result> AtualizarAgrupamento(
        Despesa despesa,
        UpdateDespesaDTO updateDTO,
        Dictionary<string, DespesaAgrupamentoContexto> contextosAgrupadoras)
    {
        // Cenario de remover vinculo com a despesa agrupadora
        if (despesa.EstaAgrupada() &&
            updateDTO.IdDespesaAgrupadora.PossuiValor() == false)
        {
            _agrupamentoService.RemoverVinculo(despesa);
            return Result.Success();
        }

        // cenario de agrupamento após a criação da despesa
        if (updateDTO.IdDespesaAgrupadora.PossuiValor() &&
                despesa.EstaAgrupada() == false)
        {
            var despesaAgrupadora = await _repository.GetById(updateDTO.IdDespesaAgrupadora);
            var acessoAgrupadora = _usuarioLogado.ValidarAcessoLeitura(despesaAgrupadora, "Despesa para realizar agrupamento não existe!");
            if (acessoAgrupadora.IsFailure)
                return acessoAgrupadora;

            await CapturarAgrupadoraAfetada(contextosAgrupadoras, despesaAgrupadora.Id);
            _agrupamentoService.Vincular(despesa, despesaAgrupadora);
            return Result.Success();
        }

        // cenario de troca de agrupamento, era de uma despesa foi para outra.
        if (updateDTO.IdDespesaAgrupadora.PossuiValor() &&
                despesa.IdDespesaAgrupadora != updateDTO.IdDespesaAgrupadora)
        {
            _agrupamentoService.RemoverVinculo(despesa);

            var despesaAgrupadora = await _repository.GetById(updateDTO.IdDespesaAgrupadora);
            var acessoAgrupadora = _usuarioLogado.ValidarAcessoLeitura(despesaAgrupadora, "Despesa para realizar agrupamento não existe!");
            if (acessoAgrupadora.IsFailure)
                return acessoAgrupadora;

            await CapturarAgrupadoraAfetada(contextosAgrupadoras, despesaAgrupadora.Id);
            _agrupamentoService.Vincular(despesa, despesaAgrupadora);

            return Result.Success();
        }

        return Result.Success();
    }

    public async Task<Result> Excluir(string id)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        Despesa despesa = await _repository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(despesa, "Despesa informada não existente");
        if (acesso.IsFailure)
            return acesso;

        if (despesa.EstaAgrupada())
        {
            var contextoAgrupadora = await _agrupamentoService.CapturarContextoAsync(despesa.IdDespesaAgrupadora);
            await _repository.Delete(despesa);
            await _agrupamentoService.SincronizarAgrupadoraAsync(contextoAgrupadora);
            return Result.Success();
        }
        else if (despesa.EhAgrupadora())
        {
            var despesasFilhas = (await _repository.GetDespesasDaAgrupadora(despesa.Id))
                .Where(_usuarioLogado.PertenceAoContexto);

            foreach (var filha in despesasFilhas)
            {
                await _repository.Delete(filha);
            }
        }

        await _repository.Delete(despesa);

        return Result.Success();
    }

    public async Task<Result<ResultDespesaDTO>> ObterPeloID(string id)
    {
        var despesa = await _repository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultDespesaDTO>(despesa, "Despesa informada não existente");
        if (acesso.IsFailure)
            return acesso;

        return Result.Success(ObterDespesaDTO(despesa));
    }

    public async Task<List<ResultDespesaDTO>> ObterMesAno(int mes, int ano, string descricao)
    {
        var despesas = await _repository.GetPeloMes(mes, ano, _usuarioLogado.IdContextoDados, descricao);

        return despesas.Select(x => ObterDespesaDTO(x)).ToList();
    }

    public async Task<List<ResultDespesaDTO>> ObterDespesasDaAgrupadora(string idDespesa)
    {
        var agrupadora = await _repository.GetById(idDespesa);
        if (!_usuarioLogado.PertenceAoContexto(agrupadora))
            return [];

        var despesas = await _repository.GetDespesasDaAgrupadora(idDespesa);

        return despesas
            .Where(_usuarioLogado.PertenceAoContexto)
            .Select(x => ObterDespesaDTO(x))
            .ToList();
    }

    public async Task<Result<ResultDespesaDTO>> AtualizarValor(UpdateValorTransacaoDTO updateValorTransacaoDTO)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita<ResultDespesaDTO>();
        if (permissao.IsFailure)
            return permissao;

        var despesa = await _repository.GetById(updateValorTransacaoDTO.Id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura<ResultDespesaDTO>(despesa, "Despesa informado não existe!");
        if (acesso.IsFailure)
            return acesso;

        if (despesa.EhAgrupadora())
        {
            var valorAgrupamento = await _repository.GetValorTotalDespesasDaAgrupadora(despesa.Id);

            if (valorAgrupamento > updateValorTransacaoDTO.Valor)
                return Result.Failure<ResultDespesaDTO>(Error.Validation($"Valor informado menor que o total das despesas agrupadas, valor total: {valorAgrupamento}"));
        }

        var contextoAgrupadora = despesa.EstaAgrupada()
            ? await _agrupamentoService.CapturarContextoAsync(despesa.IdDespesaAgrupadora)
            : null;

        despesa.AtualizarValor(updateValorTransacaoDTO.Valor);

        await _repository.Update(despesa);

        await _agrupamentoService.SincronizarAgrupadoraAsync(contextoAgrupadora);
        if (contextoAgrupadora != null)
            despesa.Agrupadora = contextoAgrupadora.Agrupadora;

        var reportAcumulado = await _acumuladoMensalReportRepository.Obter(despesa.Mes, despesa.Ano, _usuarioLogado.IdContextoDados);

        return Result.Success(ObterDespesaDTO(despesa, reportAcumulado));
    }

    public async Task<Result> MarcarComoPaga(string id)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var despesa = await _repository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(despesa, "Despesa informada não existente");
        if (acesso.IsFailure)
            return acesso;

        // Afeta somente a despesa clicada: marcar uma agrupadora como paga
        // não persiste Paga nas filhas (elas são consideradas pagas apenas
        // visualmente, via Agrupadora, em ObterDespesaDTO). Também não há
        // sincronização de valores nem de totais — Paga é só informativo.
        despesa.MarcarComoPaga();

        await _repository.Update(despesa);

        return Result.Success();
    }

    public async Task<Result> DesmarcarComoPaga(string id)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var despesa = await _repository.GetById(id);
        var acesso = _usuarioLogado.ValidarAcessoLeitura(despesa, "Despesa informada não existente");
        if (acesso.IsFailure)
            return acesso;

        despesa.DesmarcarComoPaga();

        await _repository.Update(despesa);

        return Result.Success();
    }

    private static ResultDespesaDTO ObterDespesaDTO(Despesa despesa, AcumuladoMensalReport? reportAcumulado = null)
    {
        var result = new ResultDespesaDTO()
        {
            Ano = despesa.Ano,
            Mes = despesa.Mes,
            CategoriaNome = despesa.Categoria?.Nome,
            CategoriaId = despesa.CategoriaId,
            Id = despesa.Id,
            Descricao = despesa.Descricao,
            Valor = despesa.Valor,
            ReportAcumulado = reportAcumulado,
            EhDespesaAgrupadora = despesa.DespesaAgrupadora,
            IdDespesaAgrupadora = despesa.IdDespesaAgrupadora,
            Agrupadora = despesa.Agrupadora is not null ? ObterDespesaDTO(despesa.Agrupadora) : null,
            DespesaOrigemId = despesa.DespesaOrigemId,
            IsRecorrente = despesa.IsRecorrente,
            IsParcelado = despesa.IsParcelado,
            ParcelaAtual = despesa.ParcelaAtual,
            TotalParcelas = despesa.TotalParcelas,
            // Uma filha é considerada paga quando a sua agrupadora está paga,
            // sem que isso seja persistido na filha: o front mostra o badge
            // a partir deste valor efetivo.
            Paga = despesa.Paga || (despesa.Agrupadora?.Paga == true)
        };

        return result;
    }

    public async Task<Result> LancarDespesaEmLoteAsync(LancarDespesaLoteDTO dto)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        if (dto.QuantidadeMeses > 24)
            return Result.Failure(Error.Validation("A quantidade de meses para recorrência ou parcelamento não pode ser superior a 24 meses."));

        Categoria categoria = await _categoriaRepository.GetById(dto.CategoriaId);
        var acessoCategoria = _usuarioLogado.ValidarAcessoLeitura(categoria, "Categoria informada não existe!");
        if (acessoCategoria.IsFailure)
            return acessoCategoria;

        var despesas = new List<Domain.Entity.Despesa>();
        var contextosAgrupadoras = new Dictionary<string, DespesaAgrupamentoContexto>();
        string despesaOrigemId = Guid.NewGuid().ToString();

        // Se tem agrupadora, buscar a agrupadora do mês inicial como referência
        Despesa agrupadoaReferencia = null;
        if (!string.IsNullOrEmpty(dto.IdDespesaAgrupadora))
        {
            agrupadoaReferencia = await _repository.GetById(dto.IdDespesaAgrupadora);
            var acessoAgrupadora = _usuarioLogado.ValidarAcessoLeitura(agrupadoaReferencia, "Despesa agrupadora não encontrada.");
            if (acessoAgrupadora.IsFailure)
                return acessoAgrupadora;
        }

        int anoCorrente = dto.AnoInicial;
        int mesCorrente = dto.MesInicial;

        decimal valorParcelaNormal = dto.IsParcelado ? Math.Round(dto.ValorTotal / dto.QuantidadeMeses, 2) : dto.ValorTotal;
        decimal valorAcumulado = 0;

        for (int i = 1; i <= dto.QuantidadeMeses; i++)
        {
            decimal valor = valorParcelaNormal;

            if (dto.IsParcelado)
            {
                if (i == dto.QuantidadeMeses)
                {
                    valor = dto.ValorTotal - valorAcumulado;
                }
                valorAcumulado += valor;
            }

            string descricao = dto.Descricao;

            var despesa = new Despesa(anoCorrente, mesCorrente, descricao, valor, categoria, _usuarioLogado.UsuarioContextoDados)
            {
                DespesaOrigemId = despesaOrigemId,
                IsParcelado = dto.IsParcelado,
                IsRecorrente = dto.IsRecorrenteFixa,
                ParcelaAtual = dto.IsParcelado ? i : null,
                TotalParcelas = dto.IsParcelado ? dto.QuantidadeMeses : null
            };

            // NOVO: Vincular à agrupadora do mês correspondente
            if (agrupadoaReferencia != null)
            {
                var agrupadoaDoMes = await ObterOuClonarAgrupadora(agrupadoaReferencia, anoCorrente, mesCorrente);

                await CapturarAgrupadoraAfetada(contextosAgrupadoras, agrupadoaDoMes.Id);
                _agrupamentoService.Vincular(despesa, agrupadoaDoMes);
            }

            despesas.Add(despesa);

            mesCorrente++;
            if (mesCorrente > 12)
            {
                mesCorrente = 1;
                anoCorrente++;
            }
        }

        if (despesas.Any())
            await _repository.InsertManyAsync(despesas);

        await SincronizarAgrupadoras(contextosAgrupadoras.Values);

        return Result.Success();
    }

    public async Task<Result> AtualizarDespesaEmLoteAsync(string id, AtualizarLoteDespesaDTO dto)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var despesaAlvo = await _repository.GetById(id);
        var acessoDespesa = _usuarioLogado.ValidarAcessoLeitura(despesaAlvo, "Despesa alvo não encontrada.");
        if (acessoDespesa.IsFailure)
            return acessoDespesa;

        if (string.IsNullOrEmpty(despesaAlvo.DespesaOrigemId))
            return Result.Failure(Error.Validation("Esta despesa não faz parte de um lote."));

        Categoria categoria = await _categoriaRepository.GetById(dto.NovaCategoriaId);
        var acessoCategoria = _usuarioLogado.ValidarAcessoLeitura(categoria, "Categoria não encontrada.");
        if (acessoCategoria.IsFailure)
            return acessoCategoria;

        IEnumerable<Domain.Entity.Despesa> loteCompleto = (await _repository.GetDespesasDoLoteAsync(despesaAlvo.DespesaOrigemId))
            .Where(_usuarioLogado.PertenceAoContexto);
        IEnumerable<Domain.Entity.Despesa> despesasParaAtualizar = loteCompleto;

        if (dto.Modificador == ModificadorLote.ApenasEsta)
        {
            despesasParaAtualizar = loteCompleto.Where(d => d.Id == despesaAlvo.Id);
        }
        else if (dto.Modificador == ModificadorLote.EstaEProximas)
        {
            if (despesaAlvo.IsParcelado)
                despesasParaAtualizar = loteCompleto.Where(d => d.ParcelaAtual >= despesaAlvo.ParcelaAtual);
            else
                despesasParaAtualizar = loteCompleto.Where(d => d.Ano > despesaAlvo.Ano || (d.Ano == despesaAlvo.Ano && d.Mes >= despesaAlvo.Mes));
        }

        despesasParaAtualizar = despesasParaAtualizar.ToList();

        var contextosAgrupadoras = new Dictionary<string, DespesaAgrupamentoContexto>();
        Despesa agrupadoraReferencia = null;
        var descricaoNormalizada = NormalizarDescricaoParcela(dto.NovaDescricao);

        if (dto.IdDespesaAgrupadora != null && dto.IdDespesaAgrupadora.PossuiValor())
        {
            agrupadoraReferencia = await _repository.GetById(dto.IdDespesaAgrupadora);
            var acessoAgrupadora = _usuarioLogado.ValidarAcessoLeitura(agrupadoraReferencia, "Despesa agrupadora não encontrada.");
            if (acessoAgrupadora.IsFailure)
                return acessoAgrupadora;
        }

        foreach (var despesa in despesasParaAtualizar)
        {
            await CapturarAgrupadoraAfetada(contextosAgrupadoras, despesa.IdDespesaAgrupadora);

            var resultAgrupamento = await AtualizarAgrupamentoDespesaEmLote(
                despesa,
                dto.IdDespesaAgrupadora,
                agrupadoraReferencia,
                contextosAgrupadoras);

            if (resultAgrupamento.IsFailure)
                return Result.Failure(resultAgrupamento.Error);

            despesa.Descricao = descricaoNormalizada;
            despesa.AtualizarValor(dto.NovoValor);

            despesa.PreencherCategoria(categoria);
        }

        await _repository.UpdateManyAsync(despesasParaAtualizar);

        await SincronizarAgrupadoras(contextosAgrupadoras.Values);

        return Result.Success();
    }

    private async Task<Result> AtualizarAgrupamentoDespesaEmLote(
        Despesa despesa,
        string idDespesaAgrupadora,
        Despesa agrupadoraReferencia,
        Dictionary<string, DespesaAgrupamentoContexto> contextosAgrupadoras)
    {
        if (idDespesaAgrupadora == null)
            return Result.Success();

        if (idDespesaAgrupadora.PossuiValor() == false)
        {
            _agrupamentoService.RemoverVinculo(despesa);
            return Result.Success();
        }

        if (agrupadoraReferencia == null)
            return Result.Failure(Error.NotFound("Despesa agrupadora não encontrada."));

        var agrupadoraDoMes = await ObterOuClonarAgrupadora(agrupadoraReferencia, despesa.Ano, despesa.Mes);
        await CapturarAgrupadoraAfetada(contextosAgrupadoras, agrupadoraDoMes.Id);

        if (despesa.IdDespesaAgrupadora == agrupadoraDoMes.Id)
        {
            despesa.Agrupadora = agrupadoraDoMes;
            return Result.Success();
        }

        _agrupamentoService.RemoverVinculo(despesa);

        _agrupamentoService.Vincular(despesa, agrupadoraDoMes);

        return Result.Success();
    }

    private static string NormalizarDescricaoParcela(string descricao)
    {
        if (string.IsNullOrWhiteSpace(descricao))
            return descricao;

        return Regex.Replace(descricao, @"(?:\s+\(\d+/\d+\))+$", string.Empty).Trim();
    }

    public async Task<Result> ExcluirDespesaEmLoteAsync(string id, ModificadorLote modificador)
    {
        var permissao = _usuarioLogado.ValidarPermissaoEscrita();
        if (permissao.IsFailure)
            return permissao;

        var despesaAlvo = await _repository.GetById(id);
        var acessoDespesa = _usuarioLogado.ValidarAcessoLeitura(despesaAlvo, "Despesa alvo não encontrada.");
        if (acessoDespesa.IsFailure)
            return acessoDespesa;

        if (string.IsNullOrEmpty(despesaAlvo.DespesaOrigemId))
            return Result.Failure(Error.Validation("Esta despesa não faz parte de um lote."));

        IEnumerable<Domain.Entity.Despesa> loteCompleto = (await _repository.GetDespesasDoLoteAsync(despesaAlvo.DespesaOrigemId))
            .Where(_usuarioLogado.PertenceAoContexto);
        IEnumerable<Domain.Entity.Despesa> despesasParaExcluir = loteCompleto;

        if (modificador == ModificadorLote.ApenasEsta)
        {
            despesasParaExcluir = loteCompleto.Where(d => d.Id == despesaAlvo.Id);
        }
        else if (modificador == ModificadorLote.EstaEProximas)
        {
            if (despesaAlvo.IsParcelado)
                despesasParaExcluir = loteCompleto.Where(d => d.ParcelaAtual >= despesaAlvo.ParcelaAtual);
            else
                despesasParaExcluir = loteCompleto.Where(d => d.Ano > despesaAlvo.Ano || (d.Ano == despesaAlvo.Ano && d.Mes >= despesaAlvo.Mes));
        }

        var contextosAgrupadoras = new Dictionary<string, DespesaAgrupamentoContexto>();
        foreach (var despesa in despesasParaExcluir)
        {
            if (despesa.EstaAgrupada())
                await CapturarAgrupadoraAfetada(contextosAgrupadoras, despesa.IdDespesaAgrupadora);
        }

        await _repository.DeleteManyAsync(despesasParaExcluir);

        await SincronizarAgrupadoras(contextosAgrupadoras.Values);

        return Result.Success();
    }

    private async Task CapturarAgrupadoraAfetada(
        Dictionary<string, DespesaAgrupamentoContexto> contextosAgrupadoras,
        string idDespesaAgrupadora)
    {
        if (idDespesaAgrupadora.PossuiValor() == false || contextosAgrupadoras.ContainsKey(idDespesaAgrupadora))
            return;

        var contexto = await _agrupamentoService.CapturarContextoAsync(idDespesaAgrupadora);
        if (contexto != null)
            contextosAgrupadoras[idDespesaAgrupadora] = contexto;
    }

    private async Task SincronizarAgrupadoras(IEnumerable<DespesaAgrupamentoContexto> contextosAgrupadoras)
    {
        foreach (var contexto in contextosAgrupadoras)
        {
            await _agrupamentoService.SincronizarAgrupadoraAsync(contexto);
        }
    }

    private async Task<Despesa> ObterOuClonarAgrupadora(Despesa agrupadoaReferencia, int ano, int mes)
    {
        // Caso 1: A agrupadora é do próprio mês que estamos criando
        if (agrupadoaReferencia.Ano == ano && agrupadoaReferencia.Mes == mes)
            return agrupadoaReferencia;

        // Caso 2: Buscar agrupadora existente no mês/ano alvo
        var agrupadorasNoMes = await _repository.GetWhere(
            x => x.Ano == ano
                 && x.Mes == mes
                 && x.Descricao == agrupadoaReferencia.Descricao
                 && x.CategoriaId == agrupadoaReferencia.CategoriaId
                 && x.UsuarioId == agrupadoaReferencia.UsuarioId);

        var agrupadoaExistente = agrupadorasNoMes.FirstOrDefault(x => x.EhAgrupadora()
            || x.Descricao == agrupadoaReferencia.Descricao);

        if (agrupadoaExistente != null)
            return agrupadoaExistente;

        // Caso 3: Clonar a agrupadora para o mês futuro
        var clone = agrupadoaReferencia.Clone();
        clone.Ano = ano;
        clone.Mes = mes;
        clone.AtualizarValor(0); // Inicia com valor zero, será incrementado pelas filhas
        clone.MarcarDespesaComoAgrupadora();

        // Limpar dados de lote da agrupadora clonada (agrupadora não faz parte de lote)
        // Paga já nasce false pelo Clone(), como as despesas replicadas.
        clone.DespesaOrigemId = null;
        clone.IsParcelado = false;
        clone.IsRecorrente = false;
        clone.ParcelaAtual = null;
        clone.TotalParcelas = null;

        await _repository.Add(clone);
        return clone;
    }
}
