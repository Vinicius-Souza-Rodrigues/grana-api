using Application.Dtos;
using Application.Interfaces;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Services;

public sealed class AuthService(IUsuarioRepository usuarioRepository, IRefreshTokenRepository refreshTokenRepository, IHashSenha hashSenha, IGeradorToken geradorToken, IUnitOfWork unitOfWork, TimeProvider relogio) : IAuthService
{
    public async Task<TokenAcesso> Login(UsuarioLoginDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var usuario = await usuarioRepository.ObterUsuarioPorEmail(dto.email, cancellationToken);

        Usuario.ValidarCredenciais(usuario, dto.senha, hashSenha.Verificar, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        return await EmitirTokens(usuario, Agora(), notificacao, cancellationToken);
    }

    public async Task<TokenAcesso> Refresh(RefreshTokenDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        RefreshToken.ValidarValorInformado(dto.refreshToken, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        var agora = Agora();
        var refreshToken = await refreshTokenRepository.ObterRefreshTokenPorHash(geradorToken.CalcularHashRefreshToken(dto.refreshToken), cancellationToken);

        if (refreshToken is not null && refreshToken.EstaRevogado)
            await RevogarTodos(refreshToken.IdUsuario, agora, cancellationToken);

        RefreshToken.ValidarUso(refreshToken, agora, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        var usuario = await usuarioRepository.ObterUsuarioPorId(refreshToken.IdUsuario, cancellationToken);

        refreshToken.Revogar(agora);

        return await EmitirTokens(usuario, agora, notificacao, cancellationToken);
    }

    public async Task Logout(RefreshTokenDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        RefreshToken.ValidarValorInformado(dto.refreshToken, notificacao);

        if (notificacao.TemNotificacoes)
            return;

        var refreshToken = await refreshTokenRepository.ObterRefreshTokenPorHash(geradorToken.CalcularHashRefreshToken(dto.refreshToken), cancellationToken);

        if (refreshToken is null || refreshToken.EstaRevogado)
            return;

        refreshToken.Revogar(Agora());

        await unitOfWork.Salvar(new Notificacao(), cancellationToken);
    }

    public async Task<Usuario> Registrar(UsuarioRegistrarDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var usuario = Usuario.CriacaoUsuario(dto.nome, dto.email, dto.senha, hashSenha.Gerar, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        if (await usuarioRepository.ExisteUsuarioComEmail(usuario.Email, cancellationToken))
        {
            notificacao.AdicionarConflito("Já existe um usuário com esse e-mail.");
            return null;
        }

        await usuarioRepository.AdicionarUsuario(usuario, cancellationToken);
        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return usuario;
    }

    private async Task<TokenAcesso> EmitirTokens(Usuario usuario, DateTime agora, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var valor = geradorToken.GerarRefreshToken();
        var refreshToken = RefreshToken.CriacaoRefreshToken(usuario.Id, geradorToken.CalcularHashRefreshToken(valor), agora);

        await refreshTokenRepository.AdicionarRefreshToken(refreshToken, cancellationToken);

        var salvamento = new Notificacao();
        await unitOfWork.Salvar(salvamento, cancellationToken);

        if (salvamento.TemNotificacoes)
        {
            notificacao.AdicionarNaoAutorizado(RefreshToken.MensagemInvalido);
            return null;
        }

        return geradorToken.Gerar(usuario) with { RefreshToken = valor, RefreshTokenExpiraEm = refreshToken.ExpiraEm };
    }

    private async Task RevogarTodos(Guid idUsuario, DateTime agora, CancellationToken cancellationToken)
    {
        foreach (var ativo in await refreshTokenRepository.ListarRefreshTokensAtivos(idUsuario, cancellationToken))
            ativo.Revogar(agora);

        await unitOfWork.Salvar(new Notificacao(), cancellationToken);
    }

    private DateTime Agora() => relogio.GetUtcNow().UtcDateTime;
}
