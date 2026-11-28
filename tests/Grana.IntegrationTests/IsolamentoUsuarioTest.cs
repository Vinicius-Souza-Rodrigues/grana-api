using System.Net;
using System.Net.Http.Json;
using IntegrationTests.Shared;

namespace IntegrationTests;

public sealed class IsolamentoUsuarioTest(GranaApiFactory factory) : TesteDeIntegracao(factory)
{
    private const string EmailUsuarioB = "usuario.b@email.com";

    private async Task<HttpClient> ClienteDoUsuarioB()
    {
        var cliente = Factory.CreateClient();
        await Autenticar(cliente, EmailUsuarioB);

        return cliente;
    }

    private async Task<Guid> CriarLancamento(Guid idConta, Guid idCategoria, decimal valor)
    {
        var resposta = await Cliente.PostAsJsonAsync("api/lancamentos", new { contaId = idConta, categoriaId = idCategoria, valor, data = Hoje, descricao = "Lançamento do A" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        return (await LerDados(resposta)).GetProperty("lancamento").GetProperty("id").GetGuid();
    }

    private async Task<Guid> CriarTransferencia(Guid idOrigem, Guid idDestino, decimal valor)
    {
        var resposta = await Cliente.PostAsJsonAsync("api/transferencias", new { contaOrigemId = idOrigem, contaDestinoId = idDestino, valor, data = Hoje, descricao = "Transferência do A" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        return (await LerDados(resposta)).GetProperty("transferencia").GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task UsuarioAPedindoAContaDoUsuarioBRecebe404()
    {
        var contaDoA = await CriarConta("Nubank", 100m);
        using var clienteB = await ClienteDoUsuarioB();

        var obter = await clienteB.GetAsync($"api/contas/{contaDoA}");
        var renomear = await clienteB.PutAsJsonAsync($"api/contas/{contaDoA}", new { nome = "Conta do B" });
        var extrato = await clienteB.GetAsync($"api/contas/{contaDoA}/extrato");

        Assert.Equal(HttpStatusCode.NotFound, obter.StatusCode);
        Assert.Equal("Conta não encontrada.", (await LerJson(obter)).GetProperty("erros")[0].GetString());
        Assert.Equal(HttpStatusCode.NotFound, renomear.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, extrato.StatusCode);
        Assert.Equal("Nubank", (await LerDados(await Cliente.GetAsync($"api/contas/{contaDoA}"))).GetProperty("nome").GetString());
    }

    [Fact]
    public async Task UsuarioALancandoNaContaDoUsuarioBRecebe404()
    {
        var contaDoA = await CriarConta("Nubank", 100m);
        using var clienteB = await ClienteDoUsuarioB();
        var categoriaDoB = await clienteB.PostAsJsonAsync("api/categorias", new { nome = "Mercado", tipo = "Despesa" });
        var idCategoriaDoB = (await LerDados(categoriaDoB)).GetProperty("id").GetGuid();

        var lancamento = await clienteB.PostAsJsonAsync("api/lancamentos", new { contaId = contaDoA, categoriaId = idCategoriaDoB, valor = 50m, data = Hoje, descricao = "Tentativa" });

        Assert.Equal(HttpStatusCode.NotFound, lancamento.StatusCode);
        Assert.Equal("Conta não encontrada.", (await LerJson(lancamento)).GetProperty("erros")[0].GetString());
        Assert.Equal(100m, await ObterSaldo(contaDoA));
    }

    [Fact]
    public async Task UsuarioATransferindoComContaDoUsuarioBRecebe404()
    {
        var contaDoA = await CriarConta("Nubank", 100m);
        using var clienteB = await ClienteDoUsuarioB();
        var contaDoB = await clienteB.PostAsJsonAsync("api/contas", new { nome = "Inter", tipo = "Corrente", saldoInicial = 100m });
        var idContaDoB = (await LerDados(contaDoB)).GetProperty("id").GetGuid();

        var tirarDoA = await clienteB.PostAsJsonAsync("api/transferencias", new { contaOrigemId = contaDoA, contaDestinoId = idContaDoB, valor = 50m, data = Hoje });
        var mandarParaOA = await clienteB.PostAsJsonAsync("api/transferencias", new { contaOrigemId = idContaDoB, contaDestinoId = contaDoA, valor = 50m, data = Hoje });

        Assert.Equal(HttpStatusCode.NotFound, tirarDoA.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, mandarParaOA.StatusCode);
        Assert.Equal(100m, await ObterSaldo(contaDoA));
    }

    [Fact]
    public async Task RecursosDoUsuarioARetornam404ParaOUsuarioB()
    {
        var nubank = await CriarConta("Nubank", 1000m);
        var inter = await CriarConta("Inter", 0m);
        var mercado = await CriarCategoria("Mercado", "Despesa");
        var lancamento = await CriarLancamento(nubank, mercado, 100m);
        var transferencia = await CriarTransferencia(nubank, inter, 200m);
        using var clienteB = await ClienteDoUsuarioB();

        var rotas = new[]
        {
            $"api/categorias/{mercado}",
            $"api/lancamentos/{lancamento}",
            $"api/transferencias/{transferencia}"
        };

        foreach (var rota in rotas)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await clienteB.GetAsync(rota)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await clienteB.DeleteAsync(rota)).StatusCode);
        }

        foreach (var rota in rotas)
            Assert.Equal(HttpStatusCode.OK, (await Cliente.GetAsync(rota)).StatusCode);
    }

    [Fact]
    public async Task ListagensDoUsuarioBNuncaTrazemDadosDoUsuarioA()
    {
        var nubank = await CriarConta("Nubank", 1000m);
        var inter = await CriarConta("Inter", 0m);
        var mercado = await CriarCategoria("Mercado", "Despesa");
        await Cliente.PutAsJsonAsync($"api/categorias/{mercado}", new { nome = "Mercado", orcamentoMensal = 500m });
        await CriarLancamento(nubank, mercado, 100m);
        await CriarTransferencia(nubank, inter, 200m);
        using var clienteB = await ClienteDoUsuarioB();

        var contas = await LerDados(await clienteB.GetAsync("api/contas?incluirInativas=true"));
        var categorias = await LerDados(await clienteB.GetAsync("api/categorias"));
        var lancamentos = await LerDados(await clienteB.GetAsync("api/lancamentos"));
        var transferencias = await LerDados(await clienteB.GetAsync("api/transferencias"));
        var orcamentos = await LerDados(await clienteB.GetAsync($"api/orcamentos?ano={Hoje.Year}&mes={Hoje.Month}"));
        var resumo = await LerDados(await clienteB.GetAsync($"api/resumo?ano={Hoje.Year}&mes={Hoje.Month}"));

        Assert.Equal(0, contas.GetArrayLength());
        Assert.Equal(0, categorias.GetArrayLength());
        Assert.Equal(0, lancamentos.GetProperty("itens").GetArrayLength());
        Assert.Equal(0, lancamentos.GetProperty("totalItens").GetInt32());
        Assert.Equal(0, transferencias.GetArrayLength());
        Assert.Equal(0, orcamentos.GetProperty("categorias").GetArrayLength());
        Assert.Equal(0m, resumo.GetProperty("totalDespesas").GetDecimal());
        Assert.Equal(0m, resumo.GetProperty("saldoAtualContas").GetDecimal());

        Assert.Equal(2, (await LerDados(await Cliente.GetAsync("api/contas"))).GetArrayLength());
        Assert.Equal(100m, (await LerDados(await Cliente.GetAsync($"api/resumo?ano={Hoje.Year}&mes={Hoje.Month}"))).GetProperty("totalDespesas").GetDecimal());
    }

    [Fact]
    public async Task UsuarioBPodeCriarContaECategoriaComOMesmoNomeDoUsuarioA()
    {
        await CriarConta("Nubank", 100m);
        await CriarCategoria("Mercado", "Despesa");
        using var clienteB = await ClienteDoUsuarioB();

        var conta = await clienteB.PostAsJsonAsync("api/contas", new { nome = "Nubank", tipo = "Corrente", saldoInicial = 0m });
        var categoria = await clienteB.PostAsJsonAsync("api/categorias", new { nome = "Mercado", tipo = "Despesa" });
        var contaRepetida = await clienteB.PostAsJsonAsync("api/contas", new { nome = "nubank", tipo = "Corrente", saldoInicial = 0m });

        Assert.Equal(HttpStatusCode.Created, conta.StatusCode);
        Assert.Equal(HttpStatusCode.Created, categoria.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, contaRepetida.StatusCode);
    }
}
