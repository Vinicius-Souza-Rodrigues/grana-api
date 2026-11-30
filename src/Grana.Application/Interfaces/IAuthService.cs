using Application.Dtos;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Interfaces;

public interface IAuthService
{
    Task<Usuario> Registrar(UsuarioRegistrarDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task<TokenAcesso> Login(UsuarioLoginDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task<TokenAcesso> Refresh(RefreshTokenDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task Logout(RefreshTokenDto dto, Notificacao notificacao, CancellationToken cancellationToken);
}
