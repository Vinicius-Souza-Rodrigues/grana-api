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

public sealed class TransferenciaControllerTest
{
    private static readonly JsonSerializerOptions _opcoesJson = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly GranaDbContext _contexto = BancoEmMemoria.CriarContexto();
    private readonly TransferenciaRepository _transferenciaRepositorio;
    private readonly ContaRepository _contaRepositorio;
    private readonly TransferenciaController _controller;
    private readonly Conta _nubank = CriarConta("Nubank");
    private readonly Conta _inter = CriarConta("Inter");
    private readonly Conta _carteira = CriarConta("Carteira");

    public TransferenciaControllerTest()
    {
        _transferenciaRepositorio = new TransferenciaRepository(_contexto);
        _contaRepositorio = new ContaRepository(_contexto);
        _controller = UsuarioDeTeste.Logar(new TransferenciaController(new TransferenciaService(_transferenciaRepositorio, _contaRepositorio, new UnitOfWork(_contexto))));
    }

    [Fact]
    public async Task CriarTransferenciaAtualizaOsDoisSaldos()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);

        var resultado = Assert.IsType<CreatedAtActionResult>(await _controller.CriarTransferencia(new TransferenciaCriarDto(origem.Id, destino.Id, 300m, Hoje, "Reserva"), null, CancellationToken.None));

        var dados = JsonDocument.Parse(JsonSerializer.Serialize(resultado.Value, _opcoesJson)).RootElement.GetProperty("dados");
        Assert.Equal(201, resultado.StatusCode);
        Assert.Equal(nameof(TransferenciaController.ObterTransferenciaPorId), resultado.ActionName);
        Assert.Equal(1200m, dados.GetProperty("saldoContaOrigem").GetDecimal());
        Assert.Equal(800m, dados.GetProperty("saldoContaDestino").GetDecimal());
        Assert.Equal(origem.Id, dados.GetProperty("transferencia").GetProperty("contaOrigem").GetProperty("id").GetGuid());
        Assert.Equal(destino.Id, dados.GetProperty("transferencia").GetProperty("contaDestino").GetProperty("id").GetGuid());
        Assert.Equal(1200m, origem.Saldo);
        Assert.Equal(800m, destino.Saldo);
    }

    [Fact]
    public async Task CriarTransferenciaGravaATransferencia()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);

        var resultado = Assert.IsType<CreatedAtActionResult>(await _controller.CriarTransferencia(new TransferenciaCriarDto(origem.Id, destino.Id, 300m, Hoje, null), null, CancellationToken.None));

        var id = JsonDocument.Parse(JsonSerializer.Serialize(resultado.Value, _opcoesJson)).RootElement.GetProperty("dados").GetProperty("transferencia").GetProperty("id").GetGuid();
        var obtida = Assert.IsType<ObjectResult>(await _controller.ObterTransferenciaPorId(id, CancellationToken.None));
        Assert.Equal(200, obtida.StatusCode);
    }

    [Fact]
    public async Task CriarTransferenciaComSaldoInsuficienteEDestinoDesativado()
    {
        var origem = await AdicionarConta("Origem", 100m);
        var destino = await AdicionarConta("Destino", 0m);
        destino.Desativar(new Notificacao());
        await _contexto.SaveChangesAsync();

        var resultado = Assert.IsType<ObjectResult>(await _controller.CriarTransferencia(new TransferenciaCriarDto(origem.Id, destino.Id, 300m, Hoje, null), null, CancellationToken.None));

        var erros = LerJson(resultado).GetProperty("erros").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Equal(400, resultado.StatusCode);
        Assert.Equal(2, erros.Count);
        Assert.Contains("Saldo insuficiente.", erros);
        Assert.Contains("A conta de destino está desativada.", erros);
        Assert.Equal(100m, origem.Saldo);
        Assert.Equal(0m, destino.Saldo);
        Assert.Empty(await _transferenciaRepositorio.ListarTransferencias(UsuarioDeTeste.Id, FiltroTransferencia.CriarFiltro(null, null, null, new Notificacao()), CancellationToken.None));
    }

    [Fact]
    public async Task ExcluirTransferenciaDevolveOsSaldos()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);
        var id = await CriarTransferenciaPeloEndpoint(origem, destino, 300m);

        var resultado = await _controller.ExcluirTransferencia(id, CancellationToken.None);

        Assert.IsType<NoContentResult>(resultado);
        Assert.Equal(1500m, origem.Saldo);
        Assert.Equal(500m, destino.Saldo);
        Assert.Equal(404, Assert.IsType<ObjectResult>(await _controller.ObterTransferenciaPorId(id, CancellationToken.None)).StatusCode);
    }

    [Fact]
    public async Task ExcluirTransferenciaComDestinoQueJaGastouOValor()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);
        var id = await CriarTransferenciaPeloEndpoint(origem, destino, 300m);
        destino.Debitar(700m, new Notificacao());
        await _contexto.SaveChangesAsync();

        var resultado = Assert.IsType<ObjectResult>(await _controller.ExcluirTransferencia(id, CancellationToken.None));

        Assert.Equal(400, resultado.StatusCode);
        Assert.Equal("Saldo insuficiente.", LerJson(resultado).GetProperty("erros")[0].GetString());
        Assert.Equal(1200m, origem.Saldo);
        Assert.Equal(100m, destino.Saldo);
        Assert.Equal(200, Assert.IsType<ObjectResult>(await _controller.ObterTransferenciaPorId(id, CancellationToken.None)).StatusCode);
    }

    [Fact]
    public async Task ExcluirTransferenciaInexistente()
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.ExcluirTransferencia(Guid.NewGuid(), CancellationToken.None));

        Assert.Equal(404, resultado.StatusCode);
        Assert.Equal("Transferência não encontrada.", LerJson(resultado).GetProperty("erros")[0].GetString());
    }

    [Fact]
    public async Task CriarTransferenciaComContaDeOrigemInexistente()
    {
        var destino = await AdicionarConta("Destino", 500m);

        var resultado = Assert.IsType<ObjectResult>(await _controller.CriarTransferencia(new TransferenciaCriarDto(Guid.NewGuid(), destino.Id, 300m, Hoje, null), null, CancellationToken.None));

        Assert.Equal(404, resultado.StatusCode);
        Assert.Equal("Conta de origem não encontrada.", LerJson(resultado).GetProperty("erros")[0].GetString());
        Assert.Equal(500m, destino.Saldo);
    }

    [Fact]
    public async Task CriarTransferenciaComContaDeDestinoInexistente()
    {
        var origem = await AdicionarConta("Origem", 1500m);

        var resultado = Assert.IsType<ObjectResult>(await _controller.CriarTransferencia(new TransferenciaCriarDto(origem.Id, Guid.NewGuid(), 300m, Hoje, null), null, CancellationToken.None));

        Assert.Equal(404, resultado.StatusCode);
        Assert.Equal("Conta de destino não encontrada.", LerJson(resultado).GetProperty("erros")[0].GetString());
        Assert.Equal(1500m, origem.Saldo);
    }

    private static DateOnly Hoje => DateOnly.FromDateTime(DateTime.UtcNow);

    private static JsonElement LerJson(ObjectResult resultado)
        => JsonDocument.Parse(JsonSerializer.Serialize(resultado.Value, _opcoesJson)).RootElement;

    [Fact]
    public async Task ListarTransferenciasDaContaComoOrigemOuDestino()
    {
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje, "Saída do Nubank");
        await AdicionarTransferencia(_inter, _nubank, 20m, Hoje, "Entrada no Nubank");
        await AdicionarTransferencia(_inter, _carteira, 30m, Hoje, "Sem o Nubank");

        var resultado = Assert.IsType<ObjectResult>(await _controller.ListarTransferencias(new TransferenciaListarDto(_nubank.Id, null, null), CancellationToken.None));

        var descricoes = LerJson(resultado).GetProperty("dados").EnumerateArray().Select(t => t.GetProperty("descricao").GetString()).ToList();
        Assert.Equal(200, resultado.StatusCode);
        Assert.Equal(2, descricoes.Count);
        Assert.Contains("Saída do Nubank", descricoes);
        Assert.Contains("Entrada no Nubank", descricoes);
    }

    [Fact]
    public async Task ListarTransferenciasSemFiltro()
    {
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje, null);
        await AdicionarTransferencia(_inter, _carteira, 30m, Hoje, null);

        var resultado = Assert.IsType<ObjectResult>(await _controller.ListarTransferencias(new TransferenciaListarDto(null, null, null), CancellationToken.None));

        Assert.Equal(200, resultado.StatusCode);
        Assert.Equal(2, LerJson(resultado).GetProperty("dados").GetArrayLength());
    }

    [Fact]
    public async Task ListarTransferenciasOrdenadasPorDataDecrescente()
    {
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje.AddDays(-2), "Antiga");
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje, "Recente");
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje.AddDays(-1), "Meio");

        var resultado = Assert.IsType<ObjectResult>(await _controller.ListarTransferencias(new TransferenciaListarDto(null, null, null), CancellationToken.None));

        var dados = LerJson(resultado).GetProperty("dados");
        Assert.Equal("Recente", dados[0].GetProperty("descricao").GetString());
        Assert.Equal("Meio", dados[1].GetProperty("descricao").GetString());
        Assert.Equal("Antiga", dados[2].GetProperty("descricao").GetString());
    }

    [Fact]
    public async Task ListarTransferenciasPorPeriodo()
    {
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje.AddDays(-10), "Fora");
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje.AddDays(-5), "Início");
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje.AddDays(-3), "Fim");
        await AdicionarTransferencia(_nubank, _inter, 10m, Hoje, "Depois");

        var resultado = Assert.IsType<ObjectResult>(await _controller.ListarTransferencias(new TransferenciaListarDto(null, Hoje.AddDays(-5), Hoje.AddDays(-3)), CancellationToken.None));

        var dados = LerJson(resultado).GetProperty("dados");
        Assert.Equal(2, dados.GetArrayLength());
        Assert.Equal("Fim", dados[0].GetProperty("descricao").GetString());
        Assert.Equal("Início", dados[1].GetProperty("descricao").GetString());
    }

    [Fact]
    public async Task ListarTransferenciasComDataInicioMaiorQueDataFim()
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.ListarTransferencias(new TransferenciaListarDto(null, Hoje, Hoje.AddDays(-1)), CancellationToken.None));

        Assert.Equal(400, resultado.StatusCode);
        Assert.Equal("A data de início não pode ser maior que a data de fim.", LerJson(resultado).GetProperty("erros")[0].GetString());
    }

    [Fact]
    public async Task ObterTransferenciaExistente()
    {
        var transferencia = await AdicionarTransferencia(_nubank, _inter, 40m, Hoje, "Reserva");

        var resultado = Assert.IsType<ObjectResult>(await _controller.ObterTransferenciaPorId(transferencia.Id, CancellationToken.None));

        var dados = LerJson(resultado).GetProperty("dados");
        Assert.Equal(200, resultado.StatusCode);
        Assert.Equal(transferencia.Id, dados.GetProperty("id").GetGuid());
        Assert.Equal(40m, dados.GetProperty("valor").GetDecimal());
        Assert.Equal("Reserva", dados.GetProperty("descricao").GetString());
        Assert.Equal(_nubank.Id, dados.GetProperty("contaOrigem").GetProperty("id").GetGuid());
        Assert.Equal("Nubank", dados.GetProperty("contaOrigem").GetProperty("nome").GetString());
        Assert.Equal(_inter.Id, dados.GetProperty("contaDestino").GetProperty("id").GetGuid());
        Assert.Equal("Inter", dados.GetProperty("contaDestino").GetProperty("nome").GetString());
    }

    [Fact]
    public async Task ObterTransferenciaInexistente()
    {
        var resultado = Assert.IsType<ObjectResult>(await _controller.ObterTransferenciaPorId(Guid.NewGuid(), CancellationToken.None));

        Assert.Equal(404, resultado.StatusCode);
        Assert.Equal("Transferência não encontrada.", LerJson(resultado).GetProperty("erros")[0].GetString());
    }

    [Fact]
    public async Task RepetirComAMesmaChaveDevolveAMesmaTransferenciaSemMexerNosSaldos()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);

        var primeira = Assert.IsType<CreatedAtActionResult>(await Transferir(origem, destino, 300m, "clique-1"));
        var repetida = Assert.IsType<CreatedAtActionResult>(await Transferir(origem, destino, 300m, "clique-1"));
        var dadosPrimeira = LerJson(primeira).GetProperty("dados");
        var dadosRepetida = LerJson(repetida).GetProperty("dados");

        Assert.Equal(201, repetida.StatusCode);
        Assert.Equal(dadosPrimeira.GetProperty("transferencia").GetProperty("id").GetGuid(), dadosRepetida.GetProperty("transferencia").GetProperty("id").GetGuid());
        Assert.Equal(1200m, dadosRepetida.GetProperty("saldoContaOrigem").GetDecimal());
        Assert.Equal(800m, dadosRepetida.GetProperty("saldoContaDestino").GetDecimal());
        Assert.Equal(1200m, origem.Saldo);
        Assert.Equal(800m, destino.Saldo);
        Assert.Single(await ListarTodas());
    }

    [Fact]
    public async Task RepeticaoDevolve201MesmoQueOSaldoNaoCubraMaisOValor()
    {
        var origem = await AdicionarConta("Origem", 300m);
        var destino = await AdicionarConta("Destino", 0m);

        await Transferir(origem, destino, 300m, "clique-1");
        var repetida = Assert.IsType<CreatedAtActionResult>(await Transferir(origem, destino, 300m, "clique-1"));

        Assert.Equal(201, repetida.StatusCode);
        Assert.Equal(0m, origem.Saldo);
        Assert.Single(await ListarTodas());
    }

    [Fact]
    public async Task MesmaChaveComOutroValorRetorna422()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);
        await Transferir(origem, destino, 300m, "clique-1");

        var resultado = Assert.IsType<ObjectResult>(await Transferir(origem, destino, 50m, "clique-1"));

        Assert.Equal(422, resultado.StatusCode);
        Assert.Equal("Essa Idempotency-Key já foi usada com outros dados.", LerJson(resultado).GetProperty("erros")[0].GetString());
        Assert.Equal(1200m, origem.Saldo);
        Assert.Single(await ListarTodas());
    }

    [Fact]
    public async Task ChavesDiferentesCriamDuasTransferencias()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);

        await Transferir(origem, destino, 300m, "clique-1");
        await Transferir(origem, destino, 300m, "clique-2");

        Assert.Equal(900m, origem.Saldo);
        Assert.Equal(2, (await ListarTodas()).Count);
    }

    [Fact]
    public async Task ChaveComMaisDeDuzentosECinquentaECincoCaracteresRetorna400()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);

        var resultado = Assert.IsType<ObjectResult>(await Transferir(origem, destino, 300m, new string('a', 256)));

        Assert.Equal(400, resultado.StatusCode);
        Assert.Equal("A Idempotency-Key não pode ter mais que 255 caracteres.", LerJson(resultado).GetProperty("erros")[0].GetString());
        Assert.Empty(await ListarTodas());
    }

    [Fact]
    public async Task MesmaChaveEmDoisUsuariosCriaDuasTransferencias()
    {
        var outroUsuario = Guid.NewGuid();
        var controllerOutroUsuario = UsuarioDeTeste.Logar(new TransferenciaController(new TransferenciaService(_transferenciaRepositorio, _contaRepositorio, new UnitOfWork(_contexto))), outroUsuario);
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);
        var origemOutroUsuario = await AdicionarConta("Origem", 1500m, outroUsuario);
        var destinoOutroUsuario = await AdicionarConta("Destino", 500m, outroUsuario);

        var minha = Assert.IsType<CreatedAtActionResult>(await Transferir(origem, destino, 300m, "clique-1"));
        var doOutro = Assert.IsType<CreatedAtActionResult>(await controllerOutroUsuario.CriarTransferencia(new TransferenciaCriarDto(origemOutroUsuario.Id, destinoOutroUsuario.Id, 300m, Hoje, null), "clique-1", CancellationToken.None));

        Assert.NotEqual(LerJson(minha).GetProperty("dados").GetProperty("transferencia").GetProperty("id").GetGuid(), LerJson(doOutro).GetProperty("dados").GetProperty("transferencia").GetProperty("id").GetGuid());
        Assert.Equal(1200m, origem.Saldo);
        Assert.Equal(1200m, origemOutroUsuario.Saldo);
    }

    [Fact]
    public async Task DepoisDeExcluirATransferenciaAChavePodeSerUsadaDeNovo()
    {
        var origem = await AdicionarConta("Origem", 1500m);
        var destino = await AdicionarConta("Destino", 500m);
        var primeira = Assert.IsType<CreatedAtActionResult>(await Transferir(origem, destino, 300m, "clique-1"));
        var idPrimeira = LerJson(primeira).GetProperty("dados").GetProperty("transferencia").GetProperty("id").GetGuid();
        await _controller.ExcluirTransferencia(idPrimeira, CancellationToken.None);

        var nova = Assert.IsType<CreatedAtActionResult>(await Transferir(origem, destino, 300m, "clique-1"));

        Assert.NotEqual(idPrimeira, LerJson(nova).GetProperty("dados").GetProperty("transferencia").GetProperty("id").GetGuid());
        Assert.Equal(1200m, origem.Saldo);
        Assert.Single(await ListarTodas());
    }

    private Task<IActionResult> Transferir(Conta origem, Conta destino, decimal valor, string chaveIdempotencia)
        => _controller.CriarTransferencia(new TransferenciaCriarDto(origem.Id, destino.Id, valor, Hoje, null), chaveIdempotencia, CancellationToken.None);

    private Task<IReadOnlyList<Transferencia>> ListarTodas()
        => _transferenciaRepositorio.ListarTransferencias(UsuarioDeTeste.Id, FiltroTransferencia.CriarFiltro(null, null, null, new Notificacao()), CancellationToken.None);

    private static Conta CriarConta(string nome)
        =>Conta.CriacaoConta(UsuarioDeTeste.Id, nome, TipoContaEnum.Corrente, 1000m, new Notificacao());

    private async Task<Guid> CriarTransferenciaPeloEndpoint(Conta origem, Conta destino, decimal valor)
    {
        var resultado = Assert.IsType<CreatedAtActionResult>(await _controller.CriarTransferencia(new TransferenciaCriarDto(origem.Id, destino.Id, valor, Hoje, null), null, CancellationToken.None));

        return JsonDocument.Parse(JsonSerializer.Serialize(resultado.Value, _opcoesJson)).RootElement.GetProperty("dados").GetProperty("transferencia").GetProperty("id").GetGuid();
    }

    private Task<Conta> AdicionarConta(string nome, decimal saldo) => AdicionarConta(nome, saldo, UsuarioDeTeste.Id);

    private async Task<Conta> AdicionarConta(string nome, decimal saldo, Guid idUsuario)
    {
        var conta = Conta.CriacaoConta(idUsuario, nome, TipoContaEnum.Corrente, saldo, new Notificacao());
        await _contaRepositorio.AdicionarConta(conta, CancellationToken.None);
        await _contexto.SaveChangesAsync();

        return conta;
    }

    private async Task<Transferencia> AdicionarTransferencia(Conta origem, Conta destino, decimal valor, DateOnly data, string descricao)
    {
        var transferencia = Transferencia.CriacaoTransferencia(origem, destino, valor, data, descricao, new Notificacao());
        await _transferenciaRepositorio.AdicionarTransferencia(transferencia, CancellationToken.None);
        await _contexto.SaveChangesAsync();

        return transferencia;
    }
}
