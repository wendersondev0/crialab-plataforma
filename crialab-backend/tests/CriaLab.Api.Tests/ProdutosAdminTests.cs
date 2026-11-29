using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace CriaLab.Api.Tests;

public class ProdutosAdminTests
{
    private static WebApplicationFactory<Program> CriarFabrica() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Executar", "false");
            builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Host=localhost;Port=5432;Database=crialab_api;Username=postgres;Password=@123Mudar");
            builder.UseEnvironment(Environments.Development);
        });

    [Fact]
    public async Task Admin_lista_duplica_pausa_publica_e_exclui()
    {
        await using var fabrica = CriarFabrica();
        var anonimo = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/admin/produtos")).StatusCode);

        var cliente = fabrica.CreateClient();
        await EntrarAsync(cliente, $"prod.{Guid.NewGuid():N}@teste.crialab.local", "Senha@123!");
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/admin/produtos")).StatusCode);

        var admin = fabrica.CreateClient();
        await EntrarAsync(admin, "crialab.dm@gmail.com", "@123Mudar");
        var respostaLista = await admin.GetAsync("/api/admin/produtos?modalidade=pronta-entrega");
        var textoLista = await respostaLista.Content.ReadAsStringAsync();
        Assert.True(respostaLista.IsSuccessStatusCode, textoLista);
        var lista = JsonDocument.Parse(textoLista).RootElement;
        Assert.True(lista.GetProperty("totalTodos").GetInt32() >= lista.GetProperty("totalPronta").GetInt32());
        Assert.Equal("pronta-entrega", lista.GetProperty("produtos")[0].GetProperty("modalidadeId").GetString());
        var origem = lista.GetProperty("produtos")[0].GetProperty("id").GetString()!;

        var copia = await admin.PostAsync($"/api/admin/produtos/{origem}/duplicar", null);
        Assert.Equal(HttpStatusCode.OK, copia.StatusCode);
        var novoId = (await copia.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var pausada = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/produtos?q={Uri.EscapeDataString("(cópia)")}&situacao=pausado");
        var item = pausada.GetProperty("produtos").EnumerateArray().Single(x => x.GetProperty("id").GetString() == novoId);
        Assert.Equal("pausado", item.GetProperty("situacao").GetString());
        Assert.EndsWith("(cópia)", item.GetProperty("titulo").GetString());
        Assert.Equal(0, item.GetProperty("vendas").GetInt32());

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/admin/produtos/{novoId}/publicar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/admin/produtos/{novoId}/pausar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/produtos/{novoId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/admin/produtos/{novoId}")).StatusCode);

        var vazio = await admin.GetFromJsonAsync<JsonElement>("/api/admin/produtos?q=zzzz-nao-existe");
        Assert.Equal(0, vazio.GetProperty("quantidade").GetInt32());
    }

    private static async Task EntrarAsync(HttpClient cliente, string email, string senha)
    {
        if (email.Contains("@teste.crialab.local", StringComparison.Ordinal))
        {
            var cadastro = await cliente.PostAsJsonAsync("/api/conta/cadastrar", new
            {
                nomeCompleto = "Cliente",
                email,
                senha,
                confirmarSenha = senha
            });
            Assert.Equal(HttpStatusCode.OK, cadastro.StatusCode);
        }

        cliente.DefaultRequestHeaders.Authorization = null;
        var login = await cliente.PostAsJsonAsync("/api/conta/entrar", new { email, senha });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sessao = await login.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());
    }
}
