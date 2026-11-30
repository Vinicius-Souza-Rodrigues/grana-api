using Grana.Domain.Notificacoes;

namespace Domain.Models;

public sealed class RefreshToken
{
    private RefreshToken()
    {
    }

    private RefreshToken(Guid idUsuario, string tokenHash, DateTime agora)
    {
        Id = Guid.NewGuid();
        IdUsuario = idUsuario;
        TokenHash = tokenHash;
        CriadoEm = agora;
        ExpiraEm = agora.AddDays(ValidadeEmDias);
    }

    public Guid Id { get; private set; }
    public Guid IdUsuario { get; private set; }
    public string TokenHash { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime ExpiraEm { get; private set; }
    public DateTime? RevogadoEm { get; private set; }
    public bool EstaRevogado => RevogadoEm is not null;

    public const int ValidadeEmDias = 7;
    public const int TamanhoHash = 64;
    public const string MensagemInvalido = "Refresh token inválido ou expirado.";
    public const string MensagemObrigatorio = "O refresh token é obrigatório.";

    public static RefreshToken CriacaoRefreshToken(Guid idUsuario, string tokenHash, DateTime agora)
        => new(idUsuario, tokenHash, agora);

    public static void ValidarValorInformado(string valor, Notificacao notificacao)
    {
        if (string.IsNullOrWhiteSpace(valor))
            notificacao.Adicionar(MensagemObrigatorio);
    }

    public static void ValidarUso(RefreshToken refreshToken, DateTime agora, Notificacao notificacao)
    {
        if (refreshToken is null || refreshToken.EstaRevogado || agora >= refreshToken.ExpiraEm)
            notificacao.AdicionarNaoAutorizado(MensagemInvalido);
    }

    public void Revogar(DateTime agora)
    {
        if (!EstaRevogado)
            RevogadoEm = agora;
    }
}
