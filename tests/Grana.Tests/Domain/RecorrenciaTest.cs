using Domain.Enums;
using Domain.Models;
using Grana.Domain.Notificacoes;
using Tests.Shared;

namespace Tests.Domain;

public sealed class RecorrenciaTest
{
    private readonly Notificacao _notificacao = new();

    private static Conta NovaConta(decimal saldo)
        => Conta.CriacaoConta(UsuarioDeTeste.Id, "Nubank", TipoContaEnum.Corrente, saldo, new Notificacao());

    private static Categoria NovaCategoria(TipoCategoriaEnum tipo = TipoCategoriaEnum.Despesa)
        => Categoria.CriacaoCategoria(UsuarioDeTeste.Id, "Aluguel", tipo, null, new Notificacao());

    private static Recorrencia NovaRecorrencia(int diaDoMes, DateOnly dataInicio, decimal saldo = 10000m, decimal valor = 100m)
        => Recorrencia.CriacaoRecorrencia(NovaConta(saldo), NovaCategoria(), valor, diaDoMes, dataInicio, "Aluguel", new Notificacao());

    [Fact]
    public void CriarRecorrenciaValida()
    {
        var conta = NovaConta(100m);

        var recorrencia = Recorrencia.CriacaoRecorrencia(conta, NovaCategoria(), 1800m, 5, new DateOnly(2026, 1, 1), "  Aluguel  ", _notificacao);

        Assert.False(_notificacao.TemNotificacoes);
        Assert.Equal(UsuarioDeTeste.Id, recorrencia.IdUsuario);
        Assert.Equal(conta.Id, recorrencia.IdConta);
        Assert.Equal("Aluguel", recorrencia.Descricao);
        Assert.True(recorrencia.Ativa);
        Assert.Null(recorrencia.UltimaDataGerada);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void DiaDoMesForaDe1A31(int diaDoMes)
    {
        var recorrencia = Recorrencia.CriacaoRecorrencia(NovaConta(100m), NovaCategoria(), 100m, diaDoMes, new DateOnly(2026, 1, 1), null, _notificacao);

        Assert.Null(recorrencia);
        Assert.Contains("O dia do mês deve estar entre 1 e 31.", _notificacao.Notificacoes);
    }

    [Fact]
    public void DadosInvalidosGeramTodasAsNotificacoes()
    {
        var recorrencia = Recorrencia.CriacaoRecorrencia(NovaConta(100m), NovaCategoria(), 10.555m, 5, default, new string('a', 101), _notificacao);

        Assert.Null(recorrencia);
        Assert.Contains("O valor possui mais que duas casas decimais.", _notificacao.Notificacoes);
        Assert.Contains("A data de início é obrigatória.", _notificacao.Notificacoes);
        Assert.Contains("A descrição não pode ter mais que 100 caracteres.", _notificacao.Notificacoes);
    }

    [Fact]
    public void ValorZeroNaoCriaRecorrencia()
    {
        Recorrencia.CriacaoRecorrencia(NovaConta(100m), NovaCategoria(), 0m, 5, new DateOnly(2026, 1, 1), null, _notificacao);

        Assert.Contains("O valor deve ser maior que zero.", _notificacao.Notificacoes);
    }

    [Fact]
    public void ContaInativaNaoCriaRecorrencia()
    {
        var conta = NovaConta(0m);
        conta.Desativar(new Notificacao());

        var recorrencia = Recorrencia.CriacaoRecorrencia(conta, NovaCategoria(), 100m, 5, new DateOnly(2026, 1, 1), null, _notificacao);

        Assert.Null(recorrencia);
        Assert.True(_notificacao.TemNotificacoes);
    }

    [Theory]
    [InlineData(31, 2026, 2, 28)]
    [InlineData(31, 2024, 2, 29)]
    [InlineData(31, 2026, 4, 30)]
    [InlineData(30, 2026, 2, 28)]
    [InlineData(5, 2026, 2, 5)]
    [InlineData(31, 2026, 1, 31)]
    public void DataNoMesUsaOUltimoDiaQuandoOMesEhMaisCurto(int diaDoMes, int ano, int mes, int diaEsperado)
    {
        var recorrencia = NovaRecorrencia(diaDoMes, new DateOnly(2024, 1, 1));

        Assert.Equal(new DateOnly(ano, mes, diaEsperado), recorrencia.DataNoMes(ano, mes));
    }

    [Fact]
    public void PrimeiraDataEhNoMesDoInicioQuandoODiaAindaNaoPassou()
    {
        var recorrencia = NovaRecorrencia(10, new DateOnly(2026, 3, 5));

        Assert.Equal(new DateOnly(2026, 3, 10), recorrencia.ProximaDataVencida(new DateOnly(2026, 6, 1)));
    }

    [Fact]
    public void PrimeiraDataPulaParaOMesSeguinteQuandoODiaJaPassouNoInicio()
    {
        var recorrencia = NovaRecorrencia(5, new DateOnly(2026, 3, 20));

        Assert.Equal(new DateOnly(2026, 4, 5), recorrencia.ProximaDataVencida(new DateOnly(2026, 6, 1)));
    }

    [Fact]
    public void NaoHaDataVencidaAntesDoDia()
    {
        var recorrencia = NovaRecorrencia(5, new DateOnly(2026, 3, 1));

        Assert.Null(recorrencia.ProximaDataVencida(new DateOnly(2026, 3, 4)));
        Assert.Equal(new DateOnly(2026, 3, 5), recorrencia.ProximaDataVencida(new DateOnly(2026, 3, 5)));
    }

    [Fact]
    public void GerarLancamentosEmSequenciaRecuperaOsMesesAtrasados()
    {
        var recorrencia = NovaRecorrencia(31, new DateOnly(2026, 1, 1));
        var hoje = new DateOnly(2026, 4, 30);
        var datas = new List<DateOnly>();

        var lancamento = recorrencia.GerarProximoLancamento(hoje, _notificacao);

        while (lancamento is not null)
        {
            datas.Add(lancamento.Data);
            lancamento = recorrencia.GerarProximoLancamento(hoje, _notificacao);
        }

        Assert.False(_notificacao.TemNotificacoes);
        Assert.Equal([new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30)], datas);
        Assert.Equal(new DateOnly(2026, 4, 30), recorrencia.UltimaDataGerada);
    }

    [Fact]
    public void GerarLancamentoAplicaNoSaldoEVinculaARecorrencia()
    {
        var recorrencia = NovaRecorrencia(5, new DateOnly(2026, 3, 1), saldo: 1000m, valor: 300m);

        var lancamento = recorrencia.GerarProximoLancamento(new DateOnly(2026, 3, 5), _notificacao);

        Assert.Equal(recorrencia.Id, lancamento.IdRecorrencia);
        Assert.Equal(UsuarioDeTeste.Id, lancamento.IdUsuario);
        Assert.Equal(TipoCategoriaEnum.Despesa, lancamento.TipoLancamento);
        Assert.Equal("Aluguel", lancamento.Descricao);
        Assert.Equal(700m, recorrencia.Conta.Saldo);
    }

    [Fact]
    public void SemSaldoNaoGeraENaoAvancaAData()
    {
        var recorrencia = NovaRecorrencia(5, new DateOnly(2026, 3, 1), saldo: 50m, valor: 100m);

        var lancamento = recorrencia.GerarProximoLancamento(new DateOnly(2026, 3, 5), _notificacao);

        Assert.Null(lancamento);
        Assert.Contains("Saldo insuficiente.", _notificacao.Notificacoes);
        Assert.Null(recorrencia.UltimaDataGerada);
        Assert.Equal(50m, recorrencia.Conta.Saldo);
    }

    [Fact]
    public void SemSaldoGeraOMesmoMesQuandoOSaldoEntra()
    {
        var recorrencia = NovaRecorrencia(5, new DateOnly(2026, 3, 1), saldo: 50m, valor: 100m);
        recorrencia.GerarProximoLancamento(new DateOnly(2026, 3, 5), new Notificacao());

        recorrencia.Conta.Creditar(100m, new Notificacao());
        var lancamento = recorrencia.GerarProximoLancamento(new DateOnly(2026, 3, 6), _notificacao);

        Assert.Equal(new DateOnly(2026, 3, 5), lancamento.Data);
        Assert.Equal(50m, recorrencia.Conta.Saldo);
    }

    [Fact]
    public void RecorrenciaCanceladaNaoGera()
    {
        var recorrencia = NovaRecorrencia(5, new DateOnly(2026, 3, 1));

        recorrencia.Cancelar(_notificacao);

        Assert.False(recorrencia.Ativa);
        Assert.Null(recorrencia.GerarProximoLancamento(new DateOnly(2026, 6, 1), _notificacao));
        Assert.False(_notificacao.TemNotificacoes);
    }

    [Fact]
    public void CancelarRecorrenciaJaCancelada()
    {
        var recorrencia = NovaRecorrencia(5, new DateOnly(2026, 3, 1));
        recorrencia.Cancelar(new Notificacao());

        recorrencia.Cancelar(_notificacao);

        Assert.Equal("A recorrência já está cancelada.", Assert.Single(_notificacao.Notificacoes));
    }
}
