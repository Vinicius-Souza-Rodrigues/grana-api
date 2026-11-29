using System.Globalization;
using System.Text;
using Domain.Enums;
using Domain.Models;

namespace Grana.Api.Exportacao;

public static class ExtratoCsv
{
    public const string TipoConteudo = "text/csv";

    private const char Separador = ';';
    private const string QuebraDeLinha = "\r\n";
    private const string Cabecalho = "Data;Tipo;Descrição;Valor;Saldo após";

    private static readonly NumberFormatInfo FormatoDecimal = new() { NumberDecimalSeparator = ",", NegativeSign = "-" };
    private static readonly char[] CaracteresQueExigemAspas = [Separador, '"', '\r', '\n'];
    private static readonly char[] InicioDeFormula = ['=', '+', '-', '@'];

    public static byte[] Gerar(ExtratoConta extrato)
    {
        var csv = new StringBuilder();

        csv.Append(Cabecalho).Append(QuebraDeLinha);

        foreach (var movimentacao in extrato.Movimentacoes)
        {
            csv.Append(movimentacao.Data.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)).Append(Separador)
                .Append(DescreverTipo(movimentacao.Tipo)).Append(Separador)
                .Append(Escapar(movimentacao.Descricao)).Append(Separador)
                .Append(FormatarValor(movimentacao.ValorComSinal)).Append(Separador)
                .Append(FormatarValor(movimentacao.SaldoApos)).Append(QuebraDeLinha);
        }

        return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }

    public static string NomeArquivo(ExtratoConta extrato)
        => $"extrato-{extrato.DataInicio:yyyy-MM-dd}-a-{extrato.DataFim:yyyy-MM-dd}.csv";

    private static string FormatarValor(decimal valor) => valor.ToString("0.00", FormatoDecimal);

    private static string DescreverTipo(TipoMovimentacaoEnum tipo)
    {
        switch (tipo)
        {
            case TipoMovimentacaoEnum.Receita:
                return "Receita";
            case TipoMovimentacaoEnum.Despesa:
                return "Despesa";
            case TipoMovimentacaoEnum.TransferenciaEnviada:
                return "Transferência enviada";
            default:
                return "Transferência recebida";
        }
    }

    private static string Escapar(string texto)
    {
        if (string.IsNullOrEmpty(texto))
            return string.Empty;

        if (InicioDeFormula.Contains(texto[0]))
            texto = "'" + texto;

        if (texto.IndexOfAny(CaracteresQueExigemAspas) < 0)
            return texto;

        return "\"" + texto.Replace("\"", "\"\"") + "\"";
    }
}
