using Grana.Domain.Notificacoes;

namespace Domain.Models;

public sealed class Recorrencia
{
    private Recorrencia()
    {
    }

    private Recorrencia(Conta conta, Categoria categoria, decimal valor, int diaDoMes, DateOnly dataInicio, string descricao)
    {
        Id = Guid.NewGuid();
        IdUsuario = conta.IdUsuario;
        IdConta = conta.Id;
        Conta = conta;
        IdCategoria = categoria.Id;
        Categoria = categoria;
        Valor = valor;
        DiaDoMes = diaDoMes;
        DataInicio = dataInicio;
        Descricao = descricao;
        Ativa = true;
        CriadoEm = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid IdUsuario { get; private set; }
    public Guid IdConta { get; private set; }
    public Conta Conta { get; private set; }
    public Guid IdCategoria { get; private set; }
    public Categoria Categoria { get; private set; }
    public decimal Valor { get; private set; }
    public int DiaDoMes { get; private set; }
    public DateOnly DataInicio { get; private set; }
    public string Descricao { get; private set; }
    public bool Ativa { get; private set; }
    public DateOnly? UltimaDataGerada { get; private set; }
    public DateTime CriadoEm { get; private set; }

    public const int DiaMinimo = 1;
    public const int DiaMaximo = 31;

    public static Recorrencia CriacaoRecorrencia(Conta conta, Categoria categoria, decimal valor, int diaDoMes, DateOnly dataInicio, string descricao, Notificacao notificacao)
    {
        descricao = descricao?.Trim();

        if (string.IsNullOrEmpty(descricao))
            descricao = null;

        if (conta is null)
            notificacao.Adicionar("A conta da recorrência é obrigatória.");
        else
            conta.ValidarContaAtiva(notificacao);

        if (categoria is null)
            notificacao.Adicionar("A categoria da recorrência é obrigatória.");

        if (valor <= 0)
            notificacao.Adicionar("O valor deve ser maior que zero.");

        if (valor != decimal.Round(valor, 2))
            notificacao.Adicionar("O valor possui mais que duas casas decimais.");

        if (diaDoMes < DiaMinimo || diaDoMes > DiaMaximo)
            notificacao.Adicionar("O dia do mês deve estar entre 1 e 31.");

        if (dataInicio == default)
            notificacao.Adicionar("A data de início é obrigatória.");

        if (descricao is not null && descricao.Length > Lancamento.TamanhoMaximoDescricao)
            notificacao.Adicionar("A descrição não pode ter mais que 100 caracteres.");

        if (notificacao.TemNotificacoes)
            return null;

        return new Recorrencia(conta, categoria, valor, diaDoMes, dataInicio, descricao);
    }

    public DateOnly DataNoMes(int ano, int mes)
    {
        var dia = Math.Min(DiaDoMes, DateTime.DaysInMonth(ano, mes));

        return new DateOnly(ano, mes, dia);
    }

    public DateOnly? ProximaDataVencida(DateOnly hoje)
    {
        if (!Ativa)
            return null;

        DateOnly data;

        if (UltimaDataGerada is null)
        {
            data = DataNoMes(DataInicio.Year, DataInicio.Month);

            if (data < DataInicio)
                data = ProximoMes(data);
        }
        else
        {
            data = ProximoMes(UltimaDataGerada.Value);
        }

        if (data > hoje)
            return null;

        return data;
    }

    public Lancamento GerarProximoLancamento(DateOnly hoje, Notificacao notificacao)
    {
        var data = ProximaDataVencida(hoje);

        if (data is null)
            return null;

        var lancamento = Lancamento.CriacaoLancamentoRecorrente(this, data.Value, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        Conta.ValidarContaAtiva(notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        Conta.AplicarLancamento(lancamento, notificacao);

        if (notificacao.TemNotificacoes)
            return null;

        UltimaDataGerada = data;

        return lancamento;
    }

    public void Cancelar(Notificacao notificacao)
    {
        if (!Ativa)
            notificacao.Adicionar("A recorrência já está cancelada.");

        if (notificacao.TemNotificacoes)
            return;

        Ativa = false;
    }

    private DateOnly ProximoMes(DateOnly data)
    {
        var mesSeguinte = data.AddMonths(1);

        return DataNoMes(mesSeguinte.Year, mesSeguinte.Month);
    }
}
