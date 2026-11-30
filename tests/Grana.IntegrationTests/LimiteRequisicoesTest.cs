using System.Net;
using System.Net.Http.Json;
using IntegrationTests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntegrationTests;

public sealed class LimiteRequisicoesTest(GranaApiFactory factory) : TesteDeIntegracao(factory)
{
    private const string EmailDoUsuario = "usuario.teste@email.com";

    private WebApplicationFactory<Program> FactoryComLimite(int limite = 5, int janelaEmSegundos = 60)
        => Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("LimiteRequisicoes:Login:Limite", limite.ToString());
            b.UseSetting("LimiteRequisicoes:Login:JanelaEmSegundos", janelaEmSegundos.ToString());
            b.UseSetting("LimiteRequisicoes:Registro:Limite", limite.ToString());
            b.UseSetting("LimiteRequisicoes:Registro:JanelaEmSegundos", janelaEmSegundos.ToString());
        });

    private static Task<HttpResponseMessage> TentarLogin(HttpClient cliente, string email, string senha)
        => cliente.PostAsJsonAsync("api/auth/login", new { email, senha });

    [Fact]
    public async Task SextaTentativaDeLoginNoMesmoMinutoRetorna429MesmoComASenhaCerta()
    {
        using var factoryComLimite = FactoryComLimite();
        using var cliente = factoryComLimite.CreateClient();

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await TentarLogin(cliente, EmailDoUsuario, "senhaErrada123")).StatusCode);

        var bloqueada = await TentarLogin(cliente, EmailDoUsuario, SenhaPadrao);
        var json = await LerJson(bloqueada);

        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueada.StatusCode);
        Assert.InRange(bloqueada.Headers.RetryAfter.Delta.Value.TotalSeconds, 1, 60);
        Assert.Equal(429, json.GetProperty("codigo").GetInt32());
        Assert.StartsWith("Muitas tentativas. Tente novamente em ", json.GetProperty("erros")[0].GetString());
    }

    [Fact]
    public async Task EmailComOutraCaixaContaNoMesmoLimite()
    {
        using var factoryComLimite = FactoryComLimite(limite: 2);
        using var cliente = factoryComLimite.CreateClient();

        await TentarLogin(cliente, EmailDoUsuario, "senhaErrada123");
        await TentarLogin(cliente, " USUARIO.Teste@email.com", "senhaErrada123");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await TentarLogin(cliente, EmailDoUsuario, SenhaPadrao)).StatusCode);
    }

    [Fact]
    public async Task OutroEmailDoMesmoIpContinuaLogando()
    {
        using (var clienteB = Factory.CreateClient())
            await Autenticar(clienteB, "usuario.b@email.com");

        using var factoryComLimite = FactoryComLimite();
        using var cliente = factoryComLimite.CreateClient();

        for (var i = 0; i < 6; i++)
            await TentarLogin(cliente, EmailDoUsuario, "senhaErrada123");

        var outroEmail = await TentarLogin(cliente, "usuario.b@email.com", SenhaPadrao);

        Assert.Equal(HttpStatusCode.OK, outroEmail.StatusCode);
    }

    [Fact]
    public async Task SextaTentativaDeRegistroDoMesmoIpRetorna429()
    {
        using var factoryComLimite = FactoryComLimite();
        using var cliente = factoryComLimite.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            var registro = await cliente.PostAsJsonAsync("api/auth/registrar", new { nome = "Pessoa", email = $"pessoa{i}@email.com", senha = SenhaPadrao });

            Assert.Equal(HttpStatusCode.Created, registro.StatusCode);
        }

        var bloqueado = await cliente.PostAsJsonAsync("api/auth/registrar", new { nome = "Pessoa", email = "pessoa5@email.com", senha = SenhaPadrao });

        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueado.StatusCode);
        Assert.NotNull(bloqueado.Headers.RetryAfter);
    }

    [Fact]
    public async Task LoginVoltaAFuncionarDepoisDaJanela()
    {
        using var factoryComLimite = FactoryComLimite(limite: 1, janelaEmSegundos: 1);
        using var cliente = factoryComLimite.CreateClient();

        var primeira = await TentarLogin(cliente, EmailDoUsuario, SenhaPadrao);
        var bloqueada = await TentarLogin(cliente, EmailDoUsuario, SenhaPadrao);

        await Task.Delay(TimeSpan.FromSeconds(2));

        var depoisDaJanela = await TentarLogin(cliente, EmailDoUsuario, SenhaPadrao);

        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueada.StatusCode);
        Assert.Equal(HttpStatusCode.OK, depoisDaJanela.StatusCode);
    }

    [Fact]
    public async Task OutrasRotasNaoTemLimite()
    {
        using var factoryComLimite = FactoryComLimite(limite: 1);
        using var cliente = factoryComLimite.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = Cliente.DefaultRequestHeaders.Authorization;

        for (var i = 0; i < 10; i++)
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("api/contas")).StatusCode);
    }
}
