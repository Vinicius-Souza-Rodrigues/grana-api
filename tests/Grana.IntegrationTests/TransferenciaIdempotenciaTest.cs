using System.Net;
using System.Net.Http.Json;
using IntegrationTests.Shared;

namespace IntegrationTests;

public sealed class TransferenciaIdempotenciaTest(GranaApiFactory factory) : TesteDeIntegracao(factory)
{
    private Task<HttpResponseMessage> Transferir(Guid origem, Guid destino, decimal valor, string chaveIdempotencia)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Post, "api/transferencias")
        {
            Content = JsonContent.Create(new { contaOrigemId = origem, contaDestinoId = destino, valor, data = Hoje, descricao = "Reserva" })
        };

        if (chaveIdempotencia is not null)
            requisicao.Headers.Add("Idempotency-Key", chaveIdempotencia);

        return Cliente.SendAsync(requisicao);
    }

    private static async Task<Guid> LerIdTransferencia(HttpResponseMessage resposta)
        => (await LerDados(resposta)).GetProperty("transferencia").GetProperty("id").GetGuid();

    [Fact]
    public async Task RepetirComAMesmaChaveDevolveAMesmaTransferenciaETransfereUmaVezSo()
    {
        var origem = await CriarConta("Nubank", 1000m);
        var destino = await CriarConta("Inter", 0m);

        var primeira = await Transferir(origem, destino, 300m, "clique-duplo");
        var repetida = await Transferir(origem, destino, 300m, "clique-duplo");

        var transferencias = await LerDados(await Cliente.GetAsync("api/transferencias"));

        Assert.Equal(HttpStatusCode.Created, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.Created, repetida.StatusCode);
        Assert.Equal(await LerIdTransferencia(primeira), await LerIdTransferencia(repetida));
        Assert.Equal(700m, await ObterSaldo(origem));
        Assert.Equal(300m, await ObterSaldo(destino));
        Assert.Equal(1, transferencias.GetArrayLength());
    }

    [Fact]
    public async Task MesmaChaveComOutroValorRetorna422()
    {
        var origem = await CriarConta("Nubank", 1000m);
        var destino = await CriarConta("Inter", 0m);
        await Transferir(origem, destino, 300m, "clique-duplo");

        var resposta = await Transferir(origem, destino, 50m, "clique-duplo");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
        Assert.Equal("Essa Idempotency-Key já foi usada com outros dados.", (await LerJson(resposta)).GetProperty("erros")[0].GetString());
        Assert.Equal(700m, await ObterSaldo(origem));
    }

    [Fact]
    public async Task SemChaveDuasRequisicoesIguaisCriamDuasTransferencias()
    {
        var origem = await CriarConta("Nubank", 1000m);
        var destino = await CriarConta("Inter", 0m);

        await Transferir(origem, destino, 300m, null);
        await Transferir(origem, destino, 300m, null);

        Assert.Equal(400m, await ObterSaldo(origem));
    }

    [Fact]
    public async Task DoisPostAoMesmoTempoComAMesmaChaveCriamUmaTransferenciaSo()
    {
        var origem = await CriarConta("Nubank", 1000m);
        var destino = await CriarConta("Inter", 0m);

        var respostas = await Task.WhenAll(Transferir(origem, destino, 300m, "clique-duplo"), Transferir(origem, destino, 300m, "clique-duplo"));

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));

        var transferencias = await LerDados(await Cliente.GetAsync("api/transferencias"));
        var ids = new List<Guid>();

        foreach (var resposta in respostas)
            ids.Add(await LerIdTransferencia(resposta));

        Assert.Single(ids.Distinct());
        Assert.Equal(1, transferencias.GetArrayLength());
        Assert.Equal(700m, await ObterSaldo(origem));
        Assert.Equal(300m, await ObterSaldo(destino));
    }
}
