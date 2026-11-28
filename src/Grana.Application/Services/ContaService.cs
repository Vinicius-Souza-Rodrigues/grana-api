using Application.Dtos;
using Application.Interfaces;
using Domain.Enums;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Application.Services;

public sealed class ContaService(IContaRepository contaRepository, IUnitOfWork unitOfWork) : IContaService
{
    public async Task<Conta> CriarConta(Guid idUsuario, ContaCriarDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        Enum.TryParse(dto.tipo, true, out TipoContaEnum tipoConta);

        var conta = Conta.CriacaoConta(idUsuario, dto.nome, tipoConta, dto.saldoInicial, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        if (await contaRepository.ExisteContaAtivaComNome(idUsuario, conta.Nome, conta.Id, cancellationToken))
        {
            notificacao.AdicionarConflito("Já existe uma conta ativa com esse nome.");
            return null;
        }

        await contaRepository.AdicionarConta(conta, cancellationToken);
        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return conta;
    }

    public async Task<Conta> ObterContaPorId(Guid idUsuario, Guid idConta, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.ObterContaPorId(idUsuario, idConta, cancellationToken);

        if (conta is null)
            notificacao.AdicionarNaoEncontrado("Conta não encontrada.");

        return conta;
    }

    public Task<IReadOnlyList<Conta>> ListarContas(Guid idUsuario, bool incluirInativas, CancellationToken cancellationToken)
    {
        return contaRepository.ListarContas(idUsuario, incluirInativas, cancellationToken);
    }

    public async Task<Conta> RenomearConta(Guid idUsuario, Guid idConta, ContaRenomearDto dto, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.ObterContaPorId(idUsuario, idConta, cancellationToken);

        if (conta is null)
        {
            notificacao.AdicionarNaoEncontrado("Conta não encontrada.");
            return null;
        }

        if (await contaRepository.ExisteContaAtivaComNome(idUsuario, dto.nome?.Trim(), conta.Id, cancellationToken))
        {
            notificacao.AdicionarConflito("Já existe uma conta ativa com esse nome.");
            return null;
        }

        conta.RenomearNome(dto.nome, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return conta;
    }

    public async Task<Conta> DesativarConta(Guid idUsuario, Guid idConta, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.ObterContaPorId(idUsuario, idConta, cancellationToken);

        if (conta is null)
        {
            notificacao.AdicionarNaoEncontrado("Conta não encontrada.");
            return null;
        }

        conta.Desativar(notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return conta;
    }

    public async Task<Conta> ReativarConta(Guid idUsuario, Guid idConta, Notificacao notificacao, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.ObterContaPorId(idUsuario, idConta, cancellationToken);

        if (conta is null)
        {
            notificacao.AdicionarNaoEncontrado("Conta não encontrada.");
            return null;
        }

        if (await contaRepository.ExisteContaAtivaComNome(idUsuario, conta.Nome, conta.Id, cancellationToken))
        {
            notificacao.AdicionarConflito("Já existe uma conta ativa com esse nome.");
            return null;
        }

        conta.Reativar(notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        await unitOfWork.Salvar(notificacao, cancellationToken);

        if (notificacao.TemNotificacoes)
            return null;

        return conta;
    }

    public async Task<Notificacao> CreditarConta(Guid idUsuario, Guid idConta, decimal valorCredito, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var conta = await contaRepository.ObterContaPorId(idUsuario, idConta, cancellationToken);

        if (conta is null)
        {
            notificacao.AdicionarNaoEncontrado("Conta não encontrada.");
            return notificacao;
        }

        conta.Creditar(valorCredito, notificacao);

        if (!notificacao.TemNotificacoes)
            await unitOfWork.Salvar(notificacao, cancellationToken);

        return notificacao;
    }

    public async Task<Notificacao> DebitarConta(Guid idUsuario, Guid idConta, decimal valorDebito, CancellationToken cancellationToken)
    {
        var notificacao = new Notificacao();

        var conta = await contaRepository.ObterContaPorId(idUsuario, idConta, cancellationToken);

        if (conta is null)
        {
            notificacao.AdicionarNaoEncontrado("Conta não encontrada.");
            return notificacao;
        }

        conta.Debitar(valorDebito, notificacao);

        if (!notificacao.TemNotificacoes)
            await unitOfWork.Salvar(notificacao, cancellationToken);

        return notificacao;
    }
}
