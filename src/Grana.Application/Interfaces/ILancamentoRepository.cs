using Domain.Models;
using Domain.Shared.Paginacao;

namespace Application.Interfaces;

public interface ILancamentoRepository
{
    Task AdicionarLancamento(Lancamento lancamento, CancellationToken cancellationToken);

    Task<Lancamento> ObterLancamentoPorId(Guid idUsuario, Guid idLancamento, CancellationToken cancellationToken);

    Task RemoverLancamento(Lancamento lancamento, CancellationToken cancellationToken);

    Task ListarLancamentos(Guid idUsuario, FiltroLancamento filtro, PaginacaoPrincipal<Lancamento> paginacao, CancellationToken cancellationToken);

    Task<bool> ExisteLancamentoComCategoria(Guid idUsuario, Guid idCategoria, CancellationToken cancellationToken);

    Task<IReadOnlyList<Lancamento>> ListarLancamentosDoMes(Guid idUsuario, int ano, int mes, CancellationToken cancellationToken);

    Task<IReadOnlyList<Lancamento>> ListarLancamentosDaContaAte(Guid idUsuario, Guid idConta, DateOnly dataFim, CancellationToken cancellationToken);

    Task<decimal> SomarDespesasDaCategoriaNoMes(Guid idUsuario, Guid idCategoria, int ano, int mes, CancellationToken cancellationToken);
}
