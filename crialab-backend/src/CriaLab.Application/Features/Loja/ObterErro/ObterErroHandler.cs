using CriaLab.Domain.Calculos;

namespace CriaLab.Application.Features.Loja.ObterErro;

public sealed record ErroResposta(string? Id);

public sealed class ObterErroHandler
{
    public ErroResposta Executar(string? atividade, string? rastreio) =>
        new(IdSolicitacao.Visivel(atividade, rastreio));
}
