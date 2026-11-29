using CriaLab.Domain.Calculos;

namespace CriaLab.Domain.Tests;

public class IdSolicitacaoTests
{
    [Fact]
    public void Atividade_vence_o_rastreio()
    {
        Assert.Equal("atividade", IdSolicitacao.Visivel("atividade", "rastreio"));
    }

    [Fact]
    public void Sem_atividade_usa_o_rastreio()
    {
        Assert.Equal("rastreio", IdSolicitacao.Visivel(null, "rastreio"));
        Assert.Equal("rastreio", IdSolicitacao.Visivel("", "rastreio"));
    }

    [Fact]
    public void Sem_os_dois_nao_mostra_id()
    {
        Assert.Null(IdSolicitacao.Visivel(null, null));
        Assert.Null(IdSolicitacao.Visivel("", ""));
    }
}
