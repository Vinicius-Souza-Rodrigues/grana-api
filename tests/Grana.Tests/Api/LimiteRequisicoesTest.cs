using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Grana.Api.LimiteRequisicoes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

namespace Tests.Api;

public sealed class LimiteRequisicoesTest
{
    private static DefaultHttpContext NovoContexto(string politica, string corpo)
    {
        var contexto = new DefaultHttpContext();
        contexto.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(new EnableRateLimitingAttribute(politica)), politica));
        contexto.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(corpo));

        return contexto;
    }

    private static async Task<string> LerCorpo(HttpRequest requisicao)
    {
        using var leitor = new StreamReader(requisicao.Body, leaveOpen: true);

        return await leitor.ReadToEndAsync();
    }

    [Fact]
    public async Task GuardaOEmailNormalizadoDoLoginEDeixaOCorpoParaOController()
    {
        var corpo = "{\"email\":\"  Maria@Email.com \",\"senha\":\"senhaForte123\"}";
        var contexto = NovoContexto(LimiteRequisicoesExtensions.PoliticaLogin, corpo);

        await LimiteRequisicoesExtensions.GuardarEmailDoLogin(contexto);

        Assert.Equal("maria@email.com", contexto.Items[LimiteRequisicoesExtensions.ChaveEmail]);
        Assert.Equal(0, contexto.Request.Body.Position);
        Assert.Equal(corpo, await LerCorpo(contexto.Request));
    }

    [Fact]
    public async Task AceitaAPropriedadeEmailComOutraCaixa()
    {
        var contexto = NovoContexto(LimiteRequisicoesExtensions.PoliticaLogin, "{\"Email\":\"maria@email.com\"}");

        await LimiteRequisicoesExtensions.GuardarEmailDoLogin(contexto);

        Assert.Equal("maria@email.com", contexto.Items[LimiteRequisicoesExtensions.ChaveEmail]);
    }

    [Theory]
    [InlineData("isso não é json")]
    [InlineData("[\"maria@email.com\"]")]
    [InlineData("{\"email\":10}")]
    [InlineData("")]
    public async Task CorpoSemEmailNaoGuardaNadaEVoltaOCorpoAoInicio(string corpo)
    {
        var contexto = NovoContexto(LimiteRequisicoesExtensions.PoliticaLogin, corpo);

        await LimiteRequisicoesExtensions.GuardarEmailDoLogin(contexto);

        Assert.False(contexto.Items.ContainsKey(LimiteRequisicoesExtensions.ChaveEmail));
        Assert.Equal(0, contexto.Request.Body.Position);
        Assert.Equal(corpo, await LerCorpo(contexto.Request));
    }

    [Fact]
    public async Task OutrasRotasNaoTemOCorpoLido()
    {
        var contexto = NovoContexto(LimiteRequisicoesExtensions.PoliticaRegistro, "{\"email\":\"maria@email.com\"}");
        var corpoOriginal = contexto.Request.Body;

        await LimiteRequisicoesExtensions.GuardarEmailDoLogin(contexto);

        Assert.False(contexto.Items.ContainsKey(LimiteRequisicoesExtensions.ChaveEmail));
        Assert.Same(corpoOriginal, contexto.Request.Body);
    }

    [Fact]
    public void ChaveDoLoginJuntaIpEEmail()
    {
        var contexto = new DefaultHttpContext();
        contexto.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.1");
        contexto.Items[LimiteRequisicoesExtensions.ChaveEmail] = "maria@email.com";

        Assert.Equal("10.0.0.1|maria@email.com", LimiteRequisicoesExtensions.ChaveLogin(contexto));
        Assert.Equal("10.0.0.1", LimiteRequisicoesExtensions.ObterIp(contexto));
    }

    [Fact]
    public void SemIpESemEmailAChaveContinuaValida()
    {
        Assert.Equal("sem-ip|", LimiteRequisicoesExtensions.ChaveLogin(new DefaultHttpContext()));
    }

    [Fact]
    public async Task LimiteExcedidoResponde429NoFormatoDaApiComRetryAfter()
    {
        using var limitador = new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions { PermitLimit = 1, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
        using var permitida = limitador.AttemptAcquire();
        using var negada = limitador.AttemptAcquire();
        var contexto = new DefaultHttpContext();
        contexto.Response.Body = new MemoryStream();

        await LimiteRequisicoesExtensions.ResponderLimiteExcedido(new OnRejectedContext { HttpContext = contexto, Lease = negada }, CancellationToken.None);

        contexto.Response.Body.Position = 0;
        var json = (await JsonDocument.ParseAsync(contexto.Response.Body)).RootElement;
        var segundos = int.Parse(contexto.Response.Headers.RetryAfter.ToString());

        Assert.False(negada.IsAcquired);
        Assert.Equal(429, contexto.Response.StatusCode);
        Assert.InRange(segundos, 1, 60);
        Assert.Equal(429, json.GetProperty("codigo").GetInt32());
        Assert.Equal("Não foi possível concluir a operação.", json.GetProperty("mensagem").GetString());
        Assert.Equal($"Muitas tentativas. Tente novamente em {segundos} segundos.", json.GetProperty("erros")[0].GetString());
    }
}
