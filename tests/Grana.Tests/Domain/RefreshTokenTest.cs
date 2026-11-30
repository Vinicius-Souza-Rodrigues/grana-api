using Domain.Enums;
using Domain.Models;
using Grana.Domain.Notificacoes;

namespace Tests.Domain;

public sealed class RefreshTokenTest
{
    private static readonly DateTime Agora = new(2026, 11, 20, 14, 32, 10, DateTimeKind.Utc);

    private readonly Notificacao _notificacao = new();

    private static RefreshToken NovoRefreshToken() => RefreshToken.CriacaoRefreshToken(Guid.NewGuid(), "hash", Agora);

    [Fact]
    public void RefreshTokenValeSeteDias()
    {
        var refreshToken = NovoRefreshToken();

        Assert.Equal(Agora, refreshToken.CriadoEm);
        Assert.Equal(Agora.AddDays(7), refreshToken.ExpiraEm);
        Assert.False(refreshToken.EstaRevogado);
    }

    [Fact]
    public void RefreshTokenAtivoENoPrazoPodeSerUsado()
    {
        RefreshToken.ValidarUso(NovoRefreshToken(), Agora.AddDays(7).AddSeconds(-1), _notificacao);

        Assert.False(_notificacao.TemNotificacoes);
    }

    [Fact]
    public void RefreshTokenExpiradoNaoPodeSerUsado()
    {
        RefreshToken.ValidarUso(NovoRefreshToken(), Agora.AddDays(7), _notificacao);

        Assert.Equal("Refresh token inválido ou expirado.", Assert.Single(_notificacao.Notificacoes));
        Assert.Equal(TipoNotificacaoEnum.NaoAutorizado, _notificacao.Tipo);
    }

    [Fact]
    public void RefreshTokenRevogadoNaoPodeSerUsado()
    {
        var refreshToken = NovoRefreshToken();
        refreshToken.Revogar(Agora);

        RefreshToken.ValidarUso(refreshToken, Agora, _notificacao);

        Assert.True(_notificacao.TemNotificacoes);
    }

    [Fact]
    public void RefreshTokenInexistenteNaoPodeSerUsado()
    {
        RefreshToken.ValidarUso(null, Agora, _notificacao);

        Assert.Equal("Refresh token inválido ou expirado.", Assert.Single(_notificacao.Notificacoes));
    }

    [Fact]
    public void RevogarDeNovoMantemAPrimeiraData()
    {
        var refreshToken = NovoRefreshToken();

        refreshToken.Revogar(Agora.AddHours(1));
        refreshToken.Revogar(Agora.AddHours(2));

        Assert.Equal(Agora.AddHours(1), refreshToken.RevogadoEm);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValorVazioEhObrigatorio(string valor)
    {
        RefreshToken.ValidarValorInformado(valor, _notificacao);

        Assert.Equal("O refresh token é obrigatório.", Assert.Single(_notificacao.Notificacoes));
        Assert.Equal(TipoNotificacaoEnum.Validacao, _notificacao.Tipo);
    }
}
