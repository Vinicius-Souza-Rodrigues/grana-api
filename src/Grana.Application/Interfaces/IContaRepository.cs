using Domain.Models;

namespace Application.Interfaces;

public interface IContaRepository
{
    Task AdicionarConta(Conta conta, CancellationToken cancellationToken);

    Task<Conta> ObterContaPorId(Guid idUsuario, Guid idConta, CancellationToken cancellationToken);

    Task<bool> ExisteContaAtivaComNome(Guid idUsuario, string nome, Guid idContaIgnorada, CancellationToken cancellationToken);

    Task<IReadOnlyList<Conta>> ListarContas(Guid idUsuario, bool incluirInativas, CancellationToken cancellationToken);
}
