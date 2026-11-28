using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Domain.Models;
using Grana.Domain.Notificacoes;
using Infraestructure.Seguranca;
using IntegrationTests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace IntegrationTests;

public sealed class UsuarioMeTest(GranaApiFactory factory) : TesteDeIntegracao(factory)
{
    private const string Rota = "api/usuarios/me";

    [Fact]
    public async Task TokenValidoGera200ComOsPropriosDados()
    {
        using var clienteMaria = Factory.CreateClient();
        var registro = await clienteMaria.PostAsJsonAsync("api/auth/registrar", new { nome = "Maria Silva", email = "maria@email.com", senha = SenhaPadrao });
        var dadosRegistro = await LerDados(registro);
        var token = await Logar(clienteMaria, "MARIA@email.com", SenhaPadrao);
        clienteMaria.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resposta = await clienteMaria.GetAsync(Rota);
        var dados = await LerDados(resposta);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(dadosRegistro.GetProperty("id").GetGuid(), dados.GetProperty("id").GetGuid());
        Assert.Equal("Maria Silva", dados.GetProperty("nome").GetString());
        Assert.Equal("maria@email.com", dados.GetProperty("email").GetString());
        Assert.Equal(dadosRegistro.GetProperty("criadoEm").GetDateTime(), dados.GetProperty("criadoEm").GetDateTime(), TimeSpan.FromMilliseconds(1));
        Assert.False(dados.TryGetProperty("senhaHash", out _));
    }

    [Fact]
    public async Task CadaUsuarioRecebeSoOsSeusDados()
    {
        using var clienteJoao = Factory.CreateClient();
        await Autenticar(clienteJoao, "joao@email.com");

        var respostaPadrao = await Cliente.GetAsync(Rota);
        var respostaJoao = await clienteJoao.GetAsync(Rota);

        Assert.Equal("usuario.teste@email.com", (await LerDados(respostaPadrao)).GetProperty("email").GetString());
        Assert.Equal("joao@email.com", (await LerDados(respostaJoao)).GetProperty("email").GetString());
    }

    [Fact]
    public async Task SemTokenGera401()
    {
        using var cliente = Factory.CreateClient();

        var resposta = await cliente.GetAsync(Rota);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("Token ausente, inválido ou expirado.", (await LerJson(resposta)).GetProperty("erros")[0].GetString());
    }

    [Fact]
    public async Task TokenDeUsuarioQueNaoExisteGera404()
    {
        var configuracaoJwt = Factory.Services.GetRequiredService<IOptions<ConfiguracaoJwt>>();
        var usuarioForaDoBanco = Usuario.CriacaoUsuario("Maria Silva", "maria@email.com", SenhaPadrao, s => s, new Notificacao());
        var token = new GeradorToken(configuracaoJwt, TimeProvider.System).Gerar(usuarioForaDoBanco);

        using var cliente = Factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        var resposta = await cliente.GetAsync(Rota);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("Usuário não encontrado.", (await LerJson(resposta)).GetProperty("erros")[0].GetString());
    }
}
