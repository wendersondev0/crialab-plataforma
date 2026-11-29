using CriaLab.Domain.Calculos;
using CriaLab.Domain.Status;

namespace CriaLab.Domain.Tests;

public class PedidosContaTests
{
    [Theory]
    [InlineData("aguardando pagamento", "abertos", true)]
    [InlineData("novo", "abertos", true)]
    [InlineData("pago", "abertos", false)]
    [InlineData("pago", "andamento", true)]
    [InlineData("enviado", "andamento", true)]
    [InlineData("em produção", "andamento", false)]
    [InlineData("entregue", "entregues", true)]
    [InlineData("cancelado", "encerrados", true)]
    [InlineData("devolvido", "encerrados", true)]
    [InlineData("em produção", "todos", true)]
    public void Filtro_separa_os_status_como_no_razor(string status, string filtro, bool entra)
    {
        Assert.Equal(entra, PedidosConta.EntraNoFiltro(status, filtro));
    }

    [Fact]
    public void Acoes_so_mudam_os_status_permitidos()
    {
        Assert.Equal(StatusPedido.Pago, PedidosConta.Proximo(StatusPedido.Novo, "pagar"));
        Assert.Equal(StatusPedido.Pago, PedidosConta.Proximo(StatusPedido.AguardandoPagamento, "pagar"));
        Assert.Null(PedidosConta.Proximo(StatusPedido.Pago, "pagar"));
        Assert.Equal(StatusPedido.Cancelado, PedidosConta.Proximo(StatusPedido.AguardandoPagamento, "cancelar"));
        Assert.Null(PedidosConta.Proximo(StatusPedido.Entregue, "cancelar"));
        Assert.Equal(StatusPedido.Devolvido, PedidosConta.Proximo(StatusPedido.Entregue, "devolver"));
        Assert.Null(PedidosConta.Proximo(StatusPedido.Pago, "devolver"));
        Assert.Equal("todos", PedidosConta.NormalizarFiltro("outra"));
    }
}
