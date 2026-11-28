using Application.Services;
using Domain.Enums;
using Domain.Models;
using Grana.Domain.Notificacoes;
using Infraestructure.Data;
using Infraestructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Tests.Shared;

namespace Tests.Application;

public sealed class RecorrenciaServiceTest
{
    private readonly string _nomeBanco = Guid.NewGuid().ToString();

    private GranaDbContext NovoContexto() => BancoEmMemoria.CriarContexto(_nomeBanco);

    private static RecorrenciaService NovoService(GranaDbContext contexto)
        => new(new RecorrenciaRepository(contexto), new ContaRepository(contexto), new CategoriaRepository(contexto), new LancamentoRepository(contexto), new UnitOfWork(contexto));

    private async Task<Recorrencia> SalvarRecorrencia(decimal saldo, decimal valor, int diaDoMes, DateOnly dataInicio, decimal? orcamento = null)
    {
        using var contexto = NovoContexto();
        var conta = Conta.CriacaoConta(UsuarioDeTeste.Id, "Nubank", TipoContaEnum.Corrente, saldo, new Notificacao());
        var categoria = Categoria.CriacaoCategoria(UsuarioDeTeste.Id, "Aluguel", TipoCategoriaEnum.Despesa, orcamento, new Notificacao());
        var recorrencia = Recorrencia.CriacaoRecorrencia(conta, categoria, valor, diaDoMes, dataInicio, "Aluguel", new Notificacao());

        contexto.AddRange(conta, categoria, recorrencia);
        await contexto.SaveChangesAsync();

        return recorrencia;
    }

    private async Task<int> Gerar(Guid idRecorrencia, DateOnly hoje, Notificacao notificacao = null)
    {
        using var contexto = NovoContexto();

        return await NovoService(contexto).GerarLancamentosVencidos(idRecorrencia, hoje, notificacao ?? new Notificacao(), CancellationToken.None);
    }

    [Fact]
    public async Task GeraOsMesesAtrasadosEAtualizaOSaldo()
    {
        var recorrencia = await SalvarRecorrencia(10000m, 1000m, 31, new DateOnly(2026, 1, 1));

        var gerados = await Gerar(recorrencia.Id, new DateOnly(2026, 4, 30));

        using var leitura = NovoContexto();
        var datas = await leitura.Lancamentos.Where(l => l.IdRecorrencia == recorrencia.Id).OrderBy(l => l.Data).Select(l => l.Data).ToListAsync();

        Assert.Equal(4, gerados);
        Assert.Equal([new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30)], datas);
        Assert.Equal(6000m, (await leitura.Contas.SingleAsync()).Saldo);
        Assert.Equal(new DateOnly(2026, 4, 30), (await leitura.Recorrencias.SingleAsync()).UltimaDataGerada);
    }

    [Fact]
    public async Task RodarDuasVezesNoMesmoDiaNaoDuplica()
    {
        var recorrencia = await SalvarRecorrencia(10000m, 1000m, 5, new DateOnly(2026, 3, 1));
        var hoje = new DateOnly(2026, 3, 5);

        var primeira = await Gerar(recorrencia.Id, hoje);
        var segunda = await Gerar(recorrencia.Id, hoje);

        using var leitura = NovoContexto();

        Assert.Equal(1, primeira);
        Assert.Equal(0, segunda);
        Assert.Equal(1, await leitura.Lancamentos.CountAsync());
        Assert.Equal(9000m, (await leitura.Contas.SingleAsync()).Saldo);
    }

    [Fact]
    public async Task SemSaldoNaoGeraEGeraNaRodadaSeguinteQuandoOSaldoEntra()
    {
        var recorrencia = await SalvarRecorrencia(500m, 1000m, 5, new DateOnly(2026, 3, 1));
        var notificacao = new Notificacao();

        var semSaldo = await Gerar(recorrencia.Id, new DateOnly(2026, 3, 5), notificacao);

        using (var contexto = NovoContexto())
        {
            (await contexto.Contas.SingleAsync()).Creditar(600m, new Notificacao());
            await contexto.SaveChangesAsync();
        }

        var comSaldo = await Gerar(recorrencia.Id, new DateOnly(2026, 3, 6));

        using var leitura = NovoContexto();

        Assert.Equal(0, semSaldo);
        Assert.Contains("Saldo insuficiente.", notificacao.Notificacoes);
        Assert.Equal(1, comSaldo);
        Assert.Equal(new DateOnly(2026, 3, 5), (await leitura.Lancamentos.SingleAsync()).Data);
        Assert.Equal(100m, (await leitura.Contas.SingleAsync()).Saldo);
    }

    [Fact]
    public async Task FalhaNoMeioParaNoMesQueFalhouSemPularParaOProximo()
    {
        var recorrencia = await SalvarRecorrencia(1500m, 1000m, 5, new DateOnly(2026, 3, 1));

        var gerados = await Gerar(recorrencia.Id, new DateOnly(2026, 5, 5));

        using var leitura = NovoContexto();

        Assert.Equal(1, gerados);
        Assert.Equal(new DateOnly(2026, 3, 5), (await leitura.Lancamentos.SingleAsync()).Data);
        Assert.Equal(new DateOnly(2026, 3, 5), (await leitura.Recorrencias.SingleAsync()).UltimaDataGerada);
    }

    [Fact]
    public async Task RecorrenciaCanceladaNaoGera()
    {
        var recorrencia = await SalvarRecorrencia(10000m, 1000m, 5, new DateOnly(2026, 3, 1));

        using (var contexto = NovoContexto())
        {
            await NovoService(contexto).CancelarRecorrencia(UsuarioDeTeste.Id, recorrencia.Id, new Notificacao(), CancellationToken.None);
        }

        var gerados = await Gerar(recorrencia.Id, new DateOnly(2026, 6, 5));

        using var leitura = NovoContexto();

        Assert.Equal(0, gerados);
        Assert.Equal(0, await leitura.Lancamentos.CountAsync());
        Assert.Empty(await NovoService(leitura).ListarIdsRecorrenciasAtivas(CancellationToken.None));
    }

    [Fact]
    public async Task LancamentoGeradoEApagadoNaoEhGeradoDeNovo()
    {
        var recorrencia = await SalvarRecorrencia(10000m, 1000m, 5, new DateOnly(2026, 3, 1));
        await Gerar(recorrencia.Id, new DateOnly(2026, 3, 5));

        using (var contexto = NovoContexto())
        {
            contexto.Lancamentos.Remove(await contexto.Lancamentos.SingleAsync());
            await contexto.SaveChangesAsync();
        }

        var gerados = await Gerar(recorrencia.Id, new DateOnly(2026, 3, 10));

        Assert.Equal(0, gerados);
    }

    [Fact]
    public async Task OrcamentoEstouradoGeraOLancamentoComAviso()
    {
        var recorrencia = await SalvarRecorrencia(10000m, 1000m, 5, new DateOnly(2026, 3, 1), orcamento: 800m);
        var notificacao = new Notificacao();

        var gerados = await Gerar(recorrencia.Id, new DateOnly(2026, 3, 5), notificacao);

        Assert.Equal(1, gerados);
        Assert.False(notificacao.TemNotificacoes);
        Assert.Contains("O orçamento da categoria Aluguel foi ultrapassado.", notificacao.Avisos);
    }
}
