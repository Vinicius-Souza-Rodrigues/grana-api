using Domain.Models;

namespace Application.Interfaces;

public interface IRecorrenciaRepository
{
    Task AdicionarRecorrencia(Recorrencia recorrencia, CancellationToken cancellationToken);

    Task<Recorrencia> ObterRecorrenciaPorId(Guid idUsuario, Guid idRecorrencia, CancellationToken cancellationToken);

    Task<IReadOnlyList<Recorrencia>> ListarRecorrencias(Guid idUsuario, CancellationToken cancellationToken);

    Task<bool> ExisteRecorrenciaComCategoria(Guid idUsuario, Guid idCategoria, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> ListarIdsRecorrenciasAtivas(CancellationToken cancellationToken);

    Task<Recorrencia> ObterRecorrenciaAtivaParaGeracao(Guid idRecorrencia, CancellationToken cancellationToken);
}
