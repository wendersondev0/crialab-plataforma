using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CriaLab.Domain.Entidades;
using CriaLab.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CriaLab.Api.Tests;

public class SobreTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _fabrica;

    public SobreTests(WebApplicationFactory<Program> fabrica)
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
    public async Task Visitante_ve_a_oficina_e_so_parceiro_que_pode_aparecer()
    {
        await IncluirParceirosDeTesteAsync();
        try
        {
            var cliente = _fabrica.CreateClient();
            var resposta = await cliente.GetAsync("/api/loja/sobre");
            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
            using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
            var raiz = json.RootElement;
            var identidade = raiz.GetProperty("identidade");
            Assert.Equal("Cria Lab DM", identidade.GetProperty("nome").GetString());
            Assert.Equal("68.914.190/0001-96", identidade.GetProperty("cnpj").GetString());
            Assert.Equal("crialab.dm@gmail.com", identidade.GetProperty("email").GetString());
            Assert.Equal("(27) 99653-0954", identidade.GetProperty("telefone").GetString());
            Assert.Equal("https://wa.me/5527996530954", identidade.GetProperty("whatsapp").GetString());
            Assert.Equal("https://www.instagram.com/crialab.dm", identidade.GetProperty("instagram").GetString());
            Assert.Equal("", identidade.GetProperty("endereco").GetString());
            Assert.Equal("", identidade.GetProperty("horario").GetString());

            var parceiros = raiz.GetProperty("parceiros").EnumerateArray().ToList();
            var nomes = parceiros.Select(x => x.GetProperty("nome").GetString()).ToList();
            Assert.Equal(["Ateliê sem link", "GoFit", "Mercearia Vila Verde"], nomes);
            Assert.DoesNotContain("Parceiro oculto da tela", nomes);
            var semLink = parceiros[0];
            Assert.Equal("", semLink.GetProperty("url").GetString());
            Assert.Equal("", semLink.GetProperty("logo").GetString());
            Assert.Equal("https://www.instagram.com/gofitacademiadm/", parceiros[1].GetProperty("url").GetString());
            Assert.Equal("marca/parceiro-gofit.png", parceiros[1].GetProperty("logo").GetString());
            Assert.Equal("https://www.instagram.com/verdemerceariavila/", parceiros[2].GetProperty("url").GetString());
        }
        finally
        {
            await ApagarParceirosDeTesteAsync();
        }
    }

    [Fact]
    public async Task Cliente_e_administrador_recebem_o_mesmo_sobre()
    {
        var cliente = _fabrica.CreateClient();
        var anonima = await cliente.GetStringAsync("/api/loja/sobre");
        using var usuario = await EntrarAsync("cliente@crialab.local", "Cliente@123!");
        var comoUsuario = await usuario.GetStringAsync("/api/loja/sobre");
        using var admin = await EntrarAsync("crialab.dm@gmail.com", "@123Mudar");
        var comoAdmin = await admin.GetStringAsync("/api/loja/sobre");
        Assert.Equal(anonima, comoUsuario);
        Assert.Equal(anonima, comoAdmin);
    }

    private async Task IncluirParceirosDeTesteAsync()
    {
        using var escopo = _fabrica.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
        var ids = new[] { "par-teste-oculto", "par-teste-sem-url" };
        var existentes = await db.Parceiros.Where(x => ids.Contains(x.Id)).ToListAsync();
        db.Parceiros.RemoveRange(existentes);
        db.Parceiros.AddRange(
            new Parceiro
            {
                Id = "par-teste-oculto",
                Nome = "Parceiro oculto da tela",
                Logo = "marca/oculto.png",
                Url = "https://oculto.example",
                PodeAparecer = false
            },
            new Parceiro
            {
                Id = "par-teste-sem-url",
                Nome = "Ateliê sem link",
                Logo = "",
                Url = "",
                PodeAparecer = true
            });
        await db.SaveChangesAsync();
    }

    private async Task ApagarParceirosDeTesteAsync()
    {
        using var escopo = _fabrica.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
        var linhas = await db.Parceiros.Where(x => x.Id == "par-teste-oculto" || x.Id == "par-teste-sem-url").ToListAsync();
        db.Parceiros.RemoveRange(linhas);
        await db.SaveChangesAsync();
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
