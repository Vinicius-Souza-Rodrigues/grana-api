using Domain.Models;

namespace Application.Interfaces;

public interface ITransferenciaRepository
{
    Task AdicionarTransferencia(Transferencia transferencia, CancellationToken cancellationToken);

    Task<Transferencia> ObterTransferenciaPorId(Guid idUsuario, Guid idTransferencia, CancellationToken cancellationToken);

    Task<Transferencia> ObterTransferenciaPorChaveIdempotencia(Guid idUsuario, string chaveIdempotencia, CancellationToken cancellationToken);

    Task RemoverTransferencia(Transferencia transferencia, CancellationToken cancellationToken);

    Task<IReadOnlyList<Transferencia>> ListarTransferencias(Guid idUsuario, FiltroTransferencia filtro, CancellationToken cancellationToken);
}
