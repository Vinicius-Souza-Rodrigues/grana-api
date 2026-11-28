using Application.Dtos;
using Application.Interfaces;
using Domain.Enums;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Services;

public sealed class CategoriaService(ICategoriaRepository categoriaRepository, ILancamentoRepository lancamentoRepository, IRecorrenciaRepository recorrenciaRepository, IUnitOfWork unitOfWork) : ICategoriaService
{
    public async Task<Categoria> CriarCategoria(Guid idUsuario, CategoriaCriarDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        Enum.TryParse(dto.tipo, true, out TipoCategoriaEnum tipoCategoria);

        var categoria = Categoria.CriacaoCategoria(idUsuario, dto.nome, tipoCategoria, dto.orcamentoMensal, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        if (await categoriaRepository.ExisteCategoriaComNome(idUsuario, categoria.Nome, categoria.TipoCategoria, categoria.Id, cancellationToken))
        {
            notificacao.AdicionarConflito("Já existe uma categoria com esse nome para esse tipo.");
            return null;
        }

        await categoriaRepository.AdicionarCategoria(categoria, cancellationToken);
        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return categoria;
    }

    public async Task<Categoria> ObterCategoriaPorId(Guid idUsuario, Guid idCategoria, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var categoria = await categoriaRepository.ObterCategoriaPorId(idUsuario, idCategoria, cancellationToken);

        if (categoria is null)
            notificacao.AdicionarNaoEncontrado("Categoria não encontrada.");

        return categoria;
    }

    public async Task<IReadOnlyList<Categoria>> ListarCategorias(Guid idUsuario, string tipo, Notificacao notificacao, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(tipo))
            return await categoriaRepository.ListarCategorias(idUsuario, null, cancellationToken);

        if (!Enum.TryParse(tipo, true, out TipoCategoriaEnum tipoCategoria) || !Enum.IsDefined(tipoCategoria))
        {
            notificacao.Adicionar("O tipo da categoria passado é inválido.");
            return null;
        }

        return await categoriaRepository.ListarCategorias(idUsuario, tipoCategoria, cancellationToken);
    }

    public async Task<Categoria> EditarCategoria(Guid idUsuario, Guid idCategoria, CategoriaEditarDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var categoria = await categoriaRepository.ObterCategoriaPorId(idUsuario, idCategoria, cancellationToken);

        if (categoria is null)
        {
            notificacao.AdicionarNaoEncontrado("Categoria não encontrada.");
            return null;
        }

        if (await categoriaRepository.ExisteCategoriaComNome(idUsuario, dto.nome?.Trim(), categoria.TipoCategoria, categoria.Id, cancellationToken))
        {
            notificacao.AdicionarConflito("Já existe uma categoria com esse nome para esse tipo.");
            return null;
        }

        categoria.Editar(dto.nome, dto.orcamentoMensal, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return categoria;
    }

    public async Task ExcluirCategoria(Guid idUsuario, Guid idCategoria, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var categoria = await categoriaRepository.ObterCategoriaPorId(idUsuario, idCategoria, cancellationToken);

        if (categoria is null)
        {
            notificacao.AdicionarNaoEncontrado("Categoria não encontrada.");
            return;
        }

        var possuiLancamentos = await lancamentoRepository.ExisteLancamentoComCategoria(idUsuario, categoria.Id, cancellationToken);

        var possuiRecorrencias = await recorrenciaRepository.ExisteRecorrenciaComCategoria(idUsuario, categoria.Id, cancellationToken);

        categoria.ValidarExclusao(possuiLancamentos, possuiRecorrencias, notificacao);

        if (notificacao.TemNotificacoes)
            return;

        await categoriaRepository.RemoverCategoria(categoria, cancellationToken);
        await unitOfWork.Salvar(notificacao, cancellationToken);
    }
}
