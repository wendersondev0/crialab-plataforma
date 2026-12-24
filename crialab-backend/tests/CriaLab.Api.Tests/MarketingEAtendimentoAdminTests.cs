using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CriaLab.Api.Tests;

public class MarketingEAtendimentoAdminTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _fabrica = fabrica.ComBanco();

    [Theory]
    [InlineData("/api/admin/marketing")]
    [InlineData("/api/admin/atendimento")]
    [InlineData("/api/admin/patrimonio")]
    [InlineData("/api/admin/impressao")]
    public async Task So_administrador_entra(string caminho)
    {
        using var cliente = await _fabrica.EntrarClienteAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await _fabrica.CreateClient().GetAsync(caminho)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync(caminho)).StatusCode);
    }

    [Fact]
    public async Task Cupom_limita_o_percentual_e_normaliza_o_codigo()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        await admin.PutAsJsonAsync("/api/admin/marketing/cupom", new { codigo = " natal 20 ", percentual = 150, ativo = false });
        var cupom = (await admin.LerAsync("/api/admin/marketing")).GetProperty("cupom");
        Assert.Equal("NATAL20", cupom.GetProperty("codigo").GetString());
        Assert.Equal(90m, cupom.GetProperty("percentual").GetDecimal());
        Assert.False(cupom.GetProperty("ativo").GetBoolean());
        var volta = await admin.PutAsJsonAsync("/api/admin/marketing/cupom", new { codigo = "", percentual = 10, ativo = true });
        Assert.Equal(HttpStatusCode.NoContent, volta.StatusCode);
        Assert.Equal("OFICINA10", (await admin.LerAsync("/api/admin/marketing")).GetProperty("cupom").GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Parceiro_entra_aparece_na_loja_some_e_sai()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var nome = "Parceiro " + Guid.NewGuid().ToString("N");
        var perigoso = await admin.PostAsJsonAsync("/api/admin/marketing/parceiros", new { nome, url = "javascript:alert(1)", podeAparecer = true });
        Assert.Equal(HttpStatusCode.BadRequest, perigoso.StatusCode);
        var criado = await admin.PostAsJsonAsync("/api/admin/marketing/parceiros", new { nome, url = "https://exemplo.test", podeAparecer = true });
        Assert.Equal(HttpStatusCode.NoContent, criado.StatusCode);
        var id = Achar(await admin.LerAsync("/api/admin/marketing"), "parceiros", "nome", nome)!.Value.GetProperty("id").GetString();
        Assert.NotNull(Achar(await admin.LerAsync("/api/loja/sobre"), "parceiros", "nome", nome));
        await admin.PostAsync($"/api/admin/marketing/parceiros/{id}/alternar", null);
        Assert.Null(Achar(await admin.LerAsync("/api/loja/sobre"), "parceiros", "nome", nome));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/marketing/parceiros/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/admin/marketing/parceiros/{id}")).StatusCode);
    }

    [Fact]
    public async Task Ajuda_guarda_o_texto()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var menu = (await admin.LerAsync("/api/admin/marketing")).GetProperty("menus")[0];
        var id = menu.GetProperty("id").GetString();
        await admin.PutAsJsonAsync($"/api/admin/marketing/ajuda/{id}", new { texto = "  Texto novo  " });
        Assert.Equal("Texto novo", (await admin.LerAsync("/api/admin/marketing")).GetProperty("menus")[0].GetProperty("texto").GetString());
        await admin.PutAsJsonAsync($"/api/admin/marketing/ajuda/{id}", new { texto = menu.GetProperty("texto").GetString() });
    }

    [Fact]
    public async Task Mensagem_filtra_e_muda_so_para_status_conhecido()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var trocar = await admin.PostAsJsonAsync("/api/admin/atendimento/mensagens/msg-1/status", new { status = "em atendimento" });
        Assert.Equal(HttpStatusCode.NoContent, trocar.StatusCode);
        var filtradas = (await admin.LerAsync("/api/admin/atendimento?status=em%20atendimento")).GetProperty("mensagens").EnumerateArray().ToList();
        Assert.Contains(filtradas, x => x.GetProperty("id").GetString() == "msg-1");
        Assert.All(filtradas, x => Assert.Equal("em atendimento", x.GetProperty("status").GetString()));
        var invalido = await admin.PostAsJsonAsync("/api/admin/atendimento/mensagens/msg-1/status", new { status = "qualquer" });
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
    }

    [Fact]
    public async Task Resposta_da_pergunta_e_depoimento_sao_gravados()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var pergunta = (await admin.LerAsync("/api/admin/atendimento")).GetProperty("perguntas")[0].GetProperty("id").GetString();
        await admin.PostAsJsonAsync($"/api/admin/atendimento/perguntas/{pergunta}/responder", new { resposta = " Fazemos sim " });
        var respondida = Achar(await admin.LerAsync("/api/admin/atendimento"), "perguntas", "id", pergunta!)!.Value;
        Assert.Equal("Fazemos sim", respondida.GetProperty("resposta").GetString());

        var autor = "Autor " + Guid.NewGuid().ToString("N");
        var vazio = await admin.PostAsJsonAsync("/api/admin/atendimento/depoimentos", new { autor, texto = " " });
        Assert.Equal(HttpStatusCode.BadRequest, vazio.StatusCode);
        await admin.PostAsJsonAsync("/api/admin/atendimento/depoimentos", new { autor, texto = "Muito bom", podeAparecer = false });
        var criado = Achar(await admin.LerAsync("/api/admin/atendimento"), "depoimentos", "autor", autor)!.Value;
        var id = criado.GetProperty("id").GetString();
        await admin.PostAsync($"/api/admin/atendimento/depoimentos/{id}/alternar", null);
        Assert.True(Achar(await admin.LerAsync("/api/admin/atendimento"), "depoimentos", "autor", autor)!.Value.GetProperty("podeAparecer").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/atendimento/depoimentos/{id}")).StatusCode);
    }

    private static JsonElement? Achar(JsonElement corpo, string lista, string campo, string valor)
    {
        foreach (var item in corpo.GetProperty(lista).EnumerateArray())
            if (item.GetProperty(campo).GetString() == valor)
                return item;
        return null;
    }
}
