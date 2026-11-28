using Application.Interfaces;
using Domain.Models;
using Infraestructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infraestructure.Repositories;

public sealed class RecorrenciaRepository(GranaDbContext contexto) : IRecorrenciaRepository
{
    private IQueryable<Recorrencia> RecorrenciasCompletas => contexto.Recorrencias
        .Include(r => r.Conta)
        .Include(r => r.Categoria);

    public async Task AdicionarRecorrencia(Recorrencia recorrencia, CancellationToken cancellationToken)
    {
        await contexto.Recorrencias.AddAsync(recorrencia, cancellationToken);
    }

    public Task<Recorrencia> ObterRecorrenciaPorId(Guid idUsuario, Guid idRecorrencia, CancellationToken cancellationToken)
    {
        return RecorrenciasCompletas.FirstOrDefaultAsync(r => r.IdUsuario == idUsuario && r.Id == idRecorrencia, cancellationToken);
    }

    public async Task<IReadOnlyList<Recorrencia>> ListarRecorrencias(Guid idUsuario, CancellationToken cancellationToken)
    {
        return await RecorrenciasCompletas
            .Where(r => r.IdUsuario == idUsuario)
            .OrderByDescending(r => r.Ativa)
            .ThenBy(r => r.DiaDoMes)
            .ThenBy(r => r.CriadoEm)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExisteRecorrenciaComCategoria(Guid idUsuario, Guid idCategoria, CancellationToken cancellationToken)
    {
        return contexto.Recorrencias.AnyAsync(r => r.IdUsuario == idUsuario && r.IdCategoria == idCategoria, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> ListarIdsRecorrenciasAtivas(CancellationToken cancellationToken)
    {
        return await contexto.Recorrencias
            .Where(r => r.Ativa)
            .OrderBy(r => r.CriadoEm)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Recorrencia> ObterRecorrenciaAtivaParaGeracao(Guid idRecorrencia, CancellationToken cancellationToken)
    {
        return RecorrenciasCompletas.FirstOrDefaultAsync(r => r.Id == idRecorrencia && r.Ativa, cancellationToken);
    }
}
