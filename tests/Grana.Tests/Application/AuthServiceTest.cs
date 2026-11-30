using Application.Dtos;
using Application.Services;
using Domain.Models;
using Grana.Domain.Notificacoes;
using Infraestructure.Data;
using Infraestructure.Repositories;
using Infraestructure.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tests.Shared;

namespace Tests.Application;

public sealed class AuthServiceTest
{
    private const string Email = "maria@email.com";
    private const string Senha = "senhaForte123";

    private readonly string _nomeBanco = Guid.NewGuid().ToString();
    private readonly RelogioAjustavel _relogio = new(new DateTimeOffset(2026, 11, 20, 14, 32, 10, TimeSpan.Zero));
    private readonly HashSenha _hashSenha = new();
    private readonly GeradorToken _geradorToken;

    public AuthServiceTest()
    {
        var configuracaoJwt = new ConfiguracaoJwt { Chave = "chave-de-teste-com-mais-de-32-caracteres", Emissor = "grana-api", Audiencia = "grana-api" };
        _geradorToken = new GeradorToken(Options.Create(configuracaoJwt), _relogio);
    }

    private GranaDbContext NovoContexto() => BancoEmMemoria.CriarContexto(_nomeBanco);

    private AuthService NovoService(GranaDbContext contexto)
        => new(new UsuarioRepository(contexto), new RefreshTokenRepository(contexto), _hashSenha, _geradorToken, new UnitOfWork(contexto), _relogio);

    private async Task<TokenAcesso> RegistrarELogar()
    {
        using (var contexto = NovoContexto())
            await NovoService(contexto).Registrar(new UsuarioRegistrarDto("Maria Silva", Email, Senha), new Notificacao(), CancellationToken.None);

        using (var contexto = NovoContexto())
            return await NovoService(contexto).Login(new UsuarioLoginDto(Email, Senha), new Notificacao(), CancellationToken.None);
    }

    private async Task<TokenAcesso> Refresh(string refreshToken, Notificacao notificacao = null)
    {
        using var contexto = NovoContexto();

        return await NovoService(contexto).Refresh(new RefreshTokenDto(refreshToken), notificacao ?? new Notificacao(), CancellationToken.None);
    }

    private async Task Logout(string refreshToken, Notificacao notificacao = null)
    {
        using var contexto = NovoContexto();

        await NovoService(contexto).Logout(new RefreshTokenDto(refreshToken), notificacao ?? new Notificacao(), CancellationToken.None);
    }

    [Fact]
    public async Task LoginGuardaSoOHashDoRefreshToken()
    {
        var token = await RegistrarELogar();

        using var leitura = NovoContexto();
        var guardado = await leitura.RefreshTokens.SingleAsync();

        Assert.NotEqual(token.RefreshToken, guardado.TokenHash);
        Assert.Equal(_geradorToken.CalcularHashRefreshToken(token.RefreshToken), guardado.TokenHash);
        Assert.Equal(guardado.ExpiraEm, token.RefreshTokenExpiraEm);
        Assert.Equal(_relogio.GetUtcNow().UtcDateTime.AddDays(7), token.RefreshTokenExpiraEm);
    }

    [Fact]
    public async Task RefreshTrocaPorUmParNovoERevogaOUsado()
    {
        var login = await RegistrarELogar();

        _relogio.Avancar(TimeSpan.FromMinutes(20));
        var renovado = await Refresh(login.RefreshToken);

        using var leitura = NovoContexto();
        var tokens = await leitura.RefreshTokens.ToListAsync();
        var usado = tokens.Single(t => t.TokenHash == _geradorToken.CalcularHashRefreshToken(login.RefreshToken));
        var novo = tokens.Single(t => t.TokenHash == _geradorToken.CalcularHashRefreshToken(renovado.RefreshToken));

        Assert.NotEqual(login.RefreshToken, renovado.RefreshToken);
        Assert.Equal(_relogio.GetUtcNow().UtcDateTime.AddMinutes(15), renovado.ExpiraEm);
        Assert.Equal(_relogio.GetUtcNow().UtcDateTime, usado.RevogadoEm);
        Assert.False(novo.EstaRevogado);
    }

    [Fact]
    public async Task ReusoDoRefreshTokenRevogaTodosOsDoUsuario()
    {
        var login = await RegistrarELogar();
        var outroAparelho = await RegistrarELogarDeNovo();
        var renovado = await Refresh(login.RefreshToken);
        var notificacao = new Notificacao();

        var reuso = await Refresh(login.RefreshToken, notificacao);

        using var leitura = NovoContexto();

        Assert.Null(reuso);
        Assert.Equal("Refresh token inválido ou expirado.", Assert.Single(notificacao.Notificacoes));
        Assert.All(await leitura.RefreshTokens.ToListAsync(), t => Assert.True(t.EstaRevogado));
        Assert.Null(await Refresh(renovado.RefreshToken));
        Assert.Null(await Refresh(outroAparelho.RefreshToken));
    }

    [Fact]
    public async Task RefreshTokenExpiradoNaoRenova()
    {
        var login = await RegistrarELogar();
        var notificacao = new Notificacao();

        _relogio.Avancar(TimeSpan.FromDays(7));
        var renovado = await Refresh(login.RefreshToken, notificacao);

        Assert.Null(renovado);
        Assert.Equal("Refresh token inválido ou expirado.", Assert.Single(notificacao.Notificacoes));
    }

    [Fact]
    public async Task RefreshTokenNoUltimoSegundoAindaRenova()
    {
        var login = await RegistrarELogar();

        _relogio.Avancar(TimeSpan.FromDays(7).Subtract(TimeSpan.FromSeconds(1)));

        Assert.NotNull(await Refresh(login.RefreshToken));
    }

    [Fact]
    public async Task LogoutRevogaORefreshToken()
    {
        var login = await RegistrarELogar();
        var notificacao = new Notificacao();

        await Logout(login.RefreshToken, notificacao);

        using var leitura = NovoContexto();

        Assert.False(notificacao.TemNotificacoes);
        Assert.True((await leitura.RefreshTokens.SingleAsync()).EstaRevogado);
        Assert.Null(await Refresh(login.RefreshToken));
    }

    [Fact]
    public async Task LogoutDeTokenDesconhecidoNaoFazNada()
    {
        var notificacao = new Notificacao();

        await Logout("token-que-nao-existe", notificacao);

        Assert.False(notificacao.TemNotificacoes);
    }

    [Fact]
    public async Task LogoutDeTokenJaUsadoNaoRevogaOsOutros()
    {
        var login = await RegistrarELogar();
        var renovado = await Refresh(login.RefreshToken);

        await Logout(login.RefreshToken);

        Assert.NotNull(await Refresh(renovado.RefreshToken));
    }

    [Fact]
    public async Task LoginComSenhaErradaNaoGuardaRefreshToken()
    {
        await RegistrarELogar();
        var notificacao = new Notificacao();

        using (var contexto = NovoContexto())
            await NovoService(contexto).Login(new UsuarioLoginDto(Email, "senhaErrada123"), notificacao, CancellationToken.None);

        using var leitura = NovoContexto();

        Assert.True(notificacao.TemNotificacoes);
        Assert.Equal(1, await leitura.RefreshTokens.CountAsync());
    }

    private async Task<TokenAcesso> RegistrarELogarDeNovo()
    {
        using var contexto = NovoContexto();

        return await NovoService(contexto).Login(new UsuarioLoginDto(Email, Senha), new Notificacao(), CancellationToken.None);
    }
}
