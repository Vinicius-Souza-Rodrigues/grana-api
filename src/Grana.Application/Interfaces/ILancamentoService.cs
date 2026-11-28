using Application.Dtos;
using Domain.Models;
using Domain.Shared.Paginacao;
using Grana.Domain.Notificacoes;

namespace Application.Interfaces;

public interface ILancamentoService
{
    Task<Lancamento> CriarLancamento(Guid idUsuario, LancamentoCriarDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task<Lancamento> ObterLancamentoPorId(Guid idUsuario, Guid idLancamento, Notificacao notificacao, CancellationToken cancellationToken);

    Task<PaginacaoPrincipal<Lancamento>> ListarLancamentos(Guid idUsuario, LancamentoListarDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task<Lancamento> EditarLancamento(Guid idUsuario, Guid idLancamento, LancamentoEditarDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task ExcluirLancamento(Guid idUsuario, Guid idLancamento, Notificacao notificacao, CancellationToken cancellationToken);
}
