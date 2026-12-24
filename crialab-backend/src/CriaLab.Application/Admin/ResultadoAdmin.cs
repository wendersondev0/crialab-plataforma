namespace CriaLab.Application.Admin;

public sealed record ResultadoAdmin(bool Encontrado, IReadOnlyList<string> Erros)
{
    public static ResultadoAdmin Feito { get; } = new(true, []);

    public static ResultadoAdmin Ausente { get; } = new(false, []);

    public static ResultadoAdmin Invalido(params string[] erros) => new(true, erros);
}
