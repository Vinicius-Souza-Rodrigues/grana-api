using Application.Dtos;
using Application.Interfaces;
using Domain.Models;
using Grana.Api.Controllers;
using Grana.Domain.Notificacoes;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Tags("Recorrências")]
[Route("api/recorrencias")]
public sealed class RecorrenciaController(IRecorrenciaService recorrenciaService) : ApiController
{
    [EndpointSummary("Cria um lançamento recorrente mensal")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost]
    public async Task<IActionResult> CriarRecorrencia(RecorrenciaCriarDto recorrenciaCriar, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var recorrencia = await recorrenciaService.CriarRecorrencia(UsuarioId, recorrenciaCriar, notificacao, cancellationToken);

        return Responder(notificacao, 201, "Recorrência criada com sucesso.", MontarDetalhe(recorrencia));
    }

    [EndpointSummary("Lista as recorrências")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<IActionResult> ListarRecorrencias(CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var recorrencias = await recorrenciaService.ListarRecorrencias(UsuarioId, cancellationToken);

        return Responder(notificacao, 200, "Recorrências encontradas.", recorrencias.Select(MontarDetalhe).ToList());
    }

    [EndpointSummary("Cancela uma recorrência")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> CancelarRecorrencia(Guid id, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        await recorrenciaService.CancelarRecorrencia(UsuarioId, id, notificacao, cancellationToken);

        return ResponderSemConteudo(notificacao);
    }

    private static object MontarDetalhe(Recorrencia recorrencia)
    {
        if (recorrencia is null)
            return null;

        return new
        {
            id = recorrencia.Id,
            conta = new { id = recorrencia.Conta.Id, nome = recorrencia.Conta.Nome },
            categoria = new { id = recorrencia.Categoria.Id, nome = recorrencia.Categoria.Nome },
            tipo = recorrencia.Categoria.TipoCategoria,
            valor = recorrencia.Valor,
            diaDoMes = recorrencia.DiaDoMes,
            dataInicio = recorrencia.DataInicio,
            descricao = recorrencia.Descricao,
            ativa = recorrencia.Ativa,
            ultimaDataGerada = recorrencia.UltimaDataGerada,
            criadoEm = recorrencia.CriadoEm
        };
    }
}
