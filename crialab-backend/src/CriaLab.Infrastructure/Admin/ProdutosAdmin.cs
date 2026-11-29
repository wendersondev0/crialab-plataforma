using CriaLab.Application.Admin;
using CriaLab.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class ProdutosAdmin(ContextoAplicacao db) : IProdutosAdmin
{
    public async Task<ProdutosAdminResposta> ListarAsync(
        string? texto,
        string? modalidade,
        string? situacao,
        string? ordem,
        bool desc,
        CancellationToken cancelamento = default)
    {
        var todos = db.Produtos.AsNoTracking();
        var totalTodos = await todos.CountAsync(cancelamento);
        var totalPronta = await todos.CountAsync(x => x.ModalidadeId == "pronta-entrega", cancelamento);
        var totalDemanda = await todos.CountAsync(x => x.ModalidadeId == "sob-demanda", cancelamento);
        var totalPers = await todos.CountAsync(x => x.ModalidadeId == "personalizado", cancelamento);

        var consulta = db.Produtos.AsNoTracking()
            .Include(x => x.Fotos)
            .Include(x => x.Categoria)
            .Include(x => x.Modalidade)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(modalidade))
            consulta = consulta.Where(x => x.ModalidadeId == modalidade);
        if (!string.IsNullOrWhiteSpace(situacao))
            consulta = consulta.Where(x => x.Situacao == situacao);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var termo = texto.Trim().ToLower();
            consulta = consulta.Where(x => x.Titulo.ToLower().Contains(termo) || x.Descricao.ToLower().Contains(termo));
        }

        consulta = (ordem ?? "").ToLower() switch
        {
            "situacao" => desc ? consulta.OrderByDescending(x => x.Situacao) : consulta.OrderBy(x => x.Situacao),
            "preco" => desc ? consulta.OrderByDescending(x => x.Preco) : consulta.OrderBy(x => x.Preco),
            "estoque" => desc ? consulta.OrderByDescending(x => x.Estoque) : consulta.OrderBy(x => x.Estoque),
            "vendas" => desc ? consulta.OrderByDescending(x => x.Vendas) : consulta.OrderBy(x => x.Vendas),
            _ => desc ? consulta.OrderByDescending(x => x.Titulo) : consulta.OrderBy(x => x.Titulo)
        };

        var linhas = await consulta.ToListAsync(cancelamento);
        var produtos = linhas.Select(p =>
        {
            var foto = p.Fotos.OrderBy(f => f.Ordem).Select(f => f.Arquivo).FirstOrDefault();
            return new ProdutoAdminItem(
                p.Id,
                p.Titulo,
                p.ModalidadeId,
                p.Modalidade?.Nome ?? p.ModalidadeId,
                p.Categoria?.Nome ?? p.CategoriaId,
                p.CriadoEm.ToString("yyyy-MM-dd"),
                p.Preco,
                p.Estoque,
                p.Vendas,
                p.Situacao,
                string.IsNullOrWhiteSpace(foto) ? null : foto);
        }).ToList();

        return new ProdutosAdminResposta(totalTodos, totalPronta, totalDemanda, totalPers, produtos.Count, produtos);
    }

    public async Task<bool> DefinirSituacaoAsync(string id, string situacao, CancellationToken cancelamento = default)
    {
        var produto = await db.Produtos.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (produto is null)
            return false;
        produto.Situacao = situacao;
        await db.SaveChangesAsync(cancelamento);
        return true;
    }

    public async Task<string?> DuplicarAsync(string id, CancellationToken cancelamento = default)
    {
        var origem = await db.Produtos.AsNoTracking()
            .Include(x => x.Fotos)
            .FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (origem is null)
            return null;

        var novoId = "prod-" + Guid.NewGuid().ToString("N")[..8];
        db.Produtos.Add(new Produto
        {
            Id = novoId,
            Titulo = origem.Titulo + " (cópia)",
            Sessao = origem.Sessao,
            CategoriaId = origem.CategoriaId,
            ModalidadeId = origem.ModalidadeId,
            Tipo = origem.Tipo,
            Descricao = origem.Descricao,
            Preco = origem.Preco,
            PrecoComparativo = origem.PrecoComparativo,
            PrecoArquivo = origem.PrecoArquivo,
            Estoque = origem.Estoque,
            Minimo = origem.Minimo,
            Medidas = origem.Medidas,
            Peso = origem.Peso,
            Material = origem.Material,
            PrazoDias = origem.PrazoDias,
            ComArquivo = origem.ComArquivo,
            Arquivo = origem.Arquivo,
            Personalizavel = origem.Personalizavel,
            Vendas = 0,
            Nota = 0,
            Oferta = origem.Oferta,
            MaisVendido = false,
            Situacao = "pausado",
            AVista = origem.AVista,
            CriadoEm = DateOnly.FromDateTime(DateTime.UtcNow)
        });
        foreach (var foto in origem.Fotos.OrderBy(x => x.Ordem))
        {
            db.ProdutoFotos.Add(new ProdutoFoto
            {
                ProdutoId = novoId,
                Arquivo = foto.Arquivo,
                Sessao = foto.Sessao,
                Legenda = foto.Legenda,
                Ordem = foto.Ordem
            });
        }

        await db.SaveChangesAsync(cancelamento);
        return novoId;
    }

    public async Task<bool?> ExcluirAsync(string id, CancellationToken cancelamento = default)
    {
        var produto = await db.Produtos.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (produto is null)
            return null;
        db.Produtos.Remove(produto);
        try
        {
            await db.SaveChangesAsync(cancelamento);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }
}
