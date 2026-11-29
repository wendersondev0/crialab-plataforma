using CriaLab.Domain.Calculos;

namespace CriaLab.Domain.Tests;

public class NotificacoesTopoTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Junta_orcamento_pedido_e_pergunta_na_ordem_do_razor()
    {
        var avisos = NotificacoesTopo.Montar(
            [new OrcamentoAviso("Texto gravado", "aguardando", Base.AddDays(2)), new OrcamentoAviso("Peça Cria", "respondido", Base)],
            [new PedidoAviso("entregue", Base.AddDays(3)), new PedidoAviso("pago", Base.AddDays(1)), new PedidoAviso("aguardando pagamento", Base.AddDays(4))],
            [new PerguntaAviso("Ana Silva", "", Base.AddDays(5)), new PerguntaAviso("Ana Silva", "Sim", Base)],
            "Ana Silva");

        Assert.Equal(
            [
                "Orçamento respondido: Peça Cria",
                "Pedido aguardando pagamento",
                "Pedido pago",
                "Sua pergunta foi respondida"
            ],
            avisos.Select(x => x.Texto).ToArray());
        Assert.Equal(["/conta/orcamentos", "/conta/pedidos", "/conta/pedidos", "/conta/perguntas"], avisos.Select(x => x.Href).ToArray());
    }

    [Fact]
    public void Sem_nome_nao_avisa_pergunta_e_corta_em_seis()
    {
        var orcamentos = Enumerable.Range(0, 5).Select(i => new OrcamentoAviso("O" + i, "respondido", Base.AddDays(i))).ToArray();
        var pedidos = Enumerable.Range(0, 4).Select(i => new PedidoAviso("pago", Base.AddDays(10 + i))).ToArray();
        var perguntas = new[] { new PerguntaAviso("Ana", "ok", Base) };

        var avisos = NotificacoesTopo.Montar(orcamentos, pedidos, perguntas, "  ");

        Assert.Equal(6, avisos.Count);
        Assert.Equal("Orçamento respondido: O4", avisos[0].Texto);
        Assert.Equal("Pedido pago", avisos[4].Texto);
        Assert.DoesNotContain(avisos, x => x.Texto == "Sua pergunta foi respondida");
    }
}
