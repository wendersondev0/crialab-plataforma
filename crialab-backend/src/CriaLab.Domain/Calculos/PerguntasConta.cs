namespace CriaLab.Domain.Calculos;

public static class PerguntasConta
{
    public static string NormalizarFiltro(string? filtro) =>
        filtro is "aguardando" or "respondidas" ? filtro : "todas";

    public static bool Aguardando(string? resposta) => string.IsNullOrWhiteSpace(resposta);

    public static bool EntraNoFiltro(string? resposta, string filtro) => filtro switch
    {
        "aguardando" => Aguardando(resposta),
        "respondidas" => !Aguardando(resposta),
        _ => true
    };
}
