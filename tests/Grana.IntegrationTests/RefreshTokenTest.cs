using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Dtos;
using Application.Interfaces;
using Grana.Domain.Notificacoes;
using Infraestructure.Data;
using IntegrationTests.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace IntegrationTests;

public sealed class RefreshTokenTest(GranaApiFactory factory) : TesteDeIntegracao(factory)
{
    private const string Email = "usuario.teste@email.com";

    private async Task<(string Token, string RefreshToken)> Logar()
    {
        var dados = await LerDados(await Cliente.PostAsJsonAsync("api/auth/login", new { email = Email, senha = SenhaPadrao }));

        return (dados.GetProperty("token").GetString(), dados.GetProperty("refreshToken").GetString());
    }

    private Task<HttpResponseMessage> Renovar(string refreshToken)
        => Cliente.PostAsJsonAsync("api/auth/refresh", new { refreshToken });

    [Fact]
    public async Task LoginDevolveJwtDeQuinzeMinutosERefreshTokenDeSeteDias()
    {
        var dados = await LerDados(await Cliente.PostAsJsonAsync("api/auth/login", new { email = Email, senha = SenhaPadrao }));
        var jwt = new JsonWebToken(dados.GetProperty("token").GetString());
        var refreshTokenExpiraEm = dados.GetProperty("refreshTokenExpiraEm").GetDateTime();

        Assert.Equal(TimeSpan.FromMinutes(15), jwt.ValidTo - jwt.IssuedAt);
        Assert.False(string.IsNullOrWhiteSpace(dados.GetProperty("refreshToken").GetString()));
        Assert.InRange(refreshTokenExpiraEm, DateTime.UtcNow.AddDays(7).AddMinutes(-1), DateTime.UtcNow.AddDays(7).AddMinutes(1));
    }

    [Fact]
    public async Task RefreshDevolveUmParNovoEOJwtNovoAcessaAsRotasProtegidas()
    {
        var (_, refreshToken) = await Logar();

        var resposta = await Renovar(refreshToken);
        var dados = await LerDados(resposta);

        using var cliente = Factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", dados.GetProperty("token").GetString());
        var me = await LerDados(await cliente.GetAsync("api/usuarios/me"));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.NotEqual(refreshToken, dados.GetProperty("refreshToken").GetString());
        Assert.Equal(Email, me.GetProperty("email").GetString());
    }

    [Fact]
    public async Task ReusoRetorna401ERevogaTambemORefreshTokenNovo()
    {
        var (_, refreshToken) = await Logar();
        var novo = (await LerDados(await Renovar(refreshToken))).GetProperty("refreshToken").GetString();

        var reuso = await Renovar(refreshToken);
        var depoisDoReuso = await Renovar(novo);

        Assert.Equal(HttpStatusCode.Unauthorized, reuso.StatusCode);
        Assert.Equal("Refresh token inválido ou expirado.", (await LerJson(reuso)).GetProperty("erros")[0].GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, depoisDoReuso.StatusCode);
    }

    [Fact]
    public async Task RefreshTokenExpiradoRetorna401()
    {
        var (_, refreshToken) = await Logar();

        using (var escopo = Factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<GranaDbContext>();
            await contexto.RefreshTokens.ExecuteUpdateAsync(s => s.SetProperty(r => r.ExpiraEm, DateTime.UtcNow.AddSeconds(-1)));
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await Renovar(refreshToken)).StatusCode);
    }

    [Fact]
    public async Task DepoisDoLogoutORefreshTokenRetorna401()
    {
        var (_, refreshToken) = await Logar();

        var logout = await Cliente.PostAsJsonAsync("api/auth/logout", new { refreshToken });
        var refresh = await Renovar(refreshToken);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task RefreshELogoutNaoExigemOJwt()
    {
        var (_, refreshToken) = await Logar();

        using var semJwt = Factory.CreateClient();
        var refresh = await semJwt.PostAsJsonAsync("api/auth/refresh", new { refreshToken });
        var novo = (await LerDados(refresh)).GetProperty("refreshToken").GetString();
        var logout = await semJwt.PostAsJsonAsync("api/auth/logout", new { refreshToken = novo });

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
    }

    [Fact]
    public async Task BancoGuardaSoOHashDoRefreshToken()
    {
        var (_, refreshToken) = await Logar();

        using var escopo = Factory.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<GranaDbContext>();
        var geradorToken = escopo.ServiceProvider.GetRequiredService<IGeradorToken>();
        var hashes = await contexto.RefreshTokens.Select(r => r.TokenHash).ToListAsync();

        Assert.DoesNotContain(refreshToken, hashes);
        Assert.Contains(geradorToken.CalcularHashRefreshToken(refreshToken), hashes);
    }

    [Fact]
    public async Task DoisRefreshAoMesmoTempoComOMesmoTokenSoUmVence()
    {
        var (_, refreshToken) = await Logar();

        async Task<bool> RenovarEmOutroEscopo()
        {
            using var escopo = Factory.Services.CreateScope();
            var authService = escopo.ServiceProvider.GetRequiredService<IAuthService>();

            return await authService.Refresh(new RefreshTokenDto(refreshToken), new Notificacao(), CancellationToken.None) is not null;
        }

        var resultados = await Task.WhenAll(RenovarEmOutroEscopo(), RenovarEmOutroEscopo());

        Assert.Equal(1, resultados.Count(r => r));
    }
}
