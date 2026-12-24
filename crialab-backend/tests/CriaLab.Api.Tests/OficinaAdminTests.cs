using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CriaLab.Domain.Entidades;
using CriaLab.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CriaLab.Api.Tests;

public class OficinaAdminTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _fabrica = fabrica.ComBanco();

    [Fact]
    public async Task Ajuste_de_cor_soma_no_insumo_e_nao_fica_negativo()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var insumo = (await admin.LerAsync("/api/admin/patrimonio?aba=filamentos")).GetProperty("insumos").EnumerateArray()
            .First(x => x.GetProperty("cores").GetArrayLength() > 0);
        var id = insumo.GetProperty("id").GetString();
        var cor = insumo.GetProperty("cores")[0];
        var corId = cor.GetProperty("id").GetString();
        var antes = cor.GetProperty("saldo").GetDecimal();

        await admin.PostAsJsonAsync($"/api/admin/patrimonio/insumos/{id}/cores/{corId}/ajuste", new { delta = -9999 });
        var zerado = await InsumoAsync(admin, id!);
        Assert.Equal(0m, zerado.GetProperty("cores").EnumerateArray().First(x => x.GetProperty("id").GetString() == corId).GetProperty("saldo").GetDecimal());
        await admin.PostAsJsonAsync($"/api/admin/patrimonio/insumos/{id}/cores/{corId}/ajuste", new { delta = antes });
        Assert.Equal(insumo.GetProperty("saldo").GetDecimal(), (await InsumoAsync(admin, id!)).GetProperty("saldo").GetDecimal());

        var direto = await admin.PostAsJsonAsync($"/api/admin/patrimonio/insumos/{id}/ajuste", new { delta = 1 });
        Assert.Equal(HttpStatusCode.BadRequest, direto.StatusCode);
    }

    [Fact]
    public async Task Maquina_muda_de_status_e_a_busca_filtra()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var maquina = (await admin.LerAsync("/api/admin/patrimonio?aba=impressoras")).GetProperty("maquinas")[0];
        var caminho = $"/api/admin/patrimonio/maquinas/{maquina.GetProperty("id").GetString()}/status";
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync(caminho, new { status = "manutencao" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(caminho, new { status = "voando" })).StatusCode);
        await admin.PostAsJsonAsync(caminho, new { status = maquina.GetProperty("status").GetString() });
        var nada = await admin.LerAsync("/api/admin/patrimonio?q=zzzz-nao-existe");
        Assert.Equal(0, nada.GetProperty("maquinas").GetArrayLength());
        Assert.Equal(0, nada.GetProperty("insumos").GetArrayLength());
    }

    [Fact]
    public async Task Concluir_baixa_pla_e_produto_uma_unica_vez()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var maquinaId = (await admin.LerAsync("/api/admin/impressao")).GetProperty("maquinas")[0].GetProperty("id").GetString();
        var produtoId = "imp-teste-" + Guid.NewGuid().ToString("N")[..6];
        await NoBancoAsync(async db =>
        {
            var pla = await db.EstoqueInsumos.FirstAsync(x => x.Nome == "PLA");
            pla.Saldo = 2m;
            db.Produtos.Add(new Produto
            {
                Id = produtoId,
                Titulo = produtoId,
                CategoriaId = await db.Categorias.Select(x => x.Id).FirstAsync(),
                ModalidadeId = "pronta-entrega",
                Estoque = 2,
                Situacao = "publicado"
            });
            await db.SaveChangesAsync();
        });
        var inicio = DateTimeOffset.UtcNow;
        var invalido = await admin.PostAsJsonAsync("/api/admin/impressao", new { maquinaId, produtoId, peso = 40, inicio, fim = inicio });
        Assert.Equal(["O fim precisa ser depois do início."], await invalido.ErrosAsync());
        await admin.PostAsJsonAsync("/api/admin/impressao", new { maquinaId, produtoId, peso = 40, inicio, fim = inicio.AddHours(1) });
        var id = (await admin.LerAsync($"/api/admin/impressao?q={produtoId}")).GetProperty("trabalhos")[0].GetProperty("id").GetString();

        var corpo = new { sucesso = true, peso = 250, kwh = 0.4 };
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"/api/admin/impressao/{id}/concluir", corpo)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"/api/admin/impressao/{id}/concluir", corpo)).StatusCode);
        await NoBancoAsync(async db =>
        {
            Assert.Equal(1.75m, (await db.EstoqueInsumos.FirstAsync(x => x.Nome == "PLA")).Saldo);
            Assert.Equal(1, (await db.Produtos.FirstAsync(x => x.Id == produtoId)).Estoque);
            await db.ImpressaoJobs.Where(x => x.Id == id).ExecuteDeleteAsync();
            await db.Produtos.Where(x => x.Id == produtoId).ExecuteDeleteAsync();
        });
    }

    [Fact]
    public async Task Taxa_e_manutencao_gravam_no_sistema_e_no_financeiro()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var taxa = (await admin.LerAsync("/api/admin/impressao")).GetProperty("taxaFalha").GetDecimal();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync("/api/admin/impressao/taxa-falha", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("/api/admin/impressao/manutencao", new { tipo = "Bico", valor = 12.34 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/impressao/manutencao", new { tipo = "Bico", valor = -1 })).StatusCode);
        await NoBancoAsync(async db =>
        {
            Assert.Equal(taxa, (await db.ConfiguracoesLoja.FirstAsync()).TaxaFalha);
            var lancado = await db.LancamentosFinanceiros.SingleAsync(x => x.Origem == "manutencao" && x.Valor == 12.34m);
            Assert.Equal("gastoFixo", lancado.Categoria);
            db.Remove(lancado);
            await db.SaveChangesAsync();
        });
    }

    private static async Task<JsonElement> InsumoAsync(HttpClient admin, string id) =>
        (await admin.LerAsync("/api/admin/patrimonio?aba=filamentos")).GetProperty("insumos").EnumerateArray()
            .First(x => x.GetProperty("id").GetString() == id);

    private async Task NoBancoAsync(Func<ContextoAplicacao, Task> acao)
    {
        await using var escopo = _fabrica.Services.CreateAsyncScope();
        await acao(escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>());
    }
}
