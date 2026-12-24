using CriaLab.Application.Admin;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class AtendimentoAdmin(ContextoAplicacao db) : IAtendimentoAdmin
{
    private static readonly string[] StatusPermitidos =
        [StatusMensagem.Aberto, StatusMensagem.EmAtendimento, StatusMensagem.Resolvido];

    public async Task<AtendimentoAdminResposta> ObterAsync(string? status, string? busca, CancellationToken cancelamento = default)
    {
        var mensagens = db.MensagensContato.AsNoTracking();
        var perguntas = db.PerguntasProduto.AsNoTracking();
        var total = await mensagens.CountAsync(cancelamento);
        var abertas = await mensagens.CountAsync(x => x.Status == StatusMensagem.Aberto, cancelamento);
        var emAtendimento = await mensagens.CountAsync(x => x.Status == StatusMensagem.EmAtendimento, cancelamento);
        var pendentes = await perguntas.CountAsync(x => x.Resposta.Trim() == "", cancelamento);

        if (!string.IsNullOrWhiteSpace(status))
            mensagens = mensagens.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToLowerInvariant();
            mensagens = mensagens.Where(x =>
                x.Nome.ToLower().Contains(termo) || x.Email.ToLower().Contains(termo) || x.Texto.ToLower().Contains(termo));
            perguntas = perguntas.Where(x =>
                x.Autor.ToLower().Contains(termo) || x.Texto.ToLower().Contains(termo) || x.ProdutoId.ToLower().Contains(termo));
        }

        return new AtendimentoAdminResposta(
            total,
            abertas,
            emAtendimento,
            pendentes,
            await mensagens.OrderByDescending(x => x.CriadoEm)
                .Select(x => new MensagemAdmin(x.Id, x.Tipo, x.Nome, x.Email, x.Texto, x.Status, x.CriadoEm))
                .ToListAsync(cancelamento),
            await perguntas.OrderByDescending(x => x.CriadoEm)
                .Select(x => new PerguntaAdmin(x.Id, x.ProdutoId, x.Produto!.Titulo, x.Autor, x.Texto, x.Resposta, x.CriadoEm))
                .ToListAsync(cancelamento),
            await db.Depoimentos.AsNoTracking().OrderBy(x => x.Autor)
                .Select(x => new DepoimentoAdmin(x.Id, x.Autor, x.Texto, x.PodeAparecer))
                .ToListAsync(cancelamento));
    }

    public async Task<ResultadoAdmin> DefinirStatusAsync(string id, string? status, CancellationToken cancelamento = default)
    {
        var novo = (status ?? "").Trim();
        if (!StatusPermitidos.Contains(novo))
            return ResultadoAdmin.Invalido("Status inválido.");
        var mensagem = await db.MensagensContato.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (mensagem is null)
            return ResultadoAdmin.Ausente;
        mensagem.Status = novo;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> ResponderAsync(string id, string? resposta, CancellationToken cancelamento = default)
    {
        var pergunta = await db.PerguntasProduto.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (pergunta is null)
            return ResultadoAdmin.Ausente;
        pergunta.Resposta = (resposta ?? "").Trim();
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> SalvarDepoimentoAsync(string? id, SalvarDepoimento depoimento, CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(depoimento.Autor) || string.IsNullOrWhiteSpace(depoimento.Texto))
            return ResultadoAdmin.Invalido("Informe o autor e o texto do depoimento.");
        var atual = id is null
            ? db.Depoimentos.Add(new Depoimento { Id = "dep-" + Guid.NewGuid().ToString("N")[..8] }).Entity
            : await db.Depoimentos.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (atual is null)
            return ResultadoAdmin.Ausente;
        atual.Autor = depoimento.Autor.Trim();
        atual.Texto = depoimento.Texto.Trim();
        atual.PodeAparecer = depoimento.PodeAparecer;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> AlternarDepoimentoAsync(string id, CancellationToken cancelamento = default)
    {
        var depoimento = await db.Depoimentos.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (depoimento is null)
            return ResultadoAdmin.Ausente;
        depoimento.PodeAparecer = !depoimento.PodeAparecer;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> RemoverDepoimentoAsync(string id, CancellationToken cancelamento = default) =>
        await db.Depoimentos.Where(x => x.Id == id).ExecuteDeleteAsync(cancelamento) == 0
            ? ResultadoAdmin.Ausente
            : ResultadoAdmin.Feito;
}
