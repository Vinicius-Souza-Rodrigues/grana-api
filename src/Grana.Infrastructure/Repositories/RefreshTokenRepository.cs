using Application.Interfaces;
using Domain.Models;
using Infraestructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infraestructure.Repositories;

public sealed class RefreshTokenRepository(GranaDbContext contexto) : IRefreshTokenRepository
{
    public async Task AdicionarRefreshToken(RefreshToken refreshToken, CancellationToken cancellationToken)
    {
        await contexto.RefreshTokens.AddAsync(refreshToken, cancellationToken);
    }

    public Task<RefreshToken> ObterRefreshTokenPorHash(string tokenHash, CancellationToken cancellationToken)
    {
        return contexto.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == tokenHash, cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>> ListarRefreshTokensAtivos(Guid idUsuario, CancellationToken cancellationToken)
    {
        return await contexto.RefreshTokens
            .Where(r => r.IdUsuario == idUsuario && r.RevogadoEm == null)
            .ToListAsync(cancellationToken);
    }
}
