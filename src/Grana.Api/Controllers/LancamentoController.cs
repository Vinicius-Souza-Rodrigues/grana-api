using Application.Dtos;
using Application.Interfaces;
using Domain.Models;
using Domain.Shared.Paginacao;
using Grana.Api.Controllers;
using Grana.Domain.Notificacoes;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Tags("Lançamentos")]
[Route("api/lancamentos")]
public sealed class LancamentoController(ILancamentoService lancamentoService) : ApiController
{
    [EndpointSummary("Cria um lançamento e atualiza o saldo da conta")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpPost]
    public async Task<IActionResult> CriarLancamento(LancamentoCriarDto lancamentoCriar, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var lancamento = await lancamentoService.CriarLancamento(UsuarioId, lancamentoCriar, notificacao, cancellationToken);

        return ResponderCriado(notificacao, nameof(ObterLancamentoPorId), new { id = lancamento?.Id }, "Lançamento criado com sucesso.", MontarComSaldo(lancamento));
    }

    [EndpointSummary("Edita um lançamento e ajusta o saldo da conta")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> EditarLancamento(Guid id, LancamentoEditarDto lancamentoEditar, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var lancamento = await lancamentoService.EditarLancamento(UsuarioId, id, lancamentoEditar, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Lançamento atualizado com sucesso.", MontarComSaldo(lancamento));
    }

    [EndpointSummary("Exclui um lançamento e estorna o saldo da conta")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> ExcluirLancamento(Guid id, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        await lancamentoService.ExcluirLancamento(UsuarioId, id, notificacao, cancellationToken);

        return ResponderSemConteudo(notificacao);
    }

    [EndpointSummary("Lista os lançamentos com filtros e paginação")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpGet]
    public async Task<IActionResult> ListarLancamentos([FromQuery] LancamentoListarDto lancamentoListar, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var paginacao = await lancamentoService.ListarLancamentos(UsuarioId, lancamentoListar, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Lançamentos encontrados.", MontarPaginacao(paginacao));
    }

    [EndpointSummary("Busca um lançamento pelo id")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterLancamentoPorId(Guid id, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var lancamento = await lancamentoService.ObterLancamentoPorId(UsuarioId, id, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Lançamento encontrado.", MontarDetalhe(lancamento));
    }

    private static object MontarComSaldo(Lancamento lancamento)
    {
        if (lancamento is null)
            return null;

        return new
        {
            lancamento = MontarDetalhe(lancamento),
            saldoConta = lancamento.Conta.Saldo
        };
    }

    private static object MontarPaginacao(PaginacaoPrincipal<Lancamento> paginacao)
    {
        if (paginacao is null)
            return null;

        return new
        {
            itens = paginacao.Itens.Select(MontarItem).ToList(),
            pagina = paginacao.Pagina,
            tamanhoPagina = paginacao.TamanhoPagina,
            totalItens = paginacao.TotalItens,
            totalPaginas = paginacao.TotalPaginas
        };
    }

    private static object MontarItem(Lancamento lancamento)
    {
        return new
        {
            id = lancamento.Id,
            data = lancamento.Data,
            descricao = lancamento.Descricao,
            valor = lancamento.Valor,
            tipo = lancamento.TipoLancamento,
            conta = new { id = lancamento.Conta.Id, nome = lancamento.Conta.Nome },
            categoria = new { id = lancamento.Categoria.Id, nome = lancamento.Categoria.Nome }
        };
    }

    private static object MontarDetalhe(Lancamento lancamento)
    {
        if (lancamento is null)
            return null;

        return new
        {
            id = lancamento.Id,
            contaId = lancamento.IdConta,
            categoriaId = lancamento.IdCategoria,
            tipo = lancamento.TipoLancamento,
            valor = lancamento.Valor,
            data = lancamento.Data,
            descricao = lancamento.Descricao,
            criadoEm = lancamento.CriadoEm
        };
    }
}
