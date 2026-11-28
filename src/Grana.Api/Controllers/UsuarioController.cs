using Application.Interfaces;
using Domain.Models;
using Grana.Api.Controllers;
using Grana.Domain.Notificacoes;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Tags("Usuários")]
[Route("api/usuarios")]
public sealed class UsuarioController(IUsuarioService usuarioService) : ApiController
{
    [EndpointSummary("Mostra os dados do usuário logado")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("me")]
    public async Task<IActionResult> ObterUsuarioLogado(CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var usuario = await usuarioService.ObterUsuarioPorId(UsuarioId, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Usuário encontrado.", MontarDetalhe(usuario));
    }

    private static object MontarDetalhe(Usuario usuario)
    {
        if (usuario is null)
            return null;

        return new
        {
            id = usuario.Id,
            nome = usuario.Nome,
            email = usuario.Email,
            criadoEm = usuario.CriadoEm
        };
    }
}
