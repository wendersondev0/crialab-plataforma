using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CriaLab.Domain.Entidades;
using CriaLab.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CriaLab.Api.Tests;

public class CompraSeguraTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private const int EstoqueInicial = 3;
    private readonly WebApplicationFactory<Program> _fabrica = fabrica.ComBanco();
    private readonly string _produtoId = "teste-" + Guid.NewGuid().ToString("N")[..8];

    public async Task InitializeAsync() => await NoBancoAsync(async db =>
    {
        db.Produtos.Add(new Produto
        {
            Id = _produtoId,
            Titulo = "Peça de teste",
            CategoriaId = await db.Categorias.Select(x => x.Id).FirstAsync(),
            ModalidadeId = "pronta-entrega",
            Preco = 10m,
            Estoque = EstoqueInicial,
            Situacao = "publicado"
        });
        await db.SaveChangesAsync();
    });

    public async Task DisposeAsync() => await NoBancoAsync(async db =>
    {
        await db.Pedidos.Where(x => x.Itens.Any(i => i.ProdutoId == _produtoId)).ExecuteDeleteAsync();
        await db.Produtos.Where(x => x.Id == _produtoId).ExecuteDeleteAsync();
    });

    [Fact]
    public async Task Compra_baixa_o_estoque_guarda_detalhes_e_cancelar_devolve_uma_vez()
    {
        using var cliente = await _fabrica.EntrarClienteAsync();
        var pedido = await ComprarAsync(cliente, 2);
        var id = pedido.GetProperty("pedidoId").GetString();
        Assert.Equal(1, await EstoqueAsync());

        var recibo = await cliente.LerAsync($"/api/loja/pedidos/{id}");
        Assert.Equal("Nome: Bruno", recibo.GetProperty("itens")[0].GetProperty("detalhes").GetString());

        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsync($"/api/conta/pedidos/{id}/cancelar", null)).StatusCode);
        Assert.Equal(EstoqueInicial, await EstoqueAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsync($"/api/conta/pedidos/{id}/cancelar", null)).StatusCode);
        Assert.Equal(EstoqueInicial, await EstoqueAsync());
    }

    [Theory]
    [InlineData(4)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Quantidade_impossivel_nao_grava(int quantidade)
    {
        using var cliente = await _fabrica.EntrarClienteAsync();
        var pedido = await ComprarAsync(cliente, quantidade);
        Assert.Equal(JsonValueKind.Null, pedido.GetProperty("pedidoId").ValueKind);
        Assert.NotEmpty(pedido.GetProperty("erros").EnumerateArray());
        Assert.Equal(EstoqueInicial, await EstoqueAsync());
    }

    [Fact]
    public async Task Compras_simultaneas_nao_vendem_mais_que_o_estoque()
    {
        using var cliente = await _fabrica.EntrarClienteAsync();
        var respostas = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => ComprarAsync(cliente, 1)));
        Assert.Equal(EstoqueInicial, respostas.Count(x => x.GetProperty("pedidoId").ValueKind == JsonValueKind.String));
        Assert.Equal(0, await EstoqueAsync());
    }

    [Fact]
    public async Task Admin_reabre_cancelado_so_com_estoque()
    {
        using var cliente = await _fabrica.EntrarClienteAsync();
        using var admin = await _fabrica.EntrarAdminAsync();
        var id = (await ComprarAsync(cliente, 2)).GetProperty("pedidoId").GetString();
        await admin.PostAsJsonAsync($"/api/admin/pedidos/{id}/status", new { status = "cancelado" });
        Assert.Equal(EstoqueInicial, await EstoqueAsync());
        await ComprarAsync(cliente, 2);

        var recusado = await admin.PostAsJsonAsync($"/api/admin/pedidos/{id}/status", new { status = "pago" });
        Assert.Equal(HttpStatusCode.BadRequest, recusado.StatusCode);
        Assert.Equal(["Peça de teste tem só 1 em estoque."], await recusado.ErrosAsync());
        Assert.Equal(1, await EstoqueAsync());
    }

    private async Task<JsonElement> ComprarAsync(HttpClient cliente, int quantidade)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/loja/checkout/pedidos", new
        {
            itens = new[] { new { produtoId = _produtoId, quantidade, precoUnitario = 1m, detalhes = " Nome: Bruno " } },
            endereco = "Rua do teste, 1",
            cep = "29101-000",
            forma = "pix",
            freteId = "pac"
        });
        resposta.EnsureSuccessStatusCode();
        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<int> EstoqueAsync()
    {
        var estoque = 0;
        await NoBancoAsync(async db => estoque = await db.Produtos.Where(x => x.Id == _produtoId).Select(x => x.Estoque).FirstAsync());
        return estoque;
    }

    private async Task NoBancoAsync(Func<ContextoAplicacao, Task> acao)
    {
        await using var escopo = _fabrica.Services.CreateAsyncScope();
        await acao(escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>());
    }
}
