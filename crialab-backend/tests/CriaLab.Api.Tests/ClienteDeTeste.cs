using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CriaLab.Api.Tests;

public static class ClienteDeTeste
{
    public static WebApplicationFactory<Program> ComBanco(this WebApplicationFactory<Program> fabrica, bool seed = true) =>
        fabrica.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Executar", seed ? "true" : "false");
            builder.UseSetting("ConnectionStrings:DefaultConnection", BancoDeTeste.Conexao);
        });

    public static Task<HttpClient> EntrarAdminAsync(this WebApplicationFactory<Program> fabrica) =>
        fabrica.EntrarAsync("crialab.dm@gmail.com", "@123Mudar");

    public static Task<HttpClient> EntrarClienteAsync(this WebApplicationFactory<Program> fabrica) =>
        fabrica.EntrarAsync("cliente@crialab.local", "Cliente@123!");

    public static async Task<HttpClient> EntrarAsync(this WebApplicationFactory<Program> fabrica, string email, string senha)
    {
        var cliente = fabrica.CreateClient();
        var resposta = await cliente.PostAsJsonAsync("/api/conta/entrar", new { email, senha });
        resposta.EnsureSuccessStatusCode();
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", corpo.GetProperty("accessToken").GetString());
        return cliente;
    }

    public static async Task<JsonElement> LerAsync(this HttpClient cliente, string caminho)
    {
        var resposta = await cliente.GetAsync(caminho);
        resposta.EnsureSuccessStatusCode();
        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static async Task<string[]> ErrosAsync(this HttpResponseMessage resposta)
    {
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        return corpo.GetProperty("erros").EnumerateArray().Select(x => x.GetString()!).ToArray();
    }
}
