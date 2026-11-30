using Domain.Models;

namespace Application.Interfaces;

public interface IRefreshTokenRepository
{
    Task AdicionarRefreshToken(RefreshToken refreshToken, CancellationToken cancellationToken);

    Task<RefreshToken> ObterRefreshTokenPorHash(string tokenHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<RefreshToken>> ListarRefreshTokensAtivos(Guid idUsuario, CancellationToken cancellationToken);
}
