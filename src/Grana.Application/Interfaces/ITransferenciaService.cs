using Application.Dtos;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Interfaces;

public interface ITransferenciaService
{
    Task<Transferencia> CriarTransferencia(Guid idUsuario, TransferenciaCriarDto dto, string chaveIdempotencia, Notificacao notificacao, CancellationToken cancellationToken);

    Task<Transferencia> ObterTransferenciaPorId(Guid idUsuario, Guid idTransferencia, Notificacao notificacao, CancellationToken cancellationToken);

    Task ExcluirTransferencia(Guid idUsuario, Guid idTransferencia, Notificacao notificacao, CancellationToken cancellationToken);

    Task<IReadOnlyList<Transferencia>> ListarTransferencias(Guid idUsuario, TransferenciaListarDto dto, Notificacao notificacao, CancellationToken cancellationToken);
}
