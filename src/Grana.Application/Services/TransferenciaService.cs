using Application.Dtos;
using Application.Interfaces;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Services;

public sealed class TransferenciaService(ITransferenciaRepository transferenciaRepository, IContaRepository contaRepository, IUnitOfWork unitOfWork) : ITransferenciaService
{
    public async Task<Transferencia> CriarTransferencia(Guid idUsuario, TransferenciaCriarDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var contaOrigem = await contaRepository.ObterContaPorId(idUsuario, dto.contaOrigemId, cancellationToken);

        if (contaOrigem is null)
            notificacao.AdicionarNaoEncontrado("Conta de origem não encontrada.");

        var contaDestino = await contaRepository.ObterContaPorId(idUsuario, dto.contaDestinoId, cancellationToken);

        if (contaDestino is null)
            notificacao.AdicionarNaoEncontrado("Conta de destino não encontrada.");

        if (notificacao.TemNotificacoes)
            return null;

        var transferencia = Transferencia.CriacaoTransferencia(contaOrigem, contaDestino, dto.valor, dto.data, dto.descricao, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        transferencia.Efetivar(notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        await transferenciaRepository.AdicionarTransferencia(transferencia, cancellationToken);
        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return transferencia;
    }

    public async Task<Transferencia> ObterTransferenciaPorId(Guid idUsuario, Guid idTransferencia, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var transferencia = await transferenciaRepository.ObterTransferenciaPorId(idUsuario, idTransferencia, cancellationToken);

        if (transferencia is null)
            notificacao.AdicionarNaoEncontrado("Transferência não encontrada.");

        return transferencia;
    }

    public async Task ExcluirTransferencia(Guid idUsuario, Guid idTransferencia, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var transferencia = await transferenciaRepository.ObterTransferenciaPorId(idUsuario, idTransferencia, cancellationToken);

        if (transferencia is null)
        {
            notificacao.AdicionarNaoEncontrado("Transferência não encontrada.");
            return;
        }

        transferencia.Estornar(notificacao);

        if (notificacao.TemNotificacoes)
            return;

        await transferenciaRepository.RemoverTransferencia(transferencia, cancellationToken);
        await unitOfWork.Salvar(notificacao, cancellationToken);
    }

    public async Task<IReadOnlyList<Transferencia>> ListarTransferencias(Guid idUsuario, TransferenciaListarDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var filtro = FiltroTransferencia.CriarFiltro(dto.contaId, dto.dataInicio, dto.dataFim, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        return await transferenciaRepository.ListarTransferencias(idUsuario, filtro, cancellationToken);
    }
}
