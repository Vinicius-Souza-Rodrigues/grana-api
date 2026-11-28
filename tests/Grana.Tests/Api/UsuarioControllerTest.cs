using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Controllers;
using Application.Services;
using Domain.Models;
using Grana.Domain.Notificacoes;
using Infraestructure.Data;
using Infraestructure.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Tests.Shared;

namespace Tests.Api;

public sealed class UsuarioControllerTest
{
    private static readonly JsonSerializerOptions _opcoesJson = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly GranaDbContext _contexto = BancoEmMemoria.CriarContexto();
    private readonly UsuarioController _controller;

    public UsuarioControllerTest()
    {
        _controller = new UsuarioController(new UsuarioService(new UsuarioRepository(_contexto)));
    }

    private async Task<Usuario> SalvarUsuario(string nome, string email)
    {
        var usuario = Usuario.CriacaoUsuario(nome, email, "senhaForte123", s => s, new Notificacao());

        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync();

        return usuario;
    }

    private void Logar(string sub)
    {
        var identidade = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, sub)], "Bearer");

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identidade) }
        };
    }

    [Fact]
    public async Task UsuarioLogadoRecebeOsPropriosDados()
    {
        var maria = await SalvarUsuario("Maria Silva", "maria@email.com");
        await SalvarUsuario("João Souza", "joao@email.com");
        Logar(maria.Id.ToString());

        var resultado = Assert.IsType<ObjectResult>(await _controller.ObterUsuarioLogado(CancellationToken.None));
        var json = LerJson(resultado);
        var dados = json.GetProperty("dados");

        Assert.Equal(200, resultado.StatusCode);
        Assert.Equal("Usuário encontrado.", json.GetProperty("mensagem").GetString());
        Assert.Equal(maria.Id, dados.GetProperty("id").GetGuid());
        Assert.Equal("Maria Silva", dados.GetProperty("nome").GetString());
        Assert.Equal("maria@email.com", dados.GetProperty("email").GetString());
        Assert.Equal(maria.CriadoEm, dados.GetProperty("criadoEm").GetDateTime());
    }

    [Fact]
    public async Task RespostaNaoExpoeOHashDaSenha()
    {
        var maria = await SalvarUsuario("Maria Silva", "maria@email.com");
        Logar(maria.Id.ToString());

        var resultado = Assert.IsType<ObjectResult>(await _controller.ObterUsuarioLogado(CancellationToken.None));
        var dados = LerJson(resultado).GetProperty("dados");

        Assert.False(dados.TryGetProperty("senhaHash", out _));
        Assert.Equal(4, dados.EnumerateObject().Count());
    }

    [Fact]
    public async Task UsuarioDoTokenQueNaoExisteMaisRecebe404()
    {
        Logar(Guid.NewGuid().ToString());

        var resultado = Assert.IsType<ObjectResult>(await _controller.ObterUsuarioLogado(CancellationToken.None));
        var json = LerJson(resultado);

        Assert.Equal(404, resultado.StatusCode);
        Assert.Equal("Usuário não encontrado.", json.GetProperty("erros")[0].GetString());
        Assert.False(json.TryGetProperty("dados", out _));
    }

    [Fact]
    public async Task SubQueNaoEhGuidRecebe404()
    {
        await SalvarUsuario("Maria Silva", "maria@email.com");
        Logar("nao-eh-um-guid");

        var resultado = Assert.IsType<ObjectResult>(await _controller.ObterUsuarioLogado(CancellationToken.None));

        Assert.Equal(404, resultado.StatusCode);
    }

    private static JsonElement LerJson(ObjectResult resultado)
        => JsonDocument.Parse(JsonSerializer.Serialize(resultado.Value, _opcoesJson)).RootElement;
}
