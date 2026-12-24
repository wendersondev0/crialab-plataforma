using CriaLab.Domain.Entidades;

namespace CriaLab.Domain.Calculos;

public static class PatrimonioCalculo
{
    public const string Filamento = "filamento";
    public const string Embalagem = "embalagem";

    public static bool EhImpressora(Maquina maquina) => maquina.Categoria is "impressora" or "impressora-tinta";

    public static decimal SaldoDe(EstoqueInsumo item)
    {
        if (item.Cores.Count > 0)
            return item.Cores.Sum(cor => cor.Saldo);
        return item.Variantes.Count > 0 ? item.Variantes.Sum(variante => variante.Saldo) : item.Saldo;
    }

    public static bool AbaixoDoMinimo(EstoqueInsumo item) => SaldoDe(item) <= item.Minimo;

    public static decimal Ajustar(decimal saldo, decimal delta) =>
        Math.Max(0, Math.Round((saldo + delta) * 10m, MidpointRounding.AwayFromZero) / 10m);

    public static string NomeCategoria(string? categoria) => categoria switch
    {
        "impressora" => "Impressora 3D",
        "impressora-tinta" => "Impressora tinta",
        "secador" => "Secador",
        "ferramenta" => "Ferramenta",
        "acessorio" => "Acessório",
        Filamento => "Filamento",
        Embalagem => "Embalagens",
        "acabamento" => "Acabamento",
        "eletronico" => "Elétrico / LED",
        "ferragem" => "Ferragem",
        _ => string.IsNullOrWhiteSpace(categoria) || categoria == "equipamento" ? "Equipamento" : categoria
    };
}
