using Application.Dtos;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Interfaces;

public interface ICategoriaService
{
    Task<Categoria> CriarCategoria(Guid idUsuario, CategoriaCriarDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task<Categoria> ObterCategoriaPorId(Guid idUsuario, Guid idCategoria, Notificacao notificacao, CancellationToken cancellationToken);

    Task<IReadOnlyList<Categoria>> ListarCategorias(Guid idUsuario, string tipo, Notificacao notificacao, CancellationToken cancellationToken);

    Task<Categoria> EditarCategoria(Guid idUsuario, Guid idCategoria, CategoriaEditarDto dto, Notificacao notificacao, CancellationToken cancellationToken);

    Task ExcluirCategoria(Guid idUsuario, Guid idCategoria, Notificacao notificacao, CancellationToken cancellationToken);
}
