using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;

namespace CriaLab.Domain.Tests;

public class ImpressaoCalculoTests
{
    private static readonly DateTime Base = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static ImpressaoJob Job(string id, int inicio, int fim, string status = "na fila", string maquina = "a1") => new()
    {
        Id = id,
        MaquinaId = maquina,
        Status = status,
        Inicio = Base.AddHours(inicio),
        Fim = Base.AddHours(fim)
    };

    [Fact]
    public void Choque_exige_mesma_maquina_horario_cruzado_e_trabalho_aberto()
    {
        var atual = Job("x", 0, 2);
        Assert.True(ImpressaoCalculo.TemChoque([atual, Job("y", 1, 3)], atual));
        Assert.False(ImpressaoCalculo.TemChoque([atual, Job("y", 2, 3)], atual));
        Assert.False(ImpressaoCalculo.TemChoque([atual, Job("y", 1, 3, maquina: "kobra")], atual));
        Assert.False(ImpressaoCalculo.TemChoque([atual, Job("y", 1, 3, "cancelada")], atual));
    }

    [Fact]
    public void Andamento_fica_entre_zero_e_cem()
    {
        var job = Job("x", 0, 2);
        Assert.Equal((0, 180), ImpressaoCalculo.Andamento(job, Base.AddHours(-1)));
        Assert.Equal((50, 60), ImpressaoCalculo.Andamento(job, Base.AddHours(1)));
        Assert.Equal((100, 0), ImpressaoCalculo.Andamento(job, Base.AddHours(9)));
    }

    [Fact]
    public void Rotulo_prioriza_o_erro()
    {
        Assert.Equal("Com erro", ImpressaoCalculo.RotuloDaMaquina(["imprimindo", "erro"]));
        Assert.Equal("Disponível", ImpressaoCalculo.RotuloDaMaquina(["concluida"]));
    }
}
