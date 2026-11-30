using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Grana.Api.Controllers;
using Grana.Domain.Notificacoes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Tests.Api;

public sealed class ApiControllerTest
{
    private sealed class ControllerDeTeste : ApiController
    {
        public IActionResult ChamarResponder(Notificacao notificacao, int codigo, string mensagem, object dados = null)
            => Responder(notificacao, codigo, mensagem, dados);

        public Guid LerUsuarioId() => UsuarioId;
    }

    private void DefinirUsuario(params Claim[] claims)
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer")) }
        };
    }

    private static readonly JsonSerializerOptions _opcoesJson = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ControllerDeTeste _controller = new();
    private readonly Notificacao _notificacao = new();

    private static JsonElement LerJson(ObjectResult resultado)
        => JsonDocument.Parse(JsonSerializer.Serialize(resultado.Value, _opcoesJson)).RootElement;

    [Fact]
    public void ResponderComDoisErros()
    {
        _notificacao.Adicionar("Erro 1");
        _notificacao.Adicionar("Erro 2");

        var resultado = Assert.IsType<ObjectResult>(_controller.ChamarResponder(_notificacao, 200, "Ok"));

        Assert.Equal(400, resultado.StatusCode);
        Assert.Equal(2, LerJson(resultado).GetProperty("erros").GetArrayLength());
    }

    [Fact]
    public void ResponderSucessoSemDados()
    {
        var resultado = Assert.IsType<ObjectResult>(_controller.ChamarResponder(_notificacao, 200, "Ok"));

        Assert.Equal(200, resultado.StatusCode);
        Assert.False(LerJson(resultado).TryGetProperty("dados", out _));
    }

    [Fact]
    public void ResponderNaoEncontrado()
    {
        _notificacao.AdicionarNaoEncontrado("Conta não encontrada.");

        var resultado = Assert.IsType<ObjectResult>(_controller.ChamarResponder(_notificacao, 200, "Ok"));

        Assert.Equal(404, resultado.StatusCode);
    }

    [Fact]
    public void ResponderNaoProcessavel()
    {
        _notificacao.AdicionarNaoProcessavel("Essa Idempotency-Key já foi usada com outros dados.");

        var resultado = Assert.IsType<ObjectResult>(_controller.ChamarResponder(_notificacao, 200, "Ok"));
        var json = LerJson(resultado);

        Assert.Equal(422, resultado.StatusCode);
        Assert.Equal(422, json.GetProperty("codigo").GetInt32());
        Assert.Equal("Essa Idempotency-Key já foi usada com outros dados.", json.GetProperty("erros")[0].GetString());
    }

    [Fact]
    public void ResponderNaoAutorizado()
    {
        _notificacao.AdicionarNaoAutorizado("E-mail ou senha inválidos.");

        var resultado = Assert.IsType<ObjectResult>(_controller.ChamarResponder(_notificacao, 200, "Ok"));
        var json = LerJson(resultado);

        Assert.Equal(401, resultado.StatusCode);
        Assert.Equal(401, json.GetProperty("codigo").GetInt32());
        Assert.Equal("E-mail ou senha inválidos.", json.GetProperty("erros")[0].GetString());
    }

    [Fact]
    public void ResponderConflito()
    {
        _notificacao.AdicionarConflito("Já existe uma conta com esse nome.");

        var resultado = Assert.IsType<ObjectResult>(_controller.ChamarResponder(_notificacao, 200, "Ok"));

        Assert.Equal(409, resultado.StatusCode);
    }

    [Fact]
    public void ResponderSemAvisos()
    {
        var resultado = Assert.IsType<ObjectResult>(_controller.ChamarResponder(_notificacao, 200, "Ok"));

        Assert.False(LerJson(resultado).TryGetProperty("avisos", out _));
    }

    [Fact]
    public void UsuarioIdVemDaClaimSub()
    {
        var idUsuario = Guid.NewGuid();
        DefinirUsuario(new Claim(JwtRegisteredClaimNames.Sub, idUsuario.ToString()), new Claim(JwtRegisteredClaimNames.Email, "maria@email.com"));

        Assert.Equal(idUsuario, _controller.LerUsuarioId());
    }

    [Fact]
    public void UsuarioIdVazioSemClaimSub()
    {
        DefinirUsuario(new Claim(JwtRegisteredClaimNames.Email, "maria@email.com"));

        Assert.Equal(Guid.Empty, _controller.LerUsuarioId());
    }

    [Fact]
    public void UsuarioIdVazioSemUsuarioNaRequisicao()
    {
        Assert.Equal(Guid.Empty, _controller.LerUsuarioId());
    }
}
