using CriaLab.Domain.Status;

namespace CriaLab.Domain.Calculos;

public static class OrcamentosConta
{
    public static bool Aberto(string status) =>
        status is StatusOrcamento.Respondido or StatusOrcamento.Aguardando;

    public static string NormalizarFiltro(string? filtro) =>
        filtro is "abertos" or "aceitos" or "recusados" ? filtro : "todos";

    public static bool EntraNoFiltro(string status, string filtro) => filtro switch
    {
        "abertos" => Aberto(status),
        "aceitos" => status == StatusOrcamento.Aceito,
        "recusados" => status == StatusOrcamento.Recusado,
        _ => true
    };

    public static bool PodeAceitar(string status, decimal? valor) =>
        status == StatusOrcamento.Respondido && valor.HasValue;

    public static bool PodeRecusar(string status) => status == StatusOrcamento.Respondido;
}
