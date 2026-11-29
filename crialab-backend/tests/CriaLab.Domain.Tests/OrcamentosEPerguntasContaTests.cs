using CriaLab.Domain.Calculos;
using CriaLab.Domain.Status;

namespace CriaLab.Domain.Tests;

public class OrcamentosEPerguntasContaTests
{
    [Theory]
    [InlineData("respondido", "abertos", true)]
    [InlineData("aguardando", "abertos", true)]
    [InlineData("aceito", "abertos", false)]
    [InlineData("aceito", "aceitos", true)]
    [InlineData("recusado", "recusados", true)]
    public void Orcamento_entra_no_filtro(string status, string filtro, bool entra)
    {
        Assert.Equal(entra, OrcamentosConta.EntraNoFiltro(status, filtro));
    }

    [Fact]
    public void Aceitar_exige_resposta_com_valor_e_recusar_exige_resposta()
    {
        Assert.True(OrcamentosConta.PodeAceitar(StatusOrcamento.Respondido, 10));
        Assert.False(OrcamentosConta.PodeAceitar(StatusOrcamento.Respondido, null));
        Assert.False(OrcamentosConta.PodeAceitar(StatusOrcamento.Aguardando, 10));
        Assert.True(OrcamentosConta.PodeRecusar(StatusOrcamento.Respondido));
        Assert.False(OrcamentosConta.PodeRecusar(StatusOrcamento.Aguardando));
    }

    [Fact]
    public void Pergunta_sem_resposta_fica_aguardando()
    {
        Assert.True(PerguntasConta.Aguardando("  "));
        Assert.False(PerguntasConta.Aguardando("Pronta."));
        Assert.True(PerguntasConta.EntraNoFiltro(null, "aguardando"));
        Assert.True(PerguntasConta.EntraNoFiltro("ok", "respondidas"));
        Assert.Equal("todas", PerguntasConta.NormalizarFiltro("outra"));
    }
}
