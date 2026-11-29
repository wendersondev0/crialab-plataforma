using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CriaLab.Api.Tests;

public class NotificacoesTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _fabrica;

    public NotificacoesTests(WebApplicationFactory<Program> fabrica)
    {
        _fabrica = fabrica.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Executar", "true");
            builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Host=localhost;Port=5432;Database=crialab_api;Username=postgres;Password=@123Mudar");
        });
    }

    [Fact]
    public async Task Visitante_nao_recebe_aviso()
    {
        var cliente = _fabrica.CreateClient();
        var resposta = await cliente.GetAsync("/api/loja/notificacoes");
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        Assert.Empty(json.RootElement.GetProperty("itens").EnumerateArray());
    }

    [Fact]
    public async Task Cliente_ve_o_orcamento_respondido_e_nao_o_que_ainda_aguarda()
    {
        using var cliente = await EntrarAsync("cliente@crialab.local", "Cliente@123!");
        var textos = await TextosAsync(cliente);
        Assert.Contains("Orçamento respondido: Peça personalizada — texto Cria", textos);
        Assert.DoesNotContain(textos, x => x.Contains("Texto gravado"));
        Assert.DoesNotContain("Pedido pago", textos);
        Assert.DoesNotContain("Sua pergunta foi respondida", textos);
    }

    [Fact]
    public async Task Ana_ve_orcamento_pedido_pago_e_pergunta()
    {
        using var ana = await EntrarAsync("ana.silva@teste.crialab.local", "Teste@123!");
        var textos = await TextosAsync(ana);
        Assert.Equal(
            [
                "Orçamento respondido: Molde mamão",
                "Pedido pago",
                "Sua pergunta foi respondida"
            ],
            textos);
    }

    [Fact]
    public async Task Administrador_nao_ve_o_orcamento_do_cliente()
    {
        using var admin = await EntrarAsync("crialab.dm@gmail.com", "@123Mudar");
        var textos = await TextosAsync(admin);
        Assert.DoesNotContain(textos, x => x.Contains("Peça personalizada"));
    }

    private static async Task<List<string>> TextosAsync(HttpClient cliente)
    {
        var resposta = await cliente.GetAsync("/api/loja/notificacoes");
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("itens").EnumerateArray().Select(x => x.GetProperty("texto").GetString() ?? "").ToList();
    }

    private async Task<HttpClient> EntrarAsync(string email, string senha)
    {
        var anonimo = _fabrica.CreateClient();
        var resposta = await anonimo.PostAsJsonAsync("/api/conta/entrar", new { email, senha });
        resposta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("accessToken").GetString();
        var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }
}
