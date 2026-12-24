using System.Text.RegularExpressions;

namespace CriaLab.Domain.Calculos;

public static partial class RegrasMarketing
{
    public const string CodigoPadrao = "OFICINA10";
    public const decimal PercentualPadrao = 0.1m;
    private const decimal PercentualMaximo = 90m;

    public static string Codigo(string? codigo)
    {
        var limpo = (codigo ?? "").Trim().ToUpperInvariant().Replace(" ", "");
        return limpo.Length == 0 ? CodigoPadrao : limpo;
    }

    public static decimal Fracao(decimal percentual) =>
        Math.Round(Math.Clamp(percentual, 0m, PercentualMaximo) / 100m, 4);

    public static bool UrlValida(string url) =>
        url.Length == 0
        || (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));

    public static bool LogoValida(string logo) => LogoPermitida().IsMatch(logo);

    [GeneratedRegex(@"^parceiros/[\w-]+\.(png|jpe?g|webp|gif)$", RegexOptions.IgnoreCase)]
    private static partial Regex LogoPermitida();
}
