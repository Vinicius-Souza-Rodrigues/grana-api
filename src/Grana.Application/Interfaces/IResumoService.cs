using Application.Dtos;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Interfaces;

public interface IResumoService
{
    Task<ResumoMensal> ObterResumoMensal(Guid idUsuario, ResumoMensalDto dto, Notificacao notificacao, CancellationToken cancellationToken);
}
