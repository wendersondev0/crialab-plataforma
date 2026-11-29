namespace CriaLab.Domain.Calculos;

public static class IdSolicitacao
{
    public static string? Visivel(string? atividade, string? rastreio)
    {
        var id = string.IsNullOrEmpty(atividade) ? rastreio : atividade;
        return string.IsNullOrEmpty(id) ? null : id;
    }
}
