using Application.Interfaces;
using Grana.Domain.Notificacoes;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Infraestructure.Data;

public sealed class UnitOfWork(GranaDbContext contexto) : IUnitOfWork
{
    public async Task Salvar(Notificacao notificacao, CancellationToken cancellationToken)
    {
        try
        {
            await contexto.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            notificacao.AdicionarConflito("A conta foi alterada por outra operação. Tente novamente.");
        }
        catch (DbUpdateException excecao) when (excecao.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            notificacao.AdicionarConflito("Outra operação gravou os mesmos dados ao mesmo tempo. Tente novamente.");
        }
    }
}
