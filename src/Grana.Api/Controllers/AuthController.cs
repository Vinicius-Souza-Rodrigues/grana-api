using Application.Dtos;
using Application.Interfaces;
using Domain.Models;
using Grana.Api.Controllers;
using Grana.Api.LimiteRequisicoes;
using Grana.Domain.Notificacoes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Api.Controllers;

[AllowAnonymous]
[Tags("Autenticação")]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ApiController
{
    [EndpointSummary("Registra um usuário")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [EnableRateLimiting(LimiteRequisicoesExtensions.PoliticaRegistro)]
    [HttpPost("registrar")]
    public async Task<IActionResult> Registrar(UsuarioRegistrarDto usuarioRegistrar, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var usuario = await authService.Registrar(usuarioRegistrar, notificacao, cancellationToken);

        return Responder(notificacao, 201, "Usuário registrado com sucesso.", MontarDetalhe(usuario));
    }

    [EndpointSummary("Faz login e devolve um token JWT")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [EnableRateLimiting(LimiteRequisicoesExtensions.PoliticaLogin)]
    [HttpPost("login")]
    public async Task<IActionResult> Login(UsuarioLoginDto usuarioLogin, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var token = await authService.Login(usuarioLogin, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Login realizado com sucesso.", MontarToken(token));
    }

    [EndpointSummary("Troca o refresh token por um token JWT e um refresh token novos")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshTokenDto refreshToken, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var token = await authService.Refresh(refreshToken, notificacao, cancellationToken);

        return Responder(notificacao, 200, "Token renovado com sucesso.", MontarToken(token));
    }

    [EndpointSummary("Faz logout revogando o refresh token")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshTokenDto refreshToken, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        await authService.Logout(refreshToken, notificacao, cancellationToken);

        return ResponderSemConteudo(notificacao);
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

    private static object MontarToken(TokenAcesso token)
    {
        if (token is null)
            return null;

        return new
        {
            token = token.Token,
            expiraEm = token.ExpiraEm,
            refreshToken = token.RefreshToken,
            refreshTokenExpiraEm = token.RefreshTokenExpiraEm
        };
    }
}
