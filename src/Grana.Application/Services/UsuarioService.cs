using Application.Interfaces;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Services;

public sealed class UsuarioService(IUsuarioRepository usuarioRepository) : IUsuarioService
{
    public async Task<Usuario> ObterUsuarioPorId(Guid idUsuario, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var usuario = await usuarioRepository.ObterUsuarioPorId(idUsuario, cancellationToken);

        if (usuario is null)
            notificacao.AdicionarNaoEncontrado("Usuário não encontrado.");

        return usuario;
    }
}
