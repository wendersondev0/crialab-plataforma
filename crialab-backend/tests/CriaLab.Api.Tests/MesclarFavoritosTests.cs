using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace CriaLab.Api.Tests;

public class MesclarFavoritosTests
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
    public async Task Mesclar_guarda_so_produto_existente_e_nao_duplica()
    {
        await using var fabrica = CriarFabrica();
        var cliente = fabrica.CreateClient();
        await EntrarAsync(cliente);
        var produtos = await cliente.GetFromJsonAsync<JsonElement>("/api/loja/produtos");
        var produtoId = produtos.GetProperty("produtos")[0].GetProperty("id").GetString()!;

        var primeiro = await cliente.PostAsJsonAsync("/api/conta/favoritos/mesclar", new
        {
            ids = new[] { "  ", produtoId, "nao-existe", produtoId }
        });
        Assert.Equal(HttpStatusCode.NoContent, primeiro.StatusCode);

        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/favoritos");
        var itens = lista.GetProperty("itens").EnumerateArray().Select(x => x.GetProperty("id").GetString()).ToList();
        Assert.Equal(new[] { produtoId }, itens);

        var deNovo = await cliente.PostAsJsonAsync("/api/conta/favoritos/mesclar", new { ids = new[] { produtoId } });
        Assert.Equal(HttpStatusCode.NoContent, deNovo.StatusCode);
        var depois = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/favoritos");
        Assert.Single(depois.GetProperty("itens").EnumerateArray());

        var outro = fabrica.CreateClient();
        await EntrarAsync(outro);
        var alheio = await outro.GetFromJsonAsync<JsonElement>("/api/conta/favoritos");
        Assert.Empty(alheio.GetProperty("itens").EnumerateArray());
    }

    private static async Task EntrarAsync(HttpClient cliente)
    {
        var email = $"merge.{Guid.NewGuid():N}@teste.crialab.local";
        var cadastro = await cliente.PostAsJsonAsync("/api/conta/cadastrar", new
        {
            nomeCompleto = "Merge tela",
            email,
            senha = "Senha@123!",
            confirmarSenha = "Senha@123!"
        });
        Assert.Equal(HttpStatusCode.OK, cadastro.StatusCode);
        var sessao = await cadastro.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());
    }
}
