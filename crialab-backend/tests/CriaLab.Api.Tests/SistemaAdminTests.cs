using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CriaLab.Api.Tests;

public class SistemaAdminTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _fabrica = fabrica.ComBanco();

    [Fact]
    public async Task Loja_e_vendas_salvam_com_os_limites_do_percentual()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var dados = (await admin.LerAsync("/api/admin/sistema")).GetProperty("dados");
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/admin/sistema/loja", dados.GetProperty("loja"))).StatusCode);
        var vendas = dados.GetProperty("vendas");
        await admin.PutAsJsonAsync("/api/admin/sistema/vendas", new { freteGratisAPartir = 250, descontoAVista = 200, parcelas = 40, taxaFalha = 90, freteCanal = 5, repassarFrete = true });
        var salvas = (await admin.LerAsync("/api/admin/sistema")).GetProperty("dados").GetProperty("vendas");
        Assert.Equal(90, salvas.GetProperty("descontoAVista").GetDecimal());
        Assert.Equal(12, salvas.GetProperty("parcelas").GetInt32());
        Assert.Equal(50, salvas.GetProperty("taxaFalha").GetDecimal());
        await admin.PutAsJsonAsync("/api/admin/sistema/vendas", vendas);
    }

    [Fact]
    public async Task Faixa_nova_vale_na_cotacao_e_faixa_invertida_e_recusada()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var originais = (await admin.LerAsync("/api/admin/sistema")).GetProperty("dados").GetProperty("faixas");
        var faixa = new { de = 99000, ate = 99999, pac = 31, pacDias = 0, sedex = 52, sedexDias = 3, entregaLocal = true, entregaLocalPreco = 7, entregaLocalDias = 1, entregaLocalDescricao = "Motoboy" };
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/admin/sistema/faixas", new[] { faixa })).StatusCode);
        var cotacao = await admin.LerAsync("/api/admin/sistema/cotar?cep=99500-000");
        Assert.Equal(3, cotacao.GetProperty("opcoes").GetArrayLength());
        Assert.Equal(5, cotacao.GetProperty("opcoes")[0].GetProperty("dias").GetInt32());
        var invertida = await admin.PutAsJsonAsync("/api/admin/sistema/faixas", new[] { new { de = 10, ate = 5 } });
        Assert.Equal(HttpStatusCode.BadRequest, invertida.StatusCode);
        await admin.PutAsJsonAsync("/api/admin/sistema/faixas", originais);
    }

    [Fact]
    public async Task Tipo_de_insumo_parametro_e_margem()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var nome = "Tipo " + Guid.NewGuid().ToString("N")[..6];
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("/api/admin/sistema/tipos-insumo", new { nome })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/sistema/tipos-insumo", new { nome })).StatusCode);
        var dados = (await admin.LerAsync("/api/admin/sistema")).GetProperty("dados");
        var tipo = dados.GetProperty("tiposInsumo").EnumerateArray().First(x => x.GetProperty("nome").GetString() == nome);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/sistema/tipos-insumo/{tipo.GetProperty("id").GetInt32()}")).StatusCode);
        var parametro = dados.GetProperty("parametros")[0];
        var margem = dados.GetProperty("margens")[0];
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"/api/admin/sistema/parametros/{parametro.GetProperty("id").GetString()}", parametro)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"/api/admin/sistema/margens/{margem.GetProperty("id").GetString()}", margem)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/admin/sistema/margens/nao-existe", margem)).StatusCode);
    }

    [Fact]
    public async Task Painel_conta_os_publicados_por_modalidade()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var contagens = (await admin.LerAsync("/api/admin/painel")).GetProperty("contagens");
        Assert.True(contagens.GetProperty("prontaEntrega").GetInt32() > 0);
        using var cliente = await _fabrica.EntrarClienteAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/admin/painel")).StatusCode);
    }

    [Fact]
    public async Task Restaurar_volta_a_carga_inicial_em_development()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var nome = "Tipo " + Guid.NewGuid().ToString("N")[..6];
        await admin.PostAsJsonAsync("/api/admin/sistema/tipos-insumo", new { nome });
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync("/api/admin/sistema/restaurar", null)).StatusCode);
        using var depois = await _fabrica.EntrarAdminAsync();
        var tipos = (await depois.LerAsync("/api/admin/sistema")).GetProperty("dados").GetProperty("tiposInsumo");
        Assert.DoesNotContain(tipos.EnumerateArray(), x => x.GetProperty("nome").GetString() == nome);
    }

    [Fact]
    public async Task Restaurar_e_recusado_fora_de_development()
    {
        using var desenvolvimento = await _fabrica.EntrarAdminAsync();
        await using var producao = _fabrica.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Seed:Executar", "false");
            builder.UseSetting("Jwt:Chave", new string('k', 48));
        });
        using var admin = await producao.EntrarAdminAsync();
        Assert.False((await admin.LerAsync("/api/admin/painel")).GetProperty("podeRestaurar").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/sistema/restaurar", null)).StatusCode);
    }
}
