namespace Domain.Models;

public sealed record TokenAcesso(string Token, DateTime ExpiraEm)
{
    public const int ValidadeEmMinutos = 15;

    public string RefreshToken { get; init; }
    public DateTime RefreshTokenExpiraEm { get; init; }
}
