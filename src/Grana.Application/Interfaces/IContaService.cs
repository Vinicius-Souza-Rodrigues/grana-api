using Application.Dtos;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Interfaces;

public interface IContaService
{
    Task<Conta> CriarConta(Guid idUsuario, ContaCriarDto dto, Notificacao notificacao, CancellationToken cancellationToken);
    
    Task<Conta> ObterContaPorId(Guid idUsuario, Guid idConta, Notificacao notificacao, CancellationToken cancellationToken);

    Task<IReadOnlyList<Conta>> ListarContas(Guid idUsuario, bool incluirInativas, CancellationToken cancellationToken);

    Task<Conta> RenomearConta(Guid idUsuario, Guid idConta, ContaRenomearDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task<Conta> DesativarConta(Guid idUsuario, Guid idConta, Notificacao notificacao, CancellationToken cancellationToken);

    Task<Conta> ReativarConta(Guid idUsuario, Guid idConta, Notificacao notificacao, CancellationToken cancellationToken);

    Task<Notificacao> CreditarConta(Guid idUsuario, Guid idConta, decimal valorCredito, CancellationToken cancellationToken);

    Task<Notificacao> DebitarConta(Guid idUsuario, Guid idConta, decimal valorCredito, CancellationToken cancellationToken);
}
