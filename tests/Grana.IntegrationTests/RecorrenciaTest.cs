using System.Net;
using System.Net.Http.Json;
using Domain.Models;
using Grana.Api.Recorrencias;
using Grana.Domain.Notificacoes;
using Infraestructure.Data;
using IntegrationTests.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace IntegrationTests;

public sealed class RecorrenciaTest(GranaApiFactory factory) : TesteDeIntegracao(factory)
{
    private static readonly DateOnly InicioHaDoisMeses = new DateOnly(Hoje.Year, Hoje.Month, 1).AddMonths(-2);

    private GeracaoRecorrenciasWorker Worker => Factory.Services.GetRequiredService<GeracaoRecorrenciasWorker>();

    private static async Task<Guid> CriarRecorrencia(HttpClient cliente, Guid idConta, Guid idCategoria, decimal valor)
    {
        var resposta = await cliente.PostAsJsonAsync("api/recorrencias", new { contaId = idConta, categoriaId = idCategoria, valor, diaDoMes = 1, dataInicio = InicioHaDoisMeses, descricao = "Aluguel" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        return (await LerDados(resposta)).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task CriarListarECancelarPelaApi()
    {
        var conta = await CriarConta("Nubank", 1000m);
        var categoria = await CriarCategoria("Aluguel", "Despesa");

        var id = await CriarRecorrencia(Cliente, conta, categoria, 100m);
        var lista = await LerDados(await Cliente.GetAsync("api/recorrencias"));
        var cancelar = await Cliente.DeleteAsync($"api/recorrencias/{id}");
        var cancelarDeNovo = await Cliente.DeleteAsync($"api/recorrencias/{id}");
        var depois = await LerDados(await Cliente.GetAsync("api/recorrencias"));

        Assert.Equal(1, lista.GetArrayLength());
        Assert.Equal(id, lista[0].GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.NoContent, cancelar.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, cancelarDeNovo.StatusCode);
        Assert.False(depois[0].GetProperty("ativa").GetBoolean());
        Assert.Equal(1000m, await ObterSaldo(conta));
    }

    [Fact]
    public async Task RodadaGeraOsMesesAtrasadosERodarDeNovoNaoDuplica()
    {
        var conta = await CriarConta("Nubank", 1000m);
        var categoria = await CriarCategoria("Aluguel", "Despesa");
        await CriarRecorrencia(Cliente, conta, categoria, 100m);

        await Worker.ExecutarRodada(Hoje, CancellationToken.None);
        await Worker.ExecutarRodada(Hoje, CancellationToken.None);

        var lancamentos = await LerDados(await Cliente.GetAsync($"api/lancamentos?contaId={conta}"));
        var recorrencia = (await LerDados(await Cliente.GetAsync("api/recorrencias")))[0];

        Assert.Equal(3, lancamentos.GetProperty("totalItens").GetInt32());
        Assert.Equal(700m, await ObterSaldo(conta));
        Assert.Equal(new DateOnly(Hoje.Year, Hoje.Month, 1), DateOnly.Parse(recorrencia.GetProperty("ultimaDataGerada").GetString()));
    }

    [Fact]
    public async Task RodadaGeraParaCadaUsuarioNaContaDele()
    {
        var contaDoA = await CriarConta("Nubank", 1000m);
        var categoriaDoA = await CriarCategoria("Aluguel", "Despesa");
        await CriarRecorrencia(Cliente, contaDoA, categoriaDoA, 100m);

        using var clienteB = Factory.CreateClient();
        await Autenticar(clienteB, "usuario.b@email.com");
        var contaDoB = (await LerDados(await clienteB.PostAsJsonAsync("api/contas", new { nome = "Nubank", tipo = "Corrente", saldoInicial = 500m }))).GetProperty("id").GetGuid();
        var categoriaDoB = (await LerDados(await clienteB.PostAsJsonAsync("api/categorias", new { nome = "Aluguel", tipo = "Despesa" }))).GetProperty("id").GetGuid();
        await CriarRecorrencia(clienteB, contaDoB, categoriaDoB, 50m);

        await Worker.ExecutarRodada(Hoje, CancellationToken.None);

        Assert.Equal(700m, await ObterSaldo(contaDoA));
        Assert.Equal(350m, (await LerDados(await clienteB.GetAsync($"api/contas/{contaDoB}"))).GetProperty("saldo").GetDecimal());
        Assert.Equal(3, (await LerDados(await Cliente.GetAsync("api/lancamentos"))).GetProperty("totalItens").GetInt32());
        Assert.Equal(3, (await LerDados(await clienteB.GetAsync("api/lancamentos"))).GetProperty("totalItens").GetInt32());
    }

    [Fact]
    public async Task SemSaldoNaoGeraEGeraNaRodadaSeguinteQuandoOSaldoEntra()
    {
        var conta = await CriarConta("Nubank", 50m);
        var categoria = await CriarCategoria("Aluguel", "Despesa");
        var receita = await CriarCategoria("Salário", "Receita");
        await CriarRecorrencia(Cliente, conta, categoria, 100m);

        await Worker.ExecutarRodada(Hoje, CancellationToken.None);
        var semSaldo = (await LerDados(await Cliente.GetAsync($"api/lancamentos?contaId={conta}"))).GetProperty("totalItens").GetInt32();

        await Cliente.PostAsJsonAsync("api/lancamentos", new { contaId = conta, categoriaId = receita, valor = 1000m, data = Hoje, descricao = "Salário" });
        await Worker.ExecutarRodada(Hoje, CancellationToken.None);

        Assert.Equal(0, semSaldo);
        Assert.Equal(750m, await ObterSaldo(conta));
    }

    [Fact]
    public async Task BancoNaoAceitaDoisLancamentosDaMesmaRecorrenciaNaMesmaData()
    {
        var conta = await CriarConta("Nubank", 1000m);
        var categoria = await CriarCategoria("Aluguel", "Despesa");
        var id = await CriarRecorrencia(Cliente, conta, categoria, 100m);
        await Worker.ExecutarRodada(Hoje, CancellationToken.None);

        using var escopo = Factory.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<GranaDbContext>();
        var recorrencia = await contexto.Recorrencias.Include(r => r.Conta).Include(r => r.Categoria).SingleAsync(r => r.Id == id);
        contexto.Lancamentos.Add(Lancamento.CriacaoLancamentoRecorrente(recorrencia, InicioHaDoisMeses, new Notificacao()));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task CategoriaUsadaEmRecorrenciaNaoPodeSerExcluida()
    {
        var conta = await CriarConta("Nubank", 1000m);
        var categoria = await CriarCategoria("Aluguel", "Despesa");
        await CriarRecorrencia(Cliente, conta, categoria, 100m);

        var resposta = await Cliente.DeleteAsync($"api/categorias/{categoria}");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("Não é possível excluir uma categoria usada em recorrências.", (await LerJson(resposta)).GetProperty("erros")[0].GetString());
    }

    [Fact]
    public void WorkerNaoRodaSozinhoNosTestes()
    {
        var servicos = Factory.Services.GetServices<IHostedService>();

        Assert.DoesNotContain(servicos, s => s is GeracaoRecorrenciasWorker);
    }
}
