using Application.Dtos;
using Application.Interfaces;
using Domain.Enums;
using Domain.Models;
using Grana.Api.Controllers;
using Grana.Domain.Notificacoes;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Tags("Contas")]
[Route("api/contas")]
public sealed class ContaController(IContaService contaService) : ApiController
{
    [EndpointSummary("Cria uma conta")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpPost]
    public async Task<IActionResult> CriarConta(ContaCriarDto contaCriar, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var conta = await contaService.CriarConta(UsuarioId, contaCriar, notificacao, cancellationToken);

        return ResponderCriado(notificacao, nameof(ObterContaPorId), new { id = conta?.Id }, "Conta criada com sucesso.", MontarDetalhe(conta));
    }

    [EndpointSummary("Lista as contas")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<IActionResult> ListarContas([FromQuery] bool incluirInativas, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var contas = await contaService.ListarContas(UsuarioId, incluirInativas, cancellationToken);

        return Responder(notificacao, 200, "Contas encontradas.", contas.Select(MontarItem).ToList());
    }

    [EndpointSummary("Busca uma conta pelo id")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterContaPorId(Guid id, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var conta = await contaService.ObterContaPorId(UsuarioId, id, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Conta encontrada.", MontarDetalhe(conta));
    }

    [EndpointSummary("Renomeia uma conta")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> RenomearConta(Guid id, ContaRenomearDto contaRenomear, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var conta = await contaService.RenomearConta(UsuarioId, id, contaRenomear, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Conta atualizada com sucesso.", MontarDetalhe(conta));
    }

    [EndpointSummary("Desativa uma conta com saldo zero")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpPatch("{id:guid}/desativar")]
    public async Task<IActionResult> DesativarConta(Guid id, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var conta = await contaService.DesativarConta(UsuarioId, id, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Conta desativada com sucesso.", MontarDetalhe(conta));
    }

    [EndpointSummary("Reativa uma conta desativada")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpPatch("{id:guid}/reativar")]
    public async Task<IActionResult> ReativarConta(Guid id, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var conta = await contaService.ReativarConta(UsuarioId, id, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Conta reativada com sucesso.", MontarDetalhe(conta));
    }

    private static object MontarItem(Conta conta)
    {
        return new
        {
            id = conta.Id,
            nome = conta.Nome,
            tipo = conta.TipoConta,
            saldo = conta.Saldo,
            ativa = conta.StatusAtividadeConta == StatusAtividadeContaEnum.Ativo
        };
    }

    private static object MontarDetalhe(Conta conta)
    {
        if (conta is null)
            return null;

        return new
        {
            id = conta.Id,
            nome = conta.Nome,
            tipo = conta.TipoConta,
            saldo = conta.Saldo,
            ativa = conta.StatusAtividadeConta == StatusAtividadeContaEnum.Ativo,
            saldoInicial = conta.SaldoInicial,
            criadoEm = conta.CriadoEm
        };
    }
}
