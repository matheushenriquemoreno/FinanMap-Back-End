using Application.DTOs;
using Application.Interface;
using Application.Interfaces;
using Application.Shared.Transacao.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

public static class Despesa
{
    public static RouteGroupBuilder MapDespesaEndpoints(this IEndpointRouteBuilder enpointRouteBuilder)
    {
        var group = enpointRouteBuilder.MapGroup("/api/Despesas");

        group.MapGet("/{id:length(24)}", async (string id, IDespesaService service) =>
        {
            var result = await service.ObterPeloID(id);

            return result.MapResult();
        });

        group.MapGet("/", async ([FromQuery] int mes, [FromQuery] int ano, [FromQuery] string descricao, IDespesaService service) =>
        {
            var result = await service.ObterMesAno(mes, ano, descricao);

            return Results.Ok(result);
        });

        group.MapGet("/agrupada/{id:length(24)}", async (string id, IDespesaService service) =>
        {
            var result = await service.ObterDespesasDaAgrupadora(id);

            return Results.Ok(result);
        });

        group.MapPost("/", async (CreateDespesaDTO categoriadto, IDespesaService service) =>
        {
            var result = await service.Adicionar(categoriadto);

            return result.MapResultCreated();
        });

        group.MapPut("/", async (UpdateDespesaDTO categoriadto, IDespesaService service) =>
        {
            var result = await service.Atualizar(categoriadto);

            return result.MapResult();
        });

        group.MapPatch("/UpdateValor", async (UpdateValorTransacaoDTO rendimentoDTO, IDespesaService service) =>
        {
            var result = await service.AtualizarValor(rendimentoDTO);

            return result.MapResult();
        });

        // POST /api/Despesas/{id}/marcar-paga — Marcar despesa como paga
        // (apenas informativo na listagem; não afeta totais)
        group.MapPost("/{id:length(24)}/marcar-paga", async (string id, IDespesaService service) =>
        {
            var result = await service.MarcarComoPaga(id);

            return result.MapResult();
        });

        // POST /api/Despesas/{id}/desmarcar-paga — Desmarcar despesa como paga
        group.MapPost("/{id:length(24)}/desmarcar-paga", async (string id, IDespesaService service) =>
        {
            var result = await service.DesmarcarComoPaga(id);

            return result.MapResult();
        });


        group.MapPost("/lote", async (LancarDespesaLoteDTO dto, IDespesaService service) =>
        {
            var result = await service.LancarDespesaEmLoteAsync(dto);

            return result.MapResult();
        });

        group.MapPut("/{id:length(24)}/lote", async (string id, AtualizarLoteDespesaDTO dto, IDespesaService service) =>
        {
            var result = await service.AtualizarDespesaEmLoteAsync(id, dto);

            return result.MapResult();
        });

        group.MapDelete("/{id:length(24)}/lote/{modificador}", async (string id, Domain.Enums.ModificadorLote modificador, IDespesaService service) =>
        {
            var result = await service.ExcluirDespesaEmLoteAsync(id, modificador);

            return result.MapResult();
        });

        group.MapDelete("/{id:length(24)}", async (string id, IDespesaService service) =>
        {
            var result = await service.Excluir(id);

            return result.MapResult();
        });

        group.MapPost("/DeleteMany", async (DeleteTransacoesDTO registros, IDespesaService service) =>
        {
            List<Result> resultados = new();

            foreach (var registro in registros.IdTransacoes)
            {
                Result result = await service.Excluir(registro);
                resultados.Add(result);
            }

            return resultados.MapResult();
        });

        return group;
    }
}
