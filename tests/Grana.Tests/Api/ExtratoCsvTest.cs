using System.Text;
using Domain.Enums;
using Domain.Models;
using Grana.Api.Exportacao;
using Grana.Domain.Notificacoes;
using Tests.Shared;

namespace Tests.Api;

public sealed class ExtratoCsvTest
{
    private const string Cabecalho = "Data;Tipo;Descrição;Valor;Saldo após";

    private static readonly DateOnly Inicio = new(2026, 3, 1);
    private static readonly DateOnly Fim = new(2026, 3, 31);

    private readonly Conta _conta = Conta.CriacaoConta(UsuarioDeTeste.Id, "Nubank", TipoContaEnum.Corrente, 1000m, new Notificacao());
    private readonly Conta _inter = Conta.CriacaoConta(UsuarioDeTeste.Id, "Inter", TipoContaEnum.Corrente, 500m, new Notificacao());
    private readonly Categoria _salario = Categoria.CriacaoCategoria(UsuarioDeTeste.Id, "Salário", TipoCategoriaEnum.Receita, null, new Notificacao());
    private readonly Categoria _mercado = Categoria.CriacaoCategoria(UsuarioDeTeste.Id, "Mercado", TipoCategoriaEnum.Despesa, null, new Notificacao());

    private Lancamento NovoLancamento(Categoria categoria, decimal valor, DateOnly data, string descricao)
        => Lancamento.CriacaoLancamento(_conta, categoria, valor, data, descricao, new Notificacao());

    private ExtratoConta NovoExtrato(IReadOnlyList<Lancamento> lancamentos, IReadOnlyList<Transferencia> transferencias = null)
    {
        var extrato = ExtratoConta.CriarExtratoConta(_conta, Inicio, Fim, new Notificacao());
        extrato.Consolidar(lancamentos, transferencias ?? []);

        return extrato;
    }

    private static string[] LerLinhas(byte[] arquivo)
    {
        var texto = new UTF8Encoding(true).GetString(arquivo.AsSpan(3));

        return texto.Split("\r\n");
    }

    [Fact]
    public void ArquivoComecaComBomECabecalho()
    {
        var arquivo = ExtratoCsv.Gerar(NovoExtrato([]));

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, arquivo.Take(3).ToArray());
        Assert.Equal([Cabecalho, ""], LerLinhas(arquivo));
    }

    [Fact]
    public void CadaMovimentacaoViraUmaLinhaNoFormatoBrasileiro()
    {
        var transferencia = Transferencia.CriacaoTransferencia(_inter, _conta, 200m, new DateOnly(2026, 3, 15), "Reembolso", new Notificacao());
        var enviada = Transferencia.CriacaoTransferencia(_conta, _inter, 234.5m, new DateOnly(2026, 3, 20), "Reserva", new Notificacao());
        var lancamentos = new[]
        {
            NovoLancamento(_salario, 5000m, new DateOnly(2026, 3, 5), "Salário"),
            NovoLancamento(_mercado, 450.75m, new DateOnly(2026, 3, 10), "Feira"),
            NovoLancamento(_mercado, 100m, new DateOnly(2026, 2, 10), "Fora do período")
        };

        var linhas = LerLinhas(ExtratoCsv.Gerar(NovoExtrato(lancamentos, [transferencia, enviada])));

        Assert.Equal(
        [
            Cabecalho,
            "05/03/2026;Receita;Salário;5000,00;5900,00",
            "10/03/2026;Despesa;Feira;-450,75;5449,25",
            "15/03/2026;Transferência recebida;Reembolso;200,00;5649,25",
            "20/03/2026;Transferência enviada;Reserva;-234,50;5414,75",
            ""
        ], linhas);
    }

    [Fact]
    public void SaldoNegativoSaiComSinal()
    {
        var linhas = LerLinhas(ExtratoCsv.Gerar(NovoExtrato([NovoLancamento(_mercado, 1500m, new DateOnly(2026, 3, 5), "Aluguel")])));

        Assert.Equal("05/03/2026;Despesa;Aluguel;-1500,00;-500,00", linhas[1]);
    }

    [Fact]
    public void DescricaoComSeparadorOuAspasVaiEntreAspas()
    {
        var linhas = LerLinhas(ExtratoCsv.Gerar(NovoExtrato([NovoLancamento(_mercado, 10m, new DateOnly(2026, 3, 5), "Pão; leite e \"café\"")])));

        Assert.Equal("05/03/2026;Despesa;\"Pão; leite e \"\"café\"\"\";-10,00;990,00", linhas[1]);
    }

    [Theory]
    [InlineData("=SOMA(A1:A9)", "'=SOMA(A1:A9)")]
    [InlineData("+55 11 99999", "'+55 11 99999")]
    [InlineData("-desconto", "'-desconto")]
    [InlineData("@usuario", "'@usuario")]
    [InlineData("Mercado = feira", "Mercado = feira")]
    public void DescricaoQueComecaComoFormulaRecebeApostrofo(string descricao, string esperado)
    {
        var linhas = LerLinhas(ExtratoCsv.Gerar(NovoExtrato([NovoLancamento(_mercado, 10m, new DateOnly(2026, 3, 5), descricao)])));

        Assert.Equal(esperado, linhas[1].Split(';')[2]);
    }

    [Fact]
    public void DescricaoVaziaViraCampoVazio()
    {
        var linhas = LerLinhas(ExtratoCsv.Gerar(NovoExtrato([NovoLancamento(_mercado, 10m, new DateOnly(2026, 3, 5), null)])));

        Assert.Equal("05/03/2026;Despesa;;-10,00;990,00", linhas[1]);
    }

    [Fact]
    public void NomeDoArquivoTemOPeriodo()
    {
        Assert.Equal("extrato-2026-03-01-a-2026-03-31.csv", ExtratoCsv.NomeArquivo(NovoExtrato([])));
    }
}
