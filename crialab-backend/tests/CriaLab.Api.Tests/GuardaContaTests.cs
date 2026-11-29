using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using CriaLab.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CriaLab.Api.Tests;

public class GuardaContaTests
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
    public async Task Listas_e_recibo_ficam_com_o_dono()
    {
        await using var fabrica = CriarFabrica();
        var anonimo = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/conta/pedidos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/conta/favoritos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/conta/orcamentos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/conta/perguntas")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/loja/pedidos/ped-qualquer")).StatusCode);

        var dono = fabrica.CreateClient();
        var donoId = await EntrarAsync(dono);
        var pedidoId = "ped-guarda-" + Guid.NewGuid().ToString("N")[..8];
        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var db = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            db.Pedidos.Add(new Pedido
            {
                Id = pedidoId,
                UsuarioId = donoId,
                Status = StatusPedido.Pago,
                CriadoEm = DateTime.UtcNow,
                Total = 12,
                Forma = "pix",
                Endereco = "Rua do dono, 1",
                Cep = "29010000"
            });
            await db.SaveChangesAsync();
        }

        var outro = fabrica.CreateClient();
        await EntrarAsync(outro);
        var lista = await outro.GetFromJsonAsync<JsonElement>("/api/conta/pedidos");
        Assert.DoesNotContain(lista.GetProperty("pedidos").EnumerateArray(), x => x.GetProperty("id").GetString() == pedidoId);
        var recibo = await outro.GetAsync($"/api/loja/pedidos/{pedidoId}");
        Assert.Equal(HttpStatusCode.NotFound, recibo.StatusCode);

        var proprio = await dono.GetAsync($"/api/loja/pedidos/{pedidoId}");
        Assert.Equal(HttpStatusCode.OK, proprio.StatusCode);
        Assert.Contains("Rua do dono, 1", await proprio.Content.ReadAsStringAsync());
    }

    private static async Task<string> EntrarAsync(HttpClient cliente)
    {
        var email = $"guarda.{Guid.NewGuid():N}@teste.crialab.local";
        var cadastro = await cliente.PostAsJsonAsync("/api/conta/cadastrar", new
        {
            nomeCompleto = "Guarda tela",
            email,
            senha = "Senha@123!",
            confirmarSenha = "Senha@123!"
        });
        Assert.Equal(HttpStatusCode.OK, cadastro.StatusCode);
        var sessao = await cadastro.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());
        return sessao.GetProperty("usuario").GetProperty("id").GetString()!;
    }
}
