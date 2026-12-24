using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CriaLab.Api.Tests;

public class UsuariosAdminTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Senha = "Senha@Teste1";
    private readonly WebApplicationFactory<Program> _fabrica = fabrica.ComBanco();

    [Fact]
    public async Task Conta_criada_entra_e_bloqueada_nao_entra_nem_renova()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var pessoa = await CriarAsync(admin, administrador: false);
        var email = pessoa.GetProperty("email").GetString()!;
        using var cliente = await _fabrica.EntrarAsync(email, Senha);
        await admin.PostAsync($"/api/admin/usuarios/{Id(pessoa)}/bloqueio", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsync("/api/conta/renovar", null)).StatusCode);
        using var anonimo = _fabrica.CreateClient();
        Assert.Equal((HttpStatusCode)423, (await anonimo.PostAsJsonAsync("/api/conta/entrar", new { email, senha = Senha })).StatusCode);
        await admin.PostAsync($"/api/admin/usuarios/{Id(pessoa)}/bloqueio", null);
        using var devolta = await _fabrica.EntrarAsync(email, Senha);
    }

    [Fact]
    public async Task Edicao_troca_dados_e_senha_e_recusa_email_repetido()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var pessoa = await CriarAsync(admin, administrador: false);
        var email = pessoa.GetProperty("email").GetString()!;
        var url = $"/api/admin/usuarios/{Id(pessoa)}";
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(url, new { nome = "Nome Novo", email, senha = "Outra@Senha2", confirmar = "Outra@Senha2" })).StatusCode);
        using var cliente = await _fabrica.EntrarAsync(email, "Outra@Senha2");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(url, new { nome = "Nome Novo", email = "cliente@crialab.local" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(url, new { nome = "Nome Novo", email, senha = "a", confirmar = "b" })).StatusCode);
    }

    [Fact]
    public async Task Propria_conta_e_ultimo_administrador_sao_protegidos()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var eu = (await ListarAsync(admin, "crialab.dm@gmail.com")).GetProperty("pessoas")[0];
        Assert.True(eu.GetProperty("eu").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/admin/usuarios/{Id(eu)}/bloqueio", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.DeleteAsync($"/api/admin/usuarios/{Id(eu)}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/admin/usuarios/{Id(eu)}/papeis", new { papeis = new[] { "Usuario" } })).StatusCode);

        var outro = await CriarAsync(admin, administrador: true);
        using var segundo = await _fabrica.EntrarAsync(outro.GetProperty("email").GetString()!, Senha);
        await admin.PutAsJsonAsync($"/api/admin/usuarios/{Id(outro)}/papeis", new { papeis = new[] { "Usuario" } });
        var ultimo = await segundo.PostAsync($"/api/admin/usuarios/{Id(eu)}/bloqueio", null);
        Assert.Equal(HttpStatusCode.BadRequest, ultimo.StatusCode);
        Assert.Contains("administrador", (await ultimo.ErrosAsync())[0]);
        Assert.Equal(HttpStatusCode.BadRequest, (await segundo.DeleteAsync($"/api/admin/usuarios/{Id(eu)}")).StatusCode);
    }

    [Fact]
    public async Task Conta_com_pedido_nao_e_apagada_e_conta_nova_e()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var comHistorico = (await ListarAsync(admin, "")).GetProperty("pessoas").EnumerateArray()
            .First(x => x.GetProperty("temHistorico").GetBoolean() && !x.GetProperty("eu").GetBoolean());
        Assert.Contains("Bloqueie", (await (await admin.DeleteAsync($"/api/admin/usuarios/{Id(comHistorico)}")).ErrosAsync())[0]);
        var nova = await CriarAsync(admin, administrador: false);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/usuarios/{Id(nova)}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/admin/usuarios/{Id(nova)}")).StatusCode);
    }

    [Fact]
    public async Task Papel_em_uso_ou_do_sistema_nao_se_exclui()
    {
        using var admin = await _fabrica.EntrarAdminAsync();
        var papel = "Papel " + Guid.NewGuid().ToString("N")[..6];
        var url = "/api/admin/papeis/" + Uri.EscapeDataString(papel);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("/api/admin/papeis", new { nome = papel })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/papeis", new { nome = papel.ToUpperInvariant() })).StatusCode);
        var pessoa = await CriarAsync(admin, administrador: false);
        await admin.PutAsJsonAsync($"/api/admin/usuarios/{Id(pessoa)}/papeis", new { papeis = new[] { "Usuario", papel } });
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.DeleteAsync(url)).StatusCode);
        await admin.PutAsJsonAsync($"/api/admin/usuarios/{Id(pessoa)}/papeis", new { papeis = new[] { "Usuario" } });
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.DeleteAsync("/api/admin/papeis/Administrador")).StatusCode);
    }

    private static string Id(JsonElement pessoa) => pessoa.GetProperty("id").GetString()!;

    private static Task<JsonElement> ListarAsync(HttpClient admin, string busca) =>
        admin.LerAsync("/api/admin/usuarios?q=" + Uri.EscapeDataString(busca));

    private static async Task<JsonElement> CriarAsync(HttpClient admin, bool administrador)
    {
        var email = $"teste-{Guid.NewGuid():N}@crialab.local";
        var criada = await admin.PostAsJsonAsync("/api/admin/usuarios", new { nome = "Pessoa Teste", email, senha = Senha, confirmar = Senha, administrador });
        Assert.Equal(HttpStatusCode.NoContent, criada.StatusCode);
        return (await ListarAsync(admin, email)).GetProperty("pessoas")[0];
    }
}
