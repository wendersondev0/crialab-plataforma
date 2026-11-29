using CriaLab.Application.Conta;
using CriaLab.Domain.Calculos;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Conta;

public sealed class PerguntasContaLoja(ContextoAplicacao db) : IPerguntasConta
{
    public async Task<PerguntasContaResposta> ListarAsync(string usuarioId, string? filtro, CancellationToken cancelamento = default)
    {
        var normal = PerguntasConta.NormalizarFiltro(filtro);
        var usuario = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == usuarioId, cancelamento);
        var chaves = new[] { usuario?.NomeCompleto, usuario?.UserName, usuario?.Email }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var todas = chaves.Count == 0
            ? []
            : await db.PerguntasProduto.AsNoTracking()
                .Where(x => chaves.Contains(x.Autor))
                .OrderByDescending(x => x.CriadoEm)
                .ToListAsync(cancelamento);
        var visiveis = todas.Where(x => PerguntasConta.EntraNoFiltro(x.Resposta, normal))
            .Select(x => new PerguntaConta(x.Id, x.ProdutoId, x.Texto, x.Resposta, x.CriadoEm))
            .ToList();
        return new PerguntasContaResposta(
            todas.Count,
            todas.Count(x => PerguntasConta.Aguardando(x.Resposta)),
            todas.Count(x => !PerguntasConta.Aguardando(x.Resposta)),
            normal,
            visiveis);
    }
}
