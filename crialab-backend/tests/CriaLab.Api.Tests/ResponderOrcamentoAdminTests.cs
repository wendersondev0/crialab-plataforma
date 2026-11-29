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

public class ResponderOrcamentoAdminTests
{
    [Fact]
    public async Task Admin_devolve_o_valor_e_marca_respondido()
    {
        await using var fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:Executar", "false");
            builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Host=localhost;Port=5432;Database=crialab_api;Username=postgres;Password=@123Mudar");
            builder.UseEnvironment(Environments.Development);
        });
        var admin = fabrica.CreateClient();
        var login = await admin.PostAsJsonAsync("/api/conta/entrar", new { email = "crialab.dm@gmail.com", senha = "@123Mudar" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sessao = await login.Content.ReadFromJsonAsync<JsonElement>();
        admin.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());

        var id = "orc-adm-" + Guid.NewGuid().ToString("N")[..8];
        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            banco.OrcamentosCliente.Add(new OrcamentoCliente
            {
                Id = id,
                UsuarioId = "cliente",
                ProdutoId = "peca",
                Titulo = "Peça da tela admin",
                Status = StatusOrcamento.Aguardando,
                Detalhes = "Medida 8 cm",
                CriadoEm = DateTime.UtcNow
            });
            await banco.SaveChangesAsync();
        }

        var resposta = await admin.PostAsJsonAsync($"/api/admin/pedidos/orcamentos/{id}/responder", new { valor = 180m });
        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        var lista = await admin.GetFromJsonAsync<JsonElement>("/api/admin/pedidos");
        var item = lista.GetProperty("orcamentos").EnumerateArray().Single(x => x.GetProperty("id").GetString() == id);
        Assert.Equal("respondido", item.GetProperty("status").GetString());
        Assert.Equal(180m, item.GetProperty("valor").GetDecimal());

        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            var gravado = await banco.OrcamentosCliente.FindAsync(id);
            if (gravado != null)
                banco.OrcamentosCliente.Remove(gravado);
            await banco.SaveChangesAsync();
        }
    }
}
