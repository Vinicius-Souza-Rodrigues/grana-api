using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Controllers;
using Application.Dtos;
using Application.Services;
using Domain.Enums;
using Domain.Models;
using Grana.Domain.Notificacoes;
using Infraestructure.Data;
using Infraestructure.Repositories;
using Microsoft.AspNetCore.Mvc;
using Tests.Shared;

namespace Tests.Api;

public sealed class RecorrenciaControllerTest
{
    private static readonly JsonSerializerOptions _opcoesJson = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly DateOnly DataInicio = new(2026, 1, 1);

    private readonly GranaDbContext _contexto = BancoEmMemoria.CriarContexto();
    private readonly RecorrenciaController _controller;

    public RecorrenciaControllerTest()
    {
        var service = new RecorrenciaService(new RecorrenciaRepository(_contexto), new ContaRepository(_contexto), new CategoriaRepository(_contexto), new LancamentoRepository(_contexto), new UnitOfWork(_contexto));

        _controller = UsuarioDeTeste.Logar(new RecorrenciaController(service));
    }

    private static JsonElement LerJson(ObjectResult resultado)
        => JsonDocument.Parse(JsonSerializer.Serialize(resultado.Value, _opcoesJson)).RootElement;

    private async Task<(Conta Conta, Categoria Categoria)> SalvarContaECategoria(Guid idUsuario)
    {
        var conta = Conta.CriacaoConta(idUsuario, "Nubank", TipoContaEnum.Corrente, 1000m, new Notificacao());
        var categoria = Categoria.CriacaoCategoria(idUsuario, "Aluguel", TipoCategoriaEnum.Despesa, null, new Notificacao());

        _contexto.AddRange(conta, categoria);
        await _contexto.SaveChangesAsync();

        return (conta, categoria);
    }

    private async Task<Guid> CriarPeloEndpoint(Conta conta, Categoria categoria)
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.CriarRecorrencia(new RecorrenciaCriarDto(conta.Id, categoria.Id, 1800m, 5, DataInicio, "Aluguel"), CancellationToken.None));

        return LerJson(resultado).GetProperty("dados").GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task CriarRecorrenciaRetorna201ComOsDados()
    {
        var (conta, categoria) = await SalvarContaECategoria(UsuarioDeTeste.Id);

        var resultado = Assert.IsType<ObjectResult>(await _controller.CriarRecorrencia(new RecorrenciaCriarDto(conta.Id, categoria.Id, 1800m, 5, DataInicio, "Aluguel"), CancellationToken.None));
        var json = LerJson(resultado);
        var dados = json.GetProperty("dados");

        Assert.Equal(201, resultado.StatusCode);
        Assert.Equal("Recorrência criada com sucesso.", json.GetProperty("mensagem").GetString());
        Assert.Equal(conta.Id, dados.GetProperty("conta").GetProperty("id").GetGuid());
        Assert.Equal(1800m, dados.GetProperty("valor").GetDecimal());
        Assert.Equal(5, dados.GetProperty("diaDoMes").GetInt32());
        Assert.True(dados.GetProperty("ativa").GetBoolean());
        Assert.Equal(1000m, conta.Saldo);
    }

    [Fact]
    public async Task CriarComDadosInvalidosRetorna400()
    {
        var (conta, categoria) = await SalvarContaECategoria(UsuarioDeTeste.Id);

        var resultado = Assert.IsType<ObjectResult>(await _controller.CriarRecorrencia(new RecorrenciaCriarDto(conta.Id, categoria.Id, 0m, 32, DataInicio, null), CancellationToken.None));
        var erros = LerJson(resultado).GetProperty("erros");

        Assert.Equal(400, resultado.StatusCode);
        Assert.Equal(2, erros.GetArrayLength());
    }

    [Fact]
    public async Task CriarComContaECategoriaDeOutroUsuarioRetorna404()
    {
        var (conta, categoria) = await SalvarContaECategoria(Guid.NewGuid());

        var resultado = Assert.IsType<ObjectResult>(await _controller.CriarRecorrencia(new RecorrenciaCriarDto(conta.Id, categoria.Id, 100m, 5, DataInicio, null), CancellationToken.None));
        var erros = LerJson(resultado).GetProperty("erros");

        Assert.Equal(404, resultado.StatusCode);
        Assert.Equal("Conta não encontrada.", erros[0].GetString());
        Assert.Equal("Categoria não encontrada.", erros[1].GetString());
    }

    [Fact]
    public async Task ListarTrazSoAsRecorrenciasDoUsuario()
    {
        var (conta, categoria) = await SalvarContaECategoria(UsuarioDeTeste.Id);
        var (contaDeOutro, categoriaDeOutro) = await SalvarContaECategoria(Guid.NewGuid());
        await CriarPeloEndpoint(conta, categoria);
        _contexto.Recorrencias.Add(Recorrencia.CriacaoRecorrencia(contaDeOutro, categoriaDeOutro, 100m, 10, DataInicio, null, new Notificacao()));
        await _contexto.SaveChangesAsync();

        var resultado = Assert.IsType<ObjectResult>(await _controller.ListarRecorrencias(CancellationToken.None));
        var dados = LerJson(resultado).GetProperty("dados");

        Assert.Equal(200, resultado.StatusCode);
        Assert.Equal(1, dados.GetArrayLength());
        Assert.Equal(5, dados[0].GetProperty("diaDoMes").GetInt32());
    }

    [Fact]
    public async Task CancelarRetorna204EDeNovoRetorna400()
    {
        var (conta, categoria) = await SalvarContaECategoria(UsuarioDeTeste.Id);
        var id = await CriarPeloEndpoint(conta, categoria);

        var primeiro = await _controller.CancelarRecorrencia(id, CancellationToken.None);
        var segundo = Assert.IsType<ObjectResult>(await _controller.CancelarRecorrencia(id, CancellationToken.None));

        Assert.IsType<NoContentResult>(primeiro);
        Assert.Equal(400, segundo.StatusCode);
        Assert.False((await _contexto.Recorrencias.FindAsync(id)).Ativa);
    }

    [Fact]
    public async Task CancelarRecorrenciaDeOutroUsuarioRetorna404()
    {
        var (contaDeOutro, categoriaDeOutro) = await SalvarContaECategoria(Guid.NewGuid());
        var recorrenciaDeOutro = Recorrencia.CriacaoRecorrencia(contaDeOutro, categoriaDeOutro, 100m, 10, DataInicio, null, new Notificacao());
        _contexto.Recorrencias.Add(recorrenciaDeOutro);
        await _contexto.SaveChangesAsync();

        var resultado = Assert.IsType<ObjectResult>(await _controller.CancelarRecorrencia(recorrenciaDeOutro.Id, CancellationToken.None));

        Assert.Equal(404, resultado.StatusCode);
        Assert.Equal("Recorrência não encontrada.", LerJson(resultado).GetProperty("erros")[0].GetString());
        Assert.True(recorrenciaDeOutro.Ativa);
    }
}
