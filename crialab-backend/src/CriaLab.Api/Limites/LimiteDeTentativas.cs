using System.Threading.RateLimiting;

namespace CriaLab.Api.Limites;

public static class LimiteDeTentativas
{
    public const string Politica = "tentativas-por-ip";
    private const string ChaveConfiguracao = "Limites:TentativasPorMinuto";
    private const int PadraoPorMinuto = 20;
    private const string IpDesconhecido = "desconhecido";

    public static IServiceCollection AddLimiteDeTentativas(this IServiceCollection services, IConfiguration configuration) =>
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(Politica, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? IpDesconhecido,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = configuration.GetValue(ChaveConfiguracao, PadraoPorMinuto),
                    Window = TimeSpan.FromMinutes(1)
                }));
            options.OnRejected = async (contexto, cancelamento) =>
            {
                contexto.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await contexto.HttpContext.Response.WriteAsJsonAsync(
                    new { erros = new[] { "Muitas tentativas. Espere um minuto e tente de novo." } },
                    cancelamento);
            };
        });
}
