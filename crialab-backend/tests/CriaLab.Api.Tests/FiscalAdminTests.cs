using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;
using CriaLab.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CriaLab.Api.Tests;

public class FiscalAdminTests
{
    [Fact]
    public async Task Filtra_revisa_a_nota_e_exporta_csv()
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
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/admin/fiscal")).StatusCode);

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

        var marca = "fis" + Guid.NewGuid().ToString("N")[..6];
        var pago = "ped-" + marca + "-p";
        var novo = "ped-" + marca + "-n";
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync($"/api/admin/fiscal?q={marca}")).StatusCode);
            await using (var escopo = fabrica.Services.CreateAsyncScope())
            {
                var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
                banco.Pedidos.Add(Novo(pago, StatusPedido.Pago, "personalizado", "Rua da nota"));
                banco.Pedidos.Add(Novo(novo, StatusPedido.Novo, "pronto", "Rua sem recibo"));
                await banco.SaveChangesAsync();
            }

            var lista = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/fiscal?q={marca}");
            Assert.False(string.IsNullOrWhiteSpace(lista.GetProperty("cnpj").GetString()));
            Assert.Contains(lista.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == pago && x.GetProperty("temRecibo").GetBoolean() && x.GetProperty("notaEstado").GetString() == "pendente" && x.GetProperty("personalizado").GetBoolean());
            var semRecibo = lista.GetProperty("itens").EnumerateArray().Single(x => x.GetProperty("id").GetString() == novo);
            Assert.False(semRecibo.GetProperty("temRecibo").GetBoolean());
            Assert.Equal("nao_aplicavel", semRecibo.GetProperty("notaEstado").GetString());

            var soRecibo = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/fiscal?q={marca}&doc=recibo");
            Assert.Contains(soRecibo.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == pago);
            Assert.DoesNotContain(soRecibo.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == novo);

            var vazio = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/fiscal?q={marca}-ausente");
            Assert.Equal(0, vazio.GetProperty("itens").GetArrayLength());

            var recusado = await admin.PostAsJsonAsync($"/api/admin/fiscal/{novo}/nota", new { nota = "revisada" });
            Assert.Equal(HttpStatusCode.BadRequest, recusado.StatusCode);
            Assert.Contains("Recibo liberado após o pagamento.", await recusado.Content.ReadAsStringAsync());
            Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync("/api/admin/fiscal/nao-existe/nota", new { nota = "revisada" })).StatusCode);

            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"/api/admin/fiscal/{pago}/nota", new { nota = "revisada" })).StatusCode);
            var revisada = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/fiscal?q={marca}&nota=revisada");
            Assert.Contains(revisada.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == pago && x.GetProperty("notaEstado").GetString() == "revisada");

            var csv = await admin.GetAsync($"/api/admin/fiscal/csv?q={marca}");
            Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
            var bytes = await csv.Content.ReadAsByteArrayAsync();
            Assert.Equal(0xEF, bytes[0]);
            var texto = Encoding.UTF8.GetString(bytes);
            Assert.Contains("id;status;criado_em;total;nota;endereco;itens", texto);
            Assert.Contains(pago, texto);
            Assert.Contains("revisada", texto);
            Assert.Contains("12.50", texto);
            Assert.Contains("nao_aplicavel", texto);

            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"/api/admin/fiscal/{pago}/nota", new { nota = "pendente" })).StatusCode);
        }
        finally
        {
            await using var escopo = fabrica.Services.CreateAsyncScope();
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            foreach (var id in new[] { pago, novo })
            {
                var pedido = await banco.Pedidos.FindAsync(id);
                if (pedido != null) banco.Pedidos.Remove(pedido);
            }
            await banco.SaveChangesAsync();
        }
    }

    private static Pedido Novo(string id, string status, string tipo, string endereco) => new()
    {
        Id = id,
        UsuarioId = "cliente",
        Status = status,
        CriadoEm = DateTime.UtcNow,
        Total = 12.5m,
        Forma = "pix",
        Endereco = endereco,
        Itens = [new PedidoItem { Id = id + "-i", PedidoId = id, Titulo = "Peça fiscal", Quantidade = 2, PrecoUnitario = 6.25m, Tipo = tipo }]
    };
}
