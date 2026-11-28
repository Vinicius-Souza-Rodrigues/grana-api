using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Interfaces;

public interface IUsuarioService
{
    Task<Usuario> ObterUsuarioPorId(Guid idUsuario, Notificacao notificacao, CancellationToken cancellationToken);
}
