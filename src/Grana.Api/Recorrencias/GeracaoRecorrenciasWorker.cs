using Application.Interfaces;
using Grana.Domain.Notificacoes;

namespace Grana.Api.Recorrencias;

public sealed class GeracaoRecorrenciasWorker(IServiceScopeFactory fabricaEscopo, TimeProvider relogio, IConfiguration configuracao, ILogger<GeracaoRecorrenciasWorker> logger) : BackgroundService
{
    public const int IntervaloPadraoEmMinutos = 60;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalo = TimeSpan.FromMinutes(configuracao.GetValue("Recorrencias:IntervaloEmMinutos", IntervaloPadraoEmMinutos));

        using var temporizador = new PeriodicTimer(intervalo, relogio);

        try
        {
            do
            {
                await ExecutarRodada(DateOnly.FromDateTime(relogio.GetUtcNow().UtcDateTime), stoppingToken);
            }
            while (await temporizador.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    public async Task ExecutarRodada(DateOnly hoje, CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> idsRecorrencias;

        using (var escopo = fabricaEscopo.CreateScope())
            idsRecorrencias = await escopo.ServiceProvider.GetRequiredService<IRecorrenciaService>().ListarIdsRecorrenciasAtivas(cancellationToken);

        foreach (var idRecorrencia in idsRecorrencias)
            await GerarDaRecorrencia(idRecorrencia, hoje, cancellationToken);
    }

    private async Task GerarDaRecorrencia(Guid idRecorrencia, DateOnly hoje, CancellationToken cancellationToken)
    {
        using var escopo = fabricaEscopo.CreateScope();
        var notificacao = new Notificacao();

        try
        {
            var gerados = await escopo.ServiceProvider.GetRequiredService<IRecorrenciaService>().GerarLancamentosVencidos(idRecorrencia, hoje, notificacao, cancellationToken);

            if (gerados > 0)
                logger.LogInformation("Recorrência {IdRecorrencia}: {Gerados} lançamento(s) gerado(s).", idRecorrencia, gerados);

            if (notificacao.TemNotificacoes)
                logger.LogWarning("Recorrência {IdRecorrencia} não gerou o lançamento e tenta de novo na próxima rodada: {Erros}", idRecorrencia, string.Join(" ", notificacao.Notificacoes));

            if (notificacao.TemAvisos)
                logger.LogInformation("Recorrência {IdRecorrencia}: {Avisos}", idRecorrencia, string.Join(" ", notificacao.Avisos));
        }
        catch (Exception excecao) when (excecao is not OperationCanceledException)
        {
            logger.LogError(excecao, "Erro ao gerar os lançamentos da recorrência {IdRecorrencia}.", idRecorrencia);
        }
    }
}
