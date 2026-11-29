using System.Globalization;
using System.Text.Json;
using System.Threading.RateLimiting;
using Domain.Models;
using Microsoft.AspNetCore.RateLimiting;

namespace Grana.Api.LimiteRequisicoes;

public static class LimiteRequisicoesExtensions
{
    public const string PoliticaLogin = "login";
    public const string PoliticaRegistro = "registro";
    public const string ChaveEmail = "LimiteRequisicoes:Email";

    private const string Secao = "LimiteRequisicoes";
    private const string SemIp = "sem-ip";
    private const int LimitePadrao = 5;
    private const int JanelaPadraoEmSegundos = 60;

    public static IServiceCollection AdicionarLimiteRequisicoes(this IServiceCollection services, IConfiguration configuration)
    {
        var login = LerConfiguracao(configuration, "Login");
        var registro = LerConfiguracao(configuration, "Registro");

        services.AddRateLimiter(opcoes =>
        {
            opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opcoes.OnRejected = ResponderLimiteExcedido;
            opcoes.AddPolicy(PoliticaLogin, contexto => RateLimitPartition.GetFixedWindowLimiter(ChaveLogin(contexto), _ => CriarOpcoes(login)));
            opcoes.AddPolicy(PoliticaRegistro, contexto => RateLimitPartition.GetFixedWindowLimiter(ObterIp(contexto), _ => CriarOpcoes(registro)));
        });

        return services;
    }

    public static WebApplication UsarLimiteRequisicoes(this WebApplication app)
    {
        app.Use(async (contexto, proximo) =>
        {
            await GuardarEmailDoLogin(contexto);
            await proximo(contexto);
        });
        app.UseRateLimiter();

        return app;
    }

    public static async Task GuardarEmailDoLogin(HttpContext contexto)
    {
        var politica = contexto.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

        if (politica != PoliticaLogin)
            return;

        contexto.Request.EnableBuffering();

        try
        {
            using var json = await JsonDocument.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted);

            if (json.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var propriedade in json.RootElement.EnumerateObject())
                {
                    if (string.Equals(propriedade.Name, "email", StringComparison.OrdinalIgnoreCase) && propriedade.Value.ValueKind == JsonValueKind.String)
                        contexto.Items[ChaveEmail] = Usuario.NormalizarEmail(propriedade.Value.GetString());
                }
            }
        }
        catch (JsonException)
        {
        }

        contexto.Request.Body.Position = 0;
    }

    public static string ChaveLogin(HttpContext contexto)
        => $"{ObterIp(contexto)}|{contexto.Items[ChaveEmail] as string}";

    public static string ObterIp(HttpContext contexto)
        => contexto.Connection.RemoteIpAddress?.ToString() ?? SemIp;

    public static async ValueTask ResponderLimiteExcedido(OnRejectedContext contexto, CancellationToken cancellationToken)
    {
        var resposta = contexto.HttpContext.Response;
        var mensagem = "Muitas tentativas. Tente novamente mais tarde.";

        if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
        {
            var segundos = Math.Max(1, (int)Math.Ceiling(espera.TotalSeconds));

            resposta.Headers.RetryAfter = segundos.ToString(CultureInfo.InvariantCulture);
            mensagem = $"Muitas tentativas. Tente novamente em {segundos} segundos.";
        }

        resposta.StatusCode = StatusCodes.Status429TooManyRequests;

        await resposta.WriteAsJsonAsync(new
        {
            codigo = StatusCodes.Status429TooManyRequests,
            mensagem = "Não foi possível concluir a operação.",
            erros = new[] { mensagem }
        }, cancellationToken);
    }

    private static (int Limite, TimeSpan Janela) LerConfiguracao(IConfiguration configuration, string politica)
    {
        var limite = configuration.GetValue($"{Secao}:{politica}:Limite", LimitePadrao);
        var janela = configuration.GetValue($"{Secao}:{politica}:JanelaEmSegundos", JanelaPadraoEmSegundos);

        return (limite, TimeSpan.FromSeconds(janela));
    }

    private static FixedWindowRateLimiterOptions CriarOpcoes((int Limite, TimeSpan Janela) configuracao)
        => new()
        {
            PermitLimit = configuracao.Limite,
            Window = configuracao.Janela,
            QueueLimit = 0,
            AutoReplenishment = true
        };
}
