using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CriaLab.Api.Tests;

public class FinanceiroAdminTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string MesLivre = "2031-05";
    private readonly WebApplicationFactory<Program> _fabrica = fabrica.ComBanco();

    [Fact]
    public async Task Lancamento_entra_no_resumo_e_no_csv_e_sai_com_o_estorno()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var descricao = "=Venda " + Guid.NewGuid().ToString("N")[..6];
        var antes = await ReceitaAsync(admin);
        var criado = await admin.PostAsJsonAsync("/api/admin/financeiro/balcao", new { descricao, quantidade = 2, valor = 150, competencia = MesLivre });
        Assert.Equal(HttpStatusCode.NoContent, criado.StatusCode);
        Assert.Equal(antes + 150, await ReceitaAsync(admin));

        var caderno = await admin.LerAsync($"/api/admin/financeiro?mes={MesLivre}&categoria=receita&q={Uri.EscapeDataString(descricao)}");
        var lancamento = Assert.Single(caderno.GetProperty("caderno").EnumerateArray());
        Assert.Equal("balcao", lancamento.GetProperty("origem").GetString());
        var csv = Encoding.UTF8.GetString(await admin.GetByteArrayAsync($"/api/admin/financeiro/csv?mes={MesLivre}"));
        Assert.Contains("\"'" + descricao, csv);

        await admin.PostAsync($"/api/admin/financeiro/lancamentos/{lancamento.GetProperty("id").GetString()}/estornar", null);
        Assert.Equal(antes, await ReceitaAsync(admin));
    }

    [Fact]
    public async Task Compra_soma_no_insumo_de_mesmo_nome()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var insumo = (await InsumosAsync(admin)).First(x => x.GetProperty("cores").GetArrayLength() == 0 && x.GetProperty("variantes").GetArrayLength() == 0);
        var nome = insumo.GetProperty("nome").GetString()!;
        var compra = await admin.PostAsJsonAsync("/api/admin/financeiro/compras", new { descricao = "Reposição", tipo = nome.ToUpperInvariant(), quantidade = 2, valor = 180, competencia = MesLivre });
        Assert.Equal(HttpStatusCode.NoContent, compra.StatusCode);
        var depois = (await InsumosAsync(admin)).First(x => x.GetProperty("nome").GetString() == nome);
        Assert.Equal(insumo.GetProperty("saldo").GetDecimal() + 2, depois.GetProperty("saldo").GetDecimal());
    }

    [Fact]
    public async Task Conta_e_baixada_e_deixa_o_total_em_aberto()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var antes = (await admin.LerAsync("/api/admin/financeiro")).GetProperty("aPagar").GetDecimal();
        var descricao = "Conta " + Guid.NewGuid().ToString("N")[..6];
        await admin.PostAsJsonAsync("/api/admin/financeiro/contas", new { tipo = "pagar", descricao, valor = 40, vencimento = "2031-05-10" });
        var dados = await admin.LerAsync("/api/admin/financeiro");
        Assert.Equal(antes + 40, dados.GetProperty("aPagar").GetDecimal());
        var id = dados.GetProperty("contas").EnumerateArray().First(x => x.GetProperty("descricao").GetString() == descricao).GetProperty("id").GetString();
        await admin.PostAsync($"/api/admin/financeiro/contas/{id}/baixar", null);
        Assert.Equal(antes, (await admin.LerAsync("/api/admin/financeiro")).GetProperty("aPagar").GetDecimal());
    }

    [Fact]
    public async Task Meta_salva_no_mes_e_valores_invalidos_sao_recusados()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/admin/financeiro/meta", new { competencia = MesLivre, valor = 900 })).StatusCode);
        var meta = (await admin.LerAsync($"/api/admin/financeiro?mes={MesLivre}")).GetProperty("meta");
        Assert.Equal(900, meta.GetProperty("valor").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/financeiro/meta", new { competencia = "2031-99", valor = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/financeiro/lancamentos", new { descricao = "x", valor = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/financeiro/lancamentos", new { descricao = "x", valor = 1, link = "javascript:alert(1)" })).StatusCode);
    }

    [Fact]
    public async Task Energia_fecha_o_mes_e_lanca_o_custo_por_maquina()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        await admin.PutAsJsonAsync("/api/admin/energia/preco", new { preco = 1.2 });
        var energia = await admin.LerAsync("/api/admin/energia");
        Assert.Equal(1.2m, energia.GetProperty("precoKwh").GetDecimal());
        var maquina = energia.GetProperty("maquinas")[0];
        var fechado = await admin.PostAsJsonAsync("/api/admin/energia/fechar", new
        {
            linhas = new[] { new { maquinaId = maquina.GetProperty("id").GetString(), kwh = 10, watts = 120, custo = 0, energiaPorMinuto = 0 } }
        });
        Assert.Equal(HttpStatusCode.NoContent, fechado.StatusCode);
        var historico = (await admin.LerAsync("/api/admin/energia")).GetProperty("historico");
        Assert.Contains(historico.EnumerateArray(), x => x.GetProperty("valor").GetDecimal() == 12 && x.GetProperty("kwhTotal").GetDecimal() == 10);
        var mes = await admin.LerAsync($"/api/admin/mes?mes={DateTime.Today:yyyy-MM}&categoria=energia");
        Assert.Contains(mes.GetProperty("lancamentos").EnumerateArray(), x => x.GetProperty("valor").GetDecimal() == 12);
    }

    [Fact]
    public async Task Mes_lanca_no_caderno_e_conciliacao_mostra_ate_sete_meses()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        await admin.PostAsJsonAsync("/api/admin/mes/lancamentos", new { descricao = "Caixa do mês", categoria = "gastoFixo", valor = 30, competencia = MesLivre });
        var mes = await admin.LerAsync($"/api/admin/mes?mes={MesLivre}&q=Caixa");
        Assert.Contains(mes.GetProperty("lancamentos").EnumerateArray(), x => x.GetProperty("origem").GetString() == "caderno");
        var conciliacao = await admin.LerAsync("/api/admin/financeiro/conciliacao");
        Assert.InRange(conciliacao.GetProperty("meses").GetArrayLength(), 1, 7);
    }

    private static async Task<decimal> ReceitaAsync(HttpClient admin) =>
        (await admin.LerAsync($"/api/admin/financeiro?mes={MesLivre}")).GetProperty("resumo").GetProperty("receita").GetDecimal();

    private static async Task<List<JsonElement>> InsumosAsync(HttpClient admin) =>
        (await admin.LerAsync("/api/admin/patrimonio")).GetProperty("insumos").EnumerateArray().ToList();
}
