using Domain.Models;

namespace Application.Interfaces;

public interface IGeradorToken
{
    TokenAcesso Gerar(Usuario usuario);

    string GerarRefreshToken();

    string CalcularHashRefreshToken(string refreshToken);
}
