using CriaLab.Application.Admin;
using CriaLab.Domain.Entidades;
using CriaLab.Infrastructure.Arquivos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class ProdutoAdminEdicao(ContextoAplicacao db, IWebHostEnvironment ambiente) : IProdutoAdminEdicao
{
    public async Task<ProdutoAdminFormulario> RascunhoAsync(CancellationToken cancelamento = default)
    {
        var categorias = await CategoriasAsync(cancelamento);
        var modalidades = await ModalidadesAsync(cancelamento);
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        return new ProdutoAdminFormulario(
            "prod-" + Guid.NewGuid().ToString("N")[..8],
            "",
            "",
            categorias.FirstOrDefault()?.Id ?? "",
            "pronta-entrega",
            "pausado",
            0,
            0,
            0,
            0,
            "PLA",
            "",
            0,
            5,
            false,
            false,
            false,
            true,
            false,
            hoje.ToString("yyyy-MM-dd"),
            hoje.ToString("yyyy-MM-dd"),
            0,
            [],
            [],
            [],
            categorias,
            modalidades);
    }

    public async Task<ProdutoAdminFormulario?> ObterAsync(string id, CancellationToken cancelamento = default)
    {
        var produto = await db.Produtos.AsNoTracking()
            .Include(x => x.Fotos)
            .Include(x => x.EtapasPersonalizacao)
            .Include(x => x.Variacoes).ThenInclude(x => x.Opcoes)
            .FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (produto is null)
            return null;

        return await MontarAsync(produto, cancelamento);
    }

    public async Task<bool> SalvarAsync(string id, ProdutoAdminSalvar pedido, CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(pedido.Titulo))
            return false;

        var produto = await db.Produtos.Include(x => x.Fotos).FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (produto is null)
        {
            var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
            produto = new Produto
            {
                Id = id,
                CriadoEm = hoje,
                Sessao = hoje.ToString("yyyy-MM-dd")
            };
            db.Produtos.Add(produto);
        }

        var modalidade = string.IsNullOrWhiteSpace(pedido.ModalidadeId) ? "pronta-entrega" : pedido.ModalidadeId.Trim();
        produto.Titulo = pedido.Titulo.Trim();
        produto.Descricao = pedido.Descricao?.Trim() ?? "";
        produto.CategoriaId = pedido.CategoriaId?.Trim() ?? "";
        produto.ModalidadeId = modalidade;
        produto.Tipo = modalidade == "personalizado" ? "personalizado" : "pronto";
        produto.Situacao = pedido.Situacao == "publicado" ? "publicado" : "pausado";
        produto.Preco = pedido.Preco;
        produto.PrecoComparativo = pedido.PrecoComparativo;
        produto.Estoque = pedido.Estoque;
        produto.Minimo = pedido.Minimo;
        produto.Medidas = pedido.Medidas?.Trim() ?? "";
        produto.Peso = pedido.Peso;
        produto.Material = string.IsNullOrWhiteSpace(pedido.Material) ? "PLA" : pedido.Material.Trim();
        produto.PrazoDias = pedido.PrazoDias;
        produto.Oferta = pedido.Oferta;
        produto.MaisVendido = pedido.MaisVendido;
        produto.Personalizavel = modalidade == "personalizado" || pedido.Personalizavel;
        produto.AVista = pedido.AVista;
        produto.ComArquivo = pedido.ComArquivo;

        foreach (var legenda in pedido.Fotos ?? [])
        {
            var foto = produto.Fotos.FirstOrDefault(x => x.Id == legenda.Id);
            if (foto != null)
                foto.Legenda = legenda.Legenda?.Trim() ?? "";
        }

        var ordem = produto.Fotos.Count == 0 ? 0 : produto.Fotos.Max(x => x.Ordem) + 1;
        foreach (var caminho in pedido.NovasFotos ?? [])
        {
            if (string.IsNullOrWhiteSpace(caminho))
                continue;
            db.ProdutoFotos.Add(new ProdutoFoto
            {
                ProdutoId = produto.Id,
                Arquivo = caminho.Trim().Replace('\\', '/'),
                Sessao = produto.Sessao,
                Legenda = produto.Titulo,
                Ordem = ordem++
            });
        }

        await db.SaveChangesAsync(cancelamento);
        await SubstituirVariacoesAsync(produto.Id, pedido.Variacoes, cancelamento);
        await SubstituirEtapasAsync(produto.Id, pedido.Etapas, cancelamento);
        return true;
    }

    public async Task<bool> RemoverFotoAsync(string produtoId, int fotoId, CancellationToken cancelamento = default)
    {
        var foto = await db.ProdutoFotos.FirstOrDefaultAsync(x => x.Id == fotoId && x.ProdutoId == produtoId, cancelamento);
        if (foto is null)
            return false;

        ApagarArquivo(foto.Arquivo);
        db.ProdutoFotos.Remove(foto);
        await db.SaveChangesAsync(cancelamento);
        return true;
    }

    private async Task<ProdutoAdminFormulario> MontarAsync(Produto produto, CancellationToken cancelamento)
    {
        var fotos = produto.Fotos.OrderBy(x => x.Ordem)
            .Select(x => new FotoAdmin(x.Id, x.Arquivo, x.Legenda, x.Ordem))
            .ToList();
        var variacoes = produto.Variacoes.OrderBy(x => x.Ordem).Select(x => new VariacaoAdmin(
            x.Id,
            x.Nome,
            x.Tipo,
            x.Opcoes.OrderBy(o => o.Ordem).Select(o => new OpcaoVariacaoAdmin(o.Id, o.Nome, o.Hex)).ToList())).ToList();
        var etapas = produto.EtapasPersonalizacao.Select(x => new EtapaAdmin(x.Id, x.Nome, x.Tipo, x.Acresce)).ToList();
        return new ProdutoAdminFormulario(
            produto.Id,
            produto.Titulo,
            produto.Descricao,
            produto.CategoriaId,
            produto.ModalidadeId,
            produto.Situacao,
            produto.Preco,
            produto.PrecoComparativo,
            produto.Estoque,
            produto.Minimo,
            produto.Material,
            produto.Medidas,
            produto.Peso,
            produto.PrazoDias,
            produto.Oferta,
            produto.MaisVendido,
            produto.Personalizavel,
            produto.AVista,
            produto.ComArquivo,
            produto.Sessao,
            produto.CriadoEm.ToString("yyyy-MM-dd"),
            produto.Vendas,
            fotos,
            variacoes,
            etapas,
            await CategoriasAsync(cancelamento),
            await ModalidadesAsync(cancelamento));
    }

    private async Task SubstituirVariacoesAsync(string produtoId, IReadOnlyList<VariacaoAdmin>? variacoes, CancellationToken cancelamento)
    {
        var antigas = await db.VariacaoEixos.Where(x => x.ProdutoId == produtoId).Include(x => x.Opcoes).ToListAsync(cancelamento);
        if (antigas.Count > 0)
        {
            db.VariacaoEixos.RemoveRange(antigas);
            await db.SaveChangesAsync(cancelamento);
        }

        var ordem = 0;
        foreach (var eixo in variacoes ?? [])
        {
            var opcoes = (eixo.Opcoes ?? []).Where(x => !string.IsNullOrWhiteSpace(x.Nome)).ToList();
            if (opcoes.Count == 0)
                continue;
            var eixoId = string.IsNullOrWhiteSpace(eixo.Id) ? "var-" + Guid.NewGuid().ToString("N")[..8] : eixo.Id.Trim();
            var entidade = new VariacaoEixo
            {
                Id = eixoId,
                ProdutoId = produtoId,
                Nome = string.IsNullOrWhiteSpace(eixo.Nome) ? "Variação" : eixo.Nome.Trim(),
                Tipo = eixo.Tipo == "cor" ? "cor" : "texto",
                Ordem = ordem++
            };
            var indice = 0;
            foreach (var opcao in opcoes)
            {
                entidade.Opcoes.Add(new VariacaoOpcao
                {
                    Id = string.IsNullOrWhiteSpace(opcao.Id) ? "opc-" + Guid.NewGuid().ToString("N")[..8] : opcao.Id.Trim(),
                    VariacaoEixoId = eixoId,
                    Nome = opcao.Nome.Trim(),
                    Hex = string.IsNullOrWhiteSpace(opcao.Hex) ? "#cccccc" : opcao.Hex.Trim(),
                    Ordem = indice++
                });
            }
            db.VariacaoEixos.Add(entidade);
        }

        await db.SaveChangesAsync(cancelamento);
    }

    private async Task SubstituirEtapasAsync(string produtoId, IReadOnlyList<EtapaAdmin>? etapas, CancellationToken cancelamento)
    {
        var antigas = await db.ProdutoEtapas.Where(x => x.ProdutoId == produtoId).ToListAsync(cancelamento);
        if (antigas.Count > 0)
        {
            db.ProdutoEtapas.RemoveRange(antigas);
            await db.SaveChangesAsync(cancelamento);
        }

        foreach (var etapa in etapas ?? [])
        {
            if (string.IsNullOrWhiteSpace(etapa.Nome))
                continue;
            var tipo = etapa.Tipo switch
            {
                "arquivo" => "arquivo",
                "numero" => "numero",
                _ => "texto"
            };
            db.ProdutoEtapas.Add(new ProdutoEtapaPersonalizacao
            {
                Id = string.IsNullOrWhiteSpace(etapa.Id) ? "etp-" + Guid.NewGuid().ToString("N")[..8] : etapa.Id.Trim(),
                ProdutoId = produtoId,
                Nome = etapa.Nome.Trim(),
                Tipo = tipo,
                Acresce = etapa.Acresce
            });
        }

        await db.SaveChangesAsync(cancelamento);
    }

    private void ApagarArquivo(string relativo)
    {
        if (string.IsNullOrWhiteSpace(relativo) || relativo.Contains("..", StringComparison.Ordinal))
            return;
        var raiz = Path.GetFullPath(RaizStorage.Resolver(ambiente.ContentRootPath));
        var absoluto = Path.GetFullPath(Path.Combine(raiz, relativo.Replace('/', Path.DirectorySeparatorChar)));
        if (!absoluto.StartsWith(raiz, StringComparison.OrdinalIgnoreCase) || !File.Exists(absoluto))
            return;
        File.Delete(absoluto);
    }

    private async Task<IReadOnlyList<OpcaoCadastro>> CategoriasAsync(CancellationToken cancelamento) =>
        await db.Categorias.AsNoTracking().OrderBy(x => x.Nome).Select(x => new OpcaoCadastro(x.Id, x.Nome)).ToListAsync(cancelamento);

    private async Task<IReadOnlyList<OpcaoCadastro>> ModalidadesAsync(CancellationToken cancelamento) =>
        await db.Modalidades.AsNoTracking().OrderBy(x => x.Nome).Select(x => new OpcaoCadastro(x.Id, x.Nome)).ToListAsync(cancelamento);
}
