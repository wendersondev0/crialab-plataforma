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

public class ContaEnderecosEPedidosTests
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
    public async Task Endereco_entra_soma_e_sai_so_do_dono()
    {
        await using var fabrica = CriarFabrica();
        var cliente = fabrica.CreateClient();
        await EntrarAsync(cliente, fabrica);

        var vazio = await cliente.PostAsJsonAsync("/api/conta/enderecos", new { rotulo = "Casa", linha = " ", cep = "abc" });
        Assert.Equal(HttpStatusCode.BadRequest, vazio.StatusCode);
        Assert.Contains("Informe o endereço completo.", await vazio.Content.ReadAsStringAsync());

        var criado = await cliente.PostAsJsonAsync("/api/conta/enderecos", new
        {
            rotulo = "  ",
            linha = " Rua da tela, 10 ",
            cep = "29.010-000"
        });
        Assert.Equal(HttpStatusCode.OK, criado.StatusCode);
        var item = await criado.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Extra", item.GetProperty("rotulo").GetString());
        Assert.Equal("29010000", item.GetProperty("cep").GetString());
        Assert.Equal("Rua da tela, 10", item.GetProperty("linha").GetString());
        var id = item.GetProperty("id").GetString()!;

        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/enderecos");
        Assert.Contains(lista.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == id);

        var outro = fabrica.CreateClient();
        await EntrarAsync(outro, fabrica);
        var alheio = await outro.DeleteAsync($"/api/conta/enderecos/{id}");
        Assert.Equal(HttpStatusCode.NotFound, alheio.StatusCode);

        var removeu = await cliente.DeleteAsync($"/api/conta/enderecos/{id}");
        Assert.Equal(HttpStatusCode.NoContent, removeu.StatusCode);
    }

    [Fact]
    public async Task Pedidos_filtram_e_mudam_so_os_status_permitidos()
    {
        await using var fabrica = CriarFabrica();
        var cliente = fabrica.CreateClient();
        var usuarioId = await EntrarAsync(cliente, fabrica);
        var aberto = "ped-teste-" + Guid.NewGuid().ToString("N")[..8];
        var entregue = "ped-teste-" + Guid.NewGuid().ToString("N")[..8];
        var cancelar = "ped-teste-" + Guid.NewGuid().ToString("N")[..8];
        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var db = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            db.Pedidos.Add(Novo(aberto, usuarioId, StatusPedido.AguardandoPagamento));
            db.Pedidos.Add(Novo(entregue, usuarioId, StatusPedido.Entregue));
            db.Pedidos.Add(Novo(cancelar, usuarioId, StatusPedido.Novo));
            await db.SaveChangesAsync();
        }

        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/pedidos?filtro=abertos");
        Assert.Equal("abertos", lista.GetProperty("filtro").GetString());
        Assert.Contains(lista.GetProperty("pedidos").EnumerateArray(), x => x.GetProperty("id").GetString() == aberto);
        Assert.DoesNotContain(lista.GetProperty("pedidos").EnumerateArray(), x => x.GetProperty("id").GetString() == entregue);

        var pago = await cliente.PostAsync($"/api/conta/pedidos/{aberto}/pagar", null);
        Assert.Equal(HttpStatusCode.OK, pago.StatusCode);
        Assert.Contains("pago", await pago.Content.ReadAsStringAsync());

        var pagarDeNovo = await cliente.PostAsync($"/api/conta/pedidos/{aberto}/pagar", null);
        Assert.Equal(HttpStatusCode.Conflict, pagarDeNovo.StatusCode);

        var devolverAberto = await cliente.PostAsync($"/api/conta/pedidos/{aberto}/devolver", null);
        Assert.Equal(HttpStatusCode.Conflict, devolverAberto.StatusCode);

        var devolvido = await cliente.PostAsync($"/api/conta/pedidos/{entregue}/devolver", null);
        Assert.Equal(HttpStatusCode.OK, devolvido.StatusCode);
        Assert.Contains("devolvido", await devolvido.Content.ReadAsStringAsync());

        var cancelarPago = await cliente.PostAsync($"/api/conta/pedidos/{aberto}/cancelar", null);
        Assert.Equal(HttpStatusCode.Conflict, cancelarPago.StatusCode);
        var cancelado = await cliente.PostAsync($"/api/conta/pedidos/{cancelar}/cancelar", null);
        Assert.Equal(HttpStatusCode.OK, cancelado.StatusCode);
        Assert.Contains("cancelado", await cancelado.Content.ReadAsStringAsync());
    }

    private static Pedido Novo(string id, string usuarioId, string status) => new()
    {
        Id = id,
        UsuarioId = usuarioId,
        Status = status,
        CriadoEm = DateTime.UtcNow,
        Total = 10,
        Forma = "pix",
        Endereco = "Rua da tela, 10",
        Cep = "29010000",
        FreteNome = "PAC",
        Itens =
        [
            new PedidoItem
            {
                Id = id + "-item",
                PedidoId = id,
                ProdutoId = "peca",
                Titulo = "Peça da tela",
                Quantidade = 2,
                PrecoUnitario = 5
            }
        ]
    };

    private static async Task<string> EntrarAsync(HttpClient cliente, WebApplicationFactory<Program> fabrica)
    {
        var email = $"conta.{Guid.NewGuid():N}@teste.crialab.local";
        var cadastro = await cliente.PostAsJsonAsync("/api/conta/cadastrar", new
        {
            nomeCompleto = "Conta tela",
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
