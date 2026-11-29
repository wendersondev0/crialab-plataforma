using CriaLab.Domain.Status;

namespace CriaLab.Domain.Calculos;

public sealed record OrcamentoAviso(string Titulo, string Status, DateTime CriadoEm);

public sealed record PedidoAviso(string Status, DateTime CriadoEm);

public sealed record PerguntaAviso(string Autor, string Resposta, DateTime CriadoEm);

public sealed record AvisoTopo(string Texto, string Href);

public static class NotificacoesTopo
{
    public static IReadOnlyList<AvisoTopo> Montar(
        IEnumerable<OrcamentoAviso> orcamentos,
        IEnumerable<PedidoAviso> pedidos,
        IEnumerable<PerguntaAviso> perguntas,
        string? nomeCompleto)
    {
        var itens = new List<AvisoTopo>();
        foreach (var orcamento in orcamentos.Where(x => x.Status == StatusOrcamento.Respondido).OrderByDescending(x => x.CriadoEm).Take(4))
            itens.Add(new AvisoTopo("Orçamento respondido: " + orcamento.Titulo, "/conta/orcamentos"));
        foreach (var pedido in pedidos.Where(x => x.Status is StatusPedido.AguardandoPagamento or StatusPedido.Pago).OrderByDescending(x => x.CriadoEm).Take(4))
            itens.Add(new AvisoTopo(pedido.Status == StatusPedido.Pago ? "Pedido pago" : "Pedido aguardando pagamento", "/conta/pedidos"));
        if (!string.IsNullOrWhiteSpace(nomeCompleto))
        {
            foreach (var _ in perguntas.Where(x => x.Autor == nomeCompleto && x.Resposta != "").OrderByDescending(x => x.CriadoEm).Take(3))
                itens.Add(new AvisoTopo("Sua pergunta foi respondida", "/conta/perguntas"));
        }

        return itens.Take(6).ToList();
    }
}
