using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using CriaLab.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CriaLab.Api.Tests;

public class PedidosAdminTests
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
    public async Task Admin_lista_troca_status_e_grava_nota()
    {
        await using var fabrica = CriarFabrica();
        var anonimo = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/admin/pedidos")).StatusCode);

        var cliente = fabrica.CreateClient();
        var clienteId = await CadastrarAsync(cliente);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/admin/pedidos")).StatusCode);

        var id = "ped-adm-" + Guid.NewGuid().ToString("N")[..8];
        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            banco.Pedidos.Add(new Pedido
            {
                Id = id,
                UsuarioId = clienteId,
                Status = StatusPedido.AguardandoPagamento,
                CriadoEm = DateTime.UtcNow,
                Total = 20,
                FreteCobrado = 5,
                Forma = "pix",
                Cep = "29010000",
                Itens = [new PedidoItem { Id = id + "-i", PedidoId = id, Titulo = "Peça admin", Quantidade = 1, PrecoUnitario = 20, Tipo = "personalizado" }]
            });
            await banco.SaveChangesAsync();
        }

        var admin = fabrica.CreateClient();
        await EntrarAsync(admin, "crialab.dm@gmail.com", "@123Mudar");
        var invalido = await admin.PostAsJsonAsync($"/api/admin/pedidos/{id}/status", new { status = "qualquer" });
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"/api/admin/pedidos/{id}/status", new { status = "em produção" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"/api/admin/pedidos/{id}/nota", new { nota = "  transmitida  " })).StatusCode);

        var lista = await admin.GetFromJsonAsync<JsonElement>("/api/admin/pedidos");
        var pedido = lista.GetProperty("pedidos").EnumerateArray().Single(x => x.GetProperty("id").GetString() == id);
        Assert.Equal("em produção", pedido.GetProperty("status").GetString());
        Assert.Equal("transmitida", pedido.GetProperty("nota").GetString());
        Assert.True(pedido.GetProperty("temPersonalizado").GetBoolean());
        Assert.Equal("Peça admin", pedido.GetProperty("itens")[0].GetProperty("titulo").GetString());

        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            var gravado = await banco.Pedidos.FindAsync(id);
            if (gravado != null)
                banco.Pedidos.Remove(gravado);
            await banco.SaveChangesAsync();
        }
    }

    private static async Task<string> CadastrarAsync(HttpClient cliente)
    {
        var cadastro = await cliente.PostAsJsonAsync("/api/conta/cadastrar", new
        {
            nomeCompleto = "Cliente",
            email = $"pedadm.{Guid.NewGuid():N}@teste.crialab.local",
            senha = "Senha@123!",
            confirmarSenha = "Senha@123!"
        });
        Assert.Equal(HttpStatusCode.OK, cadastro.StatusCode);
        var sessao = await cadastro.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());
        return sessao.GetProperty("usuario").GetProperty("id").GetString()!;
    }

    private static async Task EntrarAsync(HttpClient cliente, string email, string senha)
    {
        var login = await cliente.PostAsJsonAsync("/api/conta/entrar", new { email, senha });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sessao = await login.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());
    }
}
