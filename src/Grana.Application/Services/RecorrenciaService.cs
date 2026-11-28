using Application.Dtos;
using Application.Interfaces;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Services;

public sealed class RecorrenciaService(IRecorrenciaRepository recorrenciaRepository, IContaRepository contaRepository, ICategoriaRepository categoriaRepository, ILancamentoRepository lancamentoRepository, IUnitOfWork unitOfWork) : IRecorrenciaService
{
    public async Task<Recorrencia> CriarRecorrencia(Guid idUsuario, RecorrenciaCriarDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.ObterContaPorId(idUsuario, dto.contaId, cancellationToken);

        if (conta is null)
            notificacao.AdicionarNaoEncontrado("Conta não encontrada.");

        var categoria = await categoriaRepository.ObterCategoriaPorId(idUsuario, dto.categoriaId, cancellationToken);

        if (categoria is null)
            notificacao.AdicionarNaoEncontrado("Categoria não encontrada.");

        if (notificacao.TemNotificacoes)
            return null;

        var recorrencia = Recorrencia.CriacaoRecorrencia(conta, categoria, dto.valor, dto.diaDoMes, dto.dataInicio, dto.descricao, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        await recorrenciaRepository.AdicionarRecorrencia(recorrencia, cancellationToken);
        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return recorrencia;
    }

    public Task<IReadOnlyList<Recorrencia>> ListarRecorrencias(Guid idUsuario, CancellationToken cancellationToken)
    {
        return recorrenciaRepository.ListarRecorrencias(idUsuario, cancellationToken);
    }

    public async Task CancelarRecorrencia(Guid idUsuario, Guid idRecorrencia, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var recorrencia = await recorrenciaRepository.ObterRecorrenciaPorId(idUsuario, idRecorrencia, cancellationToken);

        if (recorrencia is null)
        {
            notificacao.AdicionarNaoEncontrado("Recorrência não encontrada.");
            return;
        }

        recorrencia.Cancelar(notificacao);

        if (notificacao.TemNotificacoes)
            return;

        await unitOfWork.Salvar(notificacao, cancellationToken);
    }

    public Task<IReadOnlyList<Guid>> ListarIdsRecorrenciasAtivas(CancellationToken cancellationToken)
    {
        return recorrenciaRepository.ListarIdsRecorrenciasAtivas(cancellationToken);
    }

    public async Task<int> GerarLancamentosVencidos(Guid idRecorrencia, DateOnly hoje, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var recorrencia = await recorrenciaRepository.ObterRecorrenciaAtivaParaGeracao(idRecorrencia, cancellationToken);

        if (recorrencia is null)
            return 0;

        var gerados = 0;

        while (true)
        {
            var lancamento = recorrencia.GerarProximoLancamento(hoje, notificacao);

            if (lancamento is null)
                return gerados;

            var totalDespesasNoMes = await lancamentoRepository.SomarDespesasDaCategoriaNoMes(recorrencia.IdUsuario, recorrencia.IdCategoria, lancamento.Data.Year, lancamento.Data.Month, cancellationToken);

            recorrencia.Categoria.VerificarOrcamento(totalDespesasNoMes + lancamento.Valor, notificacao);

            await lancamentoRepository.AdicionarLancamento(lancamento, cancellationToken);
            await unitOfWork.Salvar(notificacao, cancellationToken);

            if (notificacao.TemNotificacoes)
                return gerados;

            gerados++;
        }
    }
}
