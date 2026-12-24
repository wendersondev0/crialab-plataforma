using CriaLab.Domain.Status;

namespace CriaLab.Domain.Calculos;

public static class DisponibilidadeCheckout
{
    public const string ModalidadeComEstoque = "pronta-entrega";
    public const int QuantidadeMaxima = 999;

    public sealed record Peca(string Id, string Titulo, string Situacao, string ModalidadeId, int Estoque);

    public static bool ControlaEstoque(string modalidadeId) =>
        string.Equals(modalidadeId, ModalidadeComEstoque, StringComparison.OrdinalIgnoreCase);

    public static bool QuantidadeValida(int quantidade) => quantidade is > 0 and <= QuantidadeMaxima;

    public static IReadOnlyList<string> Conferir(IEnumerable<(Peca Peca, int Quantidade)> itens)
    {
        var erros = new List<string>();
        foreach (var grupo in itens.GroupBy(item => item.Peca.Id))
        {
            var peca = grupo.First().Peca;
            if (peca.Situacao == StatusProduto.Pausado)
            {
                erros.Add($"{peca.Titulo} não está mais à venda.");
                continue;
            }

            if (grupo.Any(item => !QuantidadeValida(item.Quantidade)))
            {
                erros.Add($"Informe uma quantidade válida para {peca.Titulo}.");
                continue;
            }

            if (ControlaEstoque(peca.ModalidadeId) && grupo.Sum(item => item.Quantidade) > peca.Estoque)
                erros.Add(SemEstoque(peca.Titulo, peca.Estoque));
        }

        return erros;
    }

    public static string SemEstoque(string titulo, int estoque) =>
        estoque > 0 ? $"{titulo} tem só {estoque} em estoque." : $"{titulo} está sem estoque.";
}
