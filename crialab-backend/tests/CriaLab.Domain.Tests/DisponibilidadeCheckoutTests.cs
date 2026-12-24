using CriaLab.Domain.Calculos;

namespace CriaLab.Domain.Tests;

public class DisponibilidadeCheckoutTests
{
    private static readonly DisponibilidadeCheckout.Peca Pronta = new("a", "Vaso", "publicado", "pronta-entrega", 2);

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(1000)]
    public void Quantidade_fora_do_limite_e_recusada(int quantidade)
    {
        var erro = Assert.Single(DisponibilidadeCheckout.Conferir([(Pronta, quantidade)]));
        Assert.Equal("Informe uma quantidade válida para Vaso.", erro);
    }

    [Fact]
    public void Linhas_da_mesma_peca_somam_contra_o_estoque()
    {
        Assert.Empty(DisponibilidadeCheckout.Conferir([(Pronta, 1), (Pronta, 1)]));
        var erro = Assert.Single(DisponibilidadeCheckout.Conferir([(Pronta, 1), (Pronta, 2)]));
        Assert.Equal("Vaso tem só 2 em estoque.", erro);
    }

    [Fact]
    public void Sob_demanda_ignora_o_estoque_e_pausada_e_recusada()
    {
        var sobDemanda = Pronta with { ModalidadeId = "sob-demanda", Estoque = 0 };
        Assert.Empty(DisponibilidadeCheckout.Conferir([(sobDemanda, 5)]));
        var erro = Assert.Single(DisponibilidadeCheckout.Conferir([(Pronta with { Situacao = "pausado" }, 1)]));
        Assert.Equal("Vaso não está mais à venda.", erro);
    }
}
