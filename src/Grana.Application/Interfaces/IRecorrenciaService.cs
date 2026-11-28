using Application.Dtos;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Interfaces;

public interface IRecorrenciaService
{
    Task<Recorrencia> CriarRecorrencia(Guid idUsuario, RecorrenciaCriarDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task<IReadOnlyList<Recorrencia>> ListarRecorrencias(Guid idUsuario, CancellationToken cancellationToken);

    Task CancelarRecorrencia(Guid idUsuario, Guid idRecorrencia, Notificacao notificacao, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> ListarIdsRecorrenciasAtivas(CancellationToken cancellationToken);

    Task<int> GerarLancamentosVencidos(Guid idRecorrencia, DateOnly hoje, Notificacao notificacao, CancellationToken cancellationToken);
}
