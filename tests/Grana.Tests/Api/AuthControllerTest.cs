using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Controllers;
using Application.Dtos;
using Application.Services;
using Infraestructure.Data;
using Infraestructure.Repositories;
using Infraestructure.Seguranca;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tests.Shared;

namespace Tests.Api;

public sealed class AuthControllerTest
{
    private static readonly JsonSerializerOptions _opcoesJson = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly GranaDbContext _contexto = BancoEmMemoria.CriarContexto();
    private readonly HashSenha _hashSenha = new();
    private readonly AuthController _controller;

    public AuthControllerTest()
    {
        var configuracaoJwt = new ConfiguracaoJwt { Chave = "chave-de-teste-com-mais-de-32-caracteres", Emissor = "grana-api", Audiencia = "grana-api" };
        var geradorToken = new GeradorToken(Options.Create(configuracaoJwt), TimeProvider.System);

        _controller = new AuthController(new AuthService(new UsuarioRepository(_contexto), new RefreshTokenRepository(_contexto), _hashSenha, geradorToken, new UnitOfWork(_contexto), TimeProvider.System));
    }

    private async Task<string> LogarMaria()
    {
        await RegistrarMaria();

        var resultado = Assert.IsType<ObjectResult>(await _controller.Login(new UsuarioLoginDto("maria@email.com", "senhaForte123"), CancellationToken.None));

        return LerJson(resultado).GetProperty("dados").GetProperty("refreshToken").GetString();
    }

    [Fact]
    public async Task RefreshDevolveUmParNovo()
    {
        var refreshToken = await LogarMaria();

        var resultado = Assert.IsType<ObjectResult>(await _controller.Refresh(new RefreshTokenDto(refreshToken), CancellationToken.None));
        var json = LerJson(resultado);
        var dados = json.GetProperty("dados");

        Assert.Equal(200, resultado.StatusCode);
        Assert.Equal("Token renovado com sucesso.", json.GetProperty("mensagem").GetString());
        Assert.False(string.IsNullOrWhiteSpace(dados.GetProperty("token").GetString()));
        Assert.NotEqual(refreshToken, dados.GetProperty("refreshToken").GetString());
    }

    [Fact]
    public async Task RefreshComTokenInvalidoRetorna401()
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.Refresh(new RefreshTokenDto("token-que-nao-existe"), CancellationToken.None));

        Assert.Equal(401, resultado.StatusCode);
        Assert.Equal("Refresh token inválido ou expirado.", LerJson(resultado).GetProperty("erros")[0].GetString());
    }

    [Fact]
    public async Task RefreshSemTokenRetorna400()
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.Refresh(new RefreshTokenDto(" "), CancellationToken.None));

        Assert.Equal(400, resultado.StatusCode);
        Assert.Equal("O refresh token é obrigatório.", LerJson(resultado).GetProperty("erros")[0].GetString());
    }

    [Fact]
    public async Task LogoutRetorna204EDepoisORefreshRetorna401()
    {
        var refreshToken = await LogarMaria();

        var logout = await _controller.Logout(new RefreshTokenDto(refreshToken), CancellationToken.None);
        var refresh = Assert.IsType<ObjectResult>(await _controller.Refresh(new RefreshTokenDto(refreshToken), CancellationToken.None));

        Assert.IsType<NoContentResult>(logout);
        Assert.Equal(401, refresh.StatusCode);
    }

    [Fact]
    public async Task LogoutComTokenDesconhecidoTambemRetorna204()
    {
        Assert.IsType<NoContentResult>(await _controller.Logout(new RefreshTokenDto("token-que-nao-existe"), CancellationToken.None));
    }

    [Fact]
    public async Task LogoutSemTokenRetorna400()
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.Logout(new RefreshTokenDto(null), CancellationToken.None));

        Assert.Equal(400, resultado.StatusCode);
    }

    private async Task RegistrarMaria()
        => await _controller.Registrar(new UsuarioRegistrarDto("Maria Silva", "maria@email.com", "senhaForte123"), CancellationToken.None);

    [Fact]
    public async Task LoginComCredenciaisCorretas()
    {
        await RegistrarMaria();

        var resultado = Assert.IsType<ObjectResult>(await _controller.Login(new UsuarioLoginDto("maria@email.com", "senhaForte123"), CancellationToken.None));
        var dados = LerJson(resultado).GetProperty("dados");
        var expiraEm = dados.GetProperty("expiraEm").GetDateTime();
        var refreshTokenExpiraEm = dados.GetProperty("refreshTokenExpiraEm").GetDateTime();

        Assert.Equal(200, resultado.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(dados.GetProperty("token").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(dados.GetProperty("refreshToken").GetString()));
        Assert.InRange(expiraEm, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));
        Assert.InRange(refreshTokenExpiraEm, DateTime.UtcNow.AddDays(7).AddMinutes(-1), DateTime.UtcNow.AddDays(7).AddMinutes(1));
    }

    [Fact]
    public async Task LoginComEmailEmMaiusculas()
    {
        await RegistrarMaria();

        var resultado = Assert.IsType<ObjectResult>(await _controller.Login(new UsuarioLoginDto(" MARIA@Email.com ", "senhaForte123"), CancellationToken.None));

        Assert.Equal(200, resultado.StatusCode);
    }

    [Fact]
    public async Task SenhaErradaEEmailInexistenteRecebem401ComAMesmaMensagem()
    {
        await RegistrarMaria();

        var senhaErrada = Assert.IsType<ObjectResult>(await _controller.Login(new UsuarioLoginDto("maria@email.com", "senhaErrada123"), CancellationToken.None));
        var emailInexistente = Assert.IsType<ObjectResult>(await _controller.Login(new UsuarioLoginDto("joao@email.com", "senhaForte123"), CancellationToken.None));

        Assert.Equal(401, senhaErrada.StatusCode);
        Assert.Equal(401, emailInexistente.StatusCode);
        Assert.Equal("E-mail ou senha inválidos.", LerJson(senhaErrada).GetProperty("erros")[0].GetString());
        Assert.Equal(JsonSerializer.Serialize(senhaErrada.Value), JsonSerializer.Serialize(emailInexistente.Value));
    }

    [Fact]
    public async Task LoginSemEmailESenha()
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.Login(new UsuarioLoginDto(null, null), CancellationToken.None));

        Assert.Equal(401, resultado.StatusCode);
    }

    private static JsonElement LerJson(ObjectResult resultado)
        => JsonDocument.Parse(JsonSerializer.Serialize(resultado.Value, _opcoesJson)).RootElement;

    [Fact]
    public async Task RegistrarComDadosValidos()
    {
        var dto = new UsuarioRegistrarDto("Maria Silva", "Maria@Email.com", "senhaForte123");

        var resultado = Assert.IsType<ObjectResult>(await _controller.Registrar(dto, CancellationToken.None));
        var dados = LerJson(resultado).GetProperty("dados");

        Assert.Equal(201, resultado.StatusCode);
        Assert.NotEqual(Guid.Empty, dados.GetProperty("id").GetGuid());
        Assert.Equal("Maria Silva", dados.GetProperty("nome").GetString());
        Assert.Equal("maria@email.com", dados.GetProperty("email").GetString());
        Assert.True(dados.TryGetProperty("criadoEm", out _));
    }

    [Fact]
    public async Task RespostaNaoTrazASenhaNemOHash()
    {
        var dto = new UsuarioRegistrarDto("Maria Silva", "maria@email.com", "senhaForte123");

        var resultado = Assert.IsType<ObjectResult>(await _controller.Registrar(dto, CancellationToken.None));
        var json = JsonSerializer.Serialize(resultado.Value, _opcoesJson);
        var dados = LerJson(resultado).GetProperty("dados");

        Assert.DoesNotContain("senhaForte123", json);
        Assert.False(dados.TryGetProperty("senha", out _));
        Assert.False(dados.TryGetProperty("senhaHash", out _));
        Assert.Equal(["id", "nome", "email", "criadoEm"], dados.EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task SenhaFicaGuardadaSoComoHash()
    {
        await _controller.Registrar(new UsuarioRegistrarDto("Maria Silva", "maria@email.com", "senhaForte123"), CancellationToken.None);

        var usuario = await _contexto.Usuarios.SingleAsync();

        Assert.NotEqual("senhaForte123", usuario.SenhaHash);
        Assert.DoesNotContain("senhaForte123", usuario.SenhaHash);
        Assert.True(_hashSenha.Verificar(usuario.SenhaHash, "senhaForte123"));
    }

    [Fact]
    public async Task EmailJaCadastradoComMaiusculasDiferentes()
    {
        await _controller.Registrar(new UsuarioRegistrarDto("Maria Silva", "maria@email.com", "senhaForte123"), CancellationToken.None);

        var resultado = Assert.IsType<ObjectResult>(await _controller.Registrar(new UsuarioRegistrarDto("Outra Maria", "MARIA@Email.com", "outraSenha456"), CancellationToken.None));
        var json = LerJson(resultado);

        Assert.Equal(409, resultado.StatusCode);
        Assert.Equal("Já existe um usuário com esse e-mail.", json.GetProperty("erros")[0].GetString());
        Assert.Equal(1, await _contexto.Usuarios.CountAsync());
    }

    [Fact]
    public async Task NomeVazioESenha123GeramOsDoisErros()
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.Registrar(new UsuarioRegistrarDto("", "maria@email.com", "123"), CancellationToken.None));
        var erros = LerJson(resultado).GetProperty("erros");

        Assert.Equal(400, resultado.StatusCode);
        Assert.Equal(2, erros.GetArrayLength());
        Assert.Equal(0, await _contexto.Usuarios.CountAsync());
    }

    [Fact]
    public async Task DadosInvalidosNaoChecamEmailDuplicado()
    {
        await _controller.Registrar(new UsuarioRegistrarDto("Maria Silva", "maria@email.com", "senhaForte123"), CancellationToken.None);

        var resultado = Assert.IsType<ObjectResult>(await _controller.Registrar(new UsuarioRegistrarDto("", "maria@email.com", "123"), CancellationToken.None));

        Assert.Equal(400, resultado.StatusCode);
    }
}
