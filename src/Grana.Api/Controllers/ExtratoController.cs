using Application.Dtos;
using Application.Interfaces;
using Domain.Models;
using Grana.Api.Controllers;
using Grana.Api.Exportacao;
using Grana.Domain.Notificacoes;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Tags("Extrato")]
[Route("api/contas/{id:guid}")]
public sealed class ExtratoController(IExtratoService extratoService) : ApiController
{
    [EndpointSummary("Mostra o extrato de uma conta no período")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("extrato")]
    public async Task<IActionResult> ObterExtratoConta(Guid id, [FromQuery] ExtratoContaDto extratoConta, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var extrato = await extratoService.ObterExtratoConta(UsuarioId, id, extratoConta, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Extrato encontrado.", MontarExtrato(extrato));
    }

    [EndpointSummary("Exporta o extrato de uma conta no período em CSV")]
    [ProducesResponseType<string>(StatusCodes.Status200OK, ExtratoCsv.TipoConteudo)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("extrato.csv")]
    public async Task<IActionResult> ExportarExtratoCsv(Guid id, [FromQuery] ExtratoContaDto extratoConta, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var extrato = await extratoService.ObterExtratoConta(UsuarioId, id, extratoConta, notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return Responder(notificacao, 200, null);

        return File(ExtratoCsv.Gerar(extrato), ExtratoCsv.TipoConteudo, ExtratoCsv.NomeArquivo(extrato));
    }

    private static object MontarExtrato(ExtratoConta extrato)
    {
        if (extrato is null)
            return null;

        return new
        {
            conta = new { id = extrato.Conta.Id, nome = extrato.Conta.Nome },
            dataInicio = extrato.DataInicio,
            dataFim = extrato.DataFim,
            saldoAnterior = extrato.SaldoAnterior,
            totalEntradas = extrato.TotalEntradas,
            totalSaidas = extrato.TotalSaidas,
            saldoFinal = extrato.SaldoFinal,
            movimentacoes = extrato.Movimentacoes.Select(MontarMovimentacao).ToList()
        };
    }

    private static object MontarMovimentacao(MovimentacaoExtrato movimentacao)
    {
        return new
        {
            id = movimentacao.Id,
            tipo = movimentacao.Tipo,
            data = movimentacao.Data,
            descricao = movimentacao.Descricao,
            valor = movimentacao.ValorComSinal,
            saldoApos = movimentacao.SaldoApos
        };
    }
}
