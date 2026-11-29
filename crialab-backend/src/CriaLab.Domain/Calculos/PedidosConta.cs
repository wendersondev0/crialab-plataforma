using CriaLab.Domain.Status;

namespace CriaLab.Domain.Calculos;

public static class PedidosConta
{
    public static bool Aberto(string status) =>
        status is StatusPedido.AguardandoPagamento or StatusPedido.Novo;

    public static string NormalizarFiltro(string? filtro) =>
        filtro is "abertos" or "andamento" or "entregues" or "encerrados" ? filtro : "todos";

    public static bool EntraNoFiltro(string status, string filtro) => filtro switch
    {
        "abertos" => Aberto(status),
        "andamento" => status is StatusPedido.Pago or StatusPedido.Enviado,
        "entregues" => status == StatusPedido.Entregue,
        "encerrados" => status is StatusPedido.Cancelado or StatusPedido.Devolvido,
        _ => true
    };

    public static string? Proximo(string status, string acao) => acao switch
    {
        "pagar" when Aberto(status) => StatusPedido.Pago,
        "cancelar" when Aberto(status) => StatusPedido.Cancelado,
        "devolver" when status == StatusPedido.Entregue => StatusPedido.Devolvido,
        _ => null
    };
}
