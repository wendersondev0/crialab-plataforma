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

public class OrdensServicoAdminTests
{
    [Fact]
    public async Task Lista_o_personalizado_e_abre_os_aguardando()
    {
        await using var fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Executar", "false");
            builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Host=localhost;Port=5432;Database=crialab_api;Username=postgres;Password=@123Mudar");
            builder.UseEnvironment(Environments.Development);
        });

        var anonimo = fabrica.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/admin/os")).StatusCode);

        var personalizado = "ped-os-" + Guid.NewGuid().ToString("N")[..8];
        var comum = "ped-os-" + Guid.NewGuid().ToString("N")[..8];
        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            banco.Pedidos.Add(Novo(personalizado, "personalizado"));
            banco.Pedidos.Add(Novo(comum, "pronto"));
            await banco.SaveChangesAsync();
        }

        var admin = fabrica.CreateClient();
        var login = await admin.PostAsJsonAsync("/api/conta/entrar", new { email = "crialab.dm@gmail.com", senha = "@123Mudar" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sessao = await login.Content.ReadFromJsonAsync<JsonElement>();
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());

        var lista = await admin.GetFromJsonAsync<JsonElement>("/api/admin/os");
        Assert.Contains(lista.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == personalizado);
        Assert.DoesNotContain(lista.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == comum);

        var detalhe = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/os/{personalizado}");
        Assert.Equal(JsonValueKind.Null, detalhe.GetProperty("statusOs").ValueKind);
        Assert.False(detalhe.GetProperty("insumoBaixado").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/admin/os/{personalizado}/abrir", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/admin/os/{personalizado}/abrir", null)).StatusCode);
        var aberta = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/os/{personalizado}");
        Assert.Equal(StatusOs.Aguardando, aberta.GetProperty("statusOs").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/os/nao-existe")).StatusCode);

        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            foreach (var id in new[] { personalizado, comum })
            {
                var pedido = await banco.Pedidos.FindAsync(id);
                if (pedido != null) banco.Pedidos.Remove(pedido);
            }
            await banco.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Conclui_entrega_o_pedido_e_baixa_o_primeiro_insumo()
    {
        await using var fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Executar", "false");
            builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Host=localhost;Port=5432;Database=crialab_api;Username=postgres;Password=@123Mudar");
            builder.UseEnvironment(Environments.Development);
        });

        var semOs = "ped-os-" + Guid.NewGuid().ToString("N")[..8];
        var comOs = "ped-os-" + Guid.NewGuid().ToString("N")[..8];
        string? insumoId = null;
        decimal saldoOriginal = 0;
        try
        {
            await using (var escopo = fabrica.Services.CreateAsyncScope())
            {
                var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
                banco.Pedidos.Add(Novo(semOs, "personalizado"));
                var pedido = Novo(comOs, "personalizado");
                pedido.Os = new PedidoOs { Status = StatusOs.Aguardando, InsumoBaixado = false };
                banco.Pedidos.Add(pedido);
                var insumo = await banco.EstoqueInsumos.OrderBy(x => x.Id).FirstAsync();
                insumoId = insumo.Id;
                saldoOriginal = insumo.Saldo;
                insumo.Saldo = 0.01m;
                await banco.SaveChangesAsync();
            }

            var admin = fabrica.CreateClient();
            var login = await admin.PostAsJsonAsync("/api/conta/entrar", new { email = "crialab.dm@gmail.com", senha = "@123Mudar" });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            var sessao = await login.Content.ReadFromJsonAsync<JsonElement>();
            admin.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());

            var cliente = fabrica.CreateClient();
            var loginCliente = await cliente.PostAsJsonAsync("/api/conta/entrar", new { email = "cliente@crialab.local", senha = "Cliente@123!" });
            Assert.Equal(HttpStatusCode.OK, loginCliente.StatusCode);
            var sessaoCliente = await loginCliente.Content.ReadFromJsonAsync<JsonElement>();
            cliente.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", sessaoCliente.GetProperty("accessToken").GetString());
            Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsync($"/api/admin/os/{semOs}/concluir", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/api/admin/os/nao-existe/concluir", null)).StatusCode);

            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/admin/os/{semOs}/concluir", null)).StatusCode);
            var criado = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/os/{semOs}");
            Assert.Equal(StatusPedido.Entregue, criado.GetProperty("statusPedido").GetString());
            Assert.Equal(StatusOs.Concluida, criado.GetProperty("statusOs").GetString());
            Assert.True(criado.GetProperty("insumoBaixado").GetBoolean());

            await using (var escopo = fabrica.Services.CreateAsyncScope())
            {
                var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
                var saldo = await banco.EstoqueInsumos.Where(x => x.Id == insumoId).Select(x => x.Saldo).FirstAsync();
                Assert.Equal(0m, saldo);
                var insumo = await banco.EstoqueInsumos.FirstAsync(x => x.Id == insumoId);
                insumo.Saldo = 1m;
                await banco.SaveChangesAsync();
            }

            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/admin/os/{comOs}/concluir", null)).StatusCode);
            var existente = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/os/{comOs}");
            Assert.Equal(StatusPedido.Entregue, existente.GetProperty("statusPedido").GetString());
            Assert.Equal(StatusOs.Concluida, existente.GetProperty("statusOs").GetString());
            Assert.True(existente.GetProperty("insumoBaixado").GetBoolean());

            await using (var escopo = fabrica.Services.CreateAsyncScope())
            {
                var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
                var saldo = await banco.EstoqueInsumos.Where(x => x.Id == insumoId).Select(x => x.Saldo).FirstAsync();
                Assert.Equal(0.95m, saldo);
            }
        }
        finally
        {
            await using var escopo = fabrica.Services.CreateAsyncScope();
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            if (insumoId != null)
            {
                var insumo = await banco.EstoqueInsumos.FirstOrDefaultAsync(x => x.Id == insumoId);
                if (insumo != null) insumo.Saldo = saldoOriginal;
            }
            foreach (var id in new[] { semOs, comOs })
            {
                var pedido = await banco.Pedidos.FindAsync(id);
                if (pedido != null) banco.Pedidos.Remove(pedido);
            }
            await banco.SaveChangesAsync();
        }
    }

    private static Pedido Novo(string id, string tipo) => new()
    {
        Id = id,
        UsuarioId = "cliente",
        Status = StatusPedido.Pago,
        CriadoEm = DateTime.UtcNow,
        Total = 10,
        Forma = "pix",
        Itens = [new PedidoItem { Id = id + "-i", PedidoId = id, Titulo = "Peça", Quantidade = 1, PrecoUnitario = 10, Tipo = tipo }]
    };
}
