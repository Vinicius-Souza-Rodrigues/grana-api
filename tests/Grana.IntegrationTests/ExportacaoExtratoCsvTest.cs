using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using IntegrationTests.Shared;

namespace IntegrationTests;

public sealed class ExportacaoExtratoCsvTest(GranaApiFactory factory) : TesteDeIntegracao(factory)
{
    private const string Cabecalho = "Data;Tipo;Descrição;Valor;Saldo após";

    private static readonly DateOnly Inicio = new(Hoje.Year, Hoje.Month, 1);
    private static readonly DateOnly Fim = Inicio.AddMonths(1).AddDays(-1);

    private static string Periodo => $"dataInicio={Inicio:yyyy-MM-dd}&dataFim={Fim:yyyy-MM-dd}";

    [Fact]
    public async Task CsvTrazAsMesmasMovimentacoesDoExtratoEmJson()
    {
        var nubank = await CriarConta("Nubank", 1000m);
        var inter = await CriarConta("Inter", 0m);
        var salario = await CriarCategoria("Salário", "Receita");
        var mercado = await CriarCategoria("Mercado", "Despesa");
        await Cliente.PostAsJsonAsync("api/lancamentos", new { contaId = nubank, categoriaId = salario, valor = 2000m, data = Inicio, descricao = "Salário" });
        await Cliente.PostAsJsonAsync("api/lancamentos", new { contaId = nubank, categoriaId = mercado, valor = 450.75m, data = Inicio, descricao = "Pão; leite e \"café\"" });
        await Cliente.PostAsJsonAsync("api/transferencias", new { contaOrigemId = nubank, contaDestinoId = inter, valor = 700m, data = Inicio, descricao = "=Reserva" });

        var resposta = await Cliente.GetAsync($"api/contas/{nubank}/extrato.csv?{Periodo}");
        var bytes = await resposta.Content.ReadAsByteArrayAsync();
        var linhas = Encoding.UTF8.GetString(bytes.AsSpan(3)).Split("\r\n");
        var movimentacoes = (await LerDados(await Cliente.GetAsync($"api/contas/{nubank}/extrato?{Periodo}"))).GetProperty("movimentacoes");
        var data = Inicio.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("text/csv", resposta.Content.Headers.ContentType.MediaType);
        Assert.Equal($"extrato-{Inicio:yyyy-MM-dd}-a-{Fim:yyyy-MM-dd}.csv", resposta.Content.Headers.ContentDisposition.FileNameStar ?? resposta.Content.Headers.ContentDisposition.FileName);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
        Assert.Equal(movimentacoes.GetArrayLength() + 2, linhas.Length);
        Assert.Equal(
        [
            Cabecalho,
            $"{data};Receita;Salário;2000,00;3000,00",
            $"{data};Despesa;\"Pão; leite e \"\"café\"\"\";-450,75;2549,25",
            $"{data};Transferência enviada;'=Reserva;-700,00;1849,25",
            ""
        ], linhas);
        Assert.Equal(movimentacoes[2].GetProperty("saldoApos").GetDecimal(), await ObterSaldo(nubank));
    }

    [Fact]
    public async Task PeriodoSemMovimentacoesTrazSoOCabecalho()
    {
        var conta = await CriarConta("Nubank", 1000m);

        var resposta = await Cliente.GetAsync($"api/contas/{conta}/extrato.csv");
        var linhas = Encoding.UTF8.GetString((await resposta.Content.ReadAsByteArrayAsync()).AsSpan(3)).Split("\r\n");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal([Cabecalho, ""], linhas);
    }

    [Fact]
    public async Task PeriodoInvalidoRetorna400EmJson()
    {
        var conta = await CriarConta("Nubank", 1000m);

        var resposta = await Cliente.GetAsync($"api/contas/{conta}/extrato.csv?dataInicio=2023-01-01&dataFim=2024-12-31");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("O período do extrato não pode ter mais que 366 dias.", (await LerJson(resposta)).GetProperty("erros")[0].GetString());
    }

    [Fact]
    public async Task ContaDeOutroUsuarioRetorna404EmJson()
    {
        var contaDoA = await CriarConta("Nubank", 1000m);

        using var clienteB = Factory.CreateClient();
        await Autenticar(clienteB, "usuario.b@email.com");

        var resposta = await clienteB.GetAsync($"api/contas/{contaDoA}/extrato.csv");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("Conta não encontrada.", (await LerJson(resposta)).GetProperty("erros")[0].GetString());
    }
}
