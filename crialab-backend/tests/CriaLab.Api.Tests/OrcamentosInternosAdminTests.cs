using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CriaLab.Domain.Calculos;
using CriaLab.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CriaLab.Api.Tests;

public class OrcamentosInternosAdminTests
{
    [Fact]
    public async Task Cria_lista_e_edita_o_orcamento_interno()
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
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/admin/orcamentos")).StatusCode);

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
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsync("/api/admin/orcamentos", null)).StatusCode);

        string? id = null;
        try
        {
            var criado = await admin.PostAsync("/api/admin/orcamentos", null);
            Assert.Equal(HttpStatusCode.OK, criado.StatusCode);
            id = (await criado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
            Assert.False(string.IsNullOrWhiteSpace(id));

            var lista = await admin.GetFromJsonAsync<JsonElement>("/api/admin/orcamentos");
            Assert.Contains(lista.GetProperty("internos").EnumerateArray(), x => x.GetProperty("id").GetString() == id);
            Assert.True(lista.TryGetProperty("clientes", out _));

            var detalhe = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/orcamentos/{id}");
            Assert.Equal("Novo orçamento", detalhe.GetProperty("nome").GetString());
            Assert.Equal("PLA", detalhe.GetProperty("material").GetString());
            Assert.Equal(60, detalhe.GetProperty("minutos").GetInt32());
            Assert.Equal(20m, detalhe.GetProperty("pesoG").GetDecimal());
            Assert.Equal(0.4m, detalhe.GetProperty("margemSite").GetDecimal());
            Assert.False(detalhe.GetProperty("enviado").GetBoolean());
            var esperado = OrcamentoCalculoHelper.Orcar(85, 20, 0, 0.005m, 0.02m, 0.01m, 60, 0, 0.4m, 0.05m, 0, null);
            Assert.Equal(esperado.Direto, detalhe.GetProperty("calculo").GetProperty("conta").GetProperty("precoSite").GetDecimal());
            Assert.Equal(esperado.Horas, detalhe.GetProperty("calculo").GetProperty("conta").GetProperty("horas").GetInt32());
            await using (var escopo = fabrica.Services.CreateAsyncScope())
            {
                var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
                var temFaixa = await banco.FaixasMarketplace.AnyAsync(x => x.Canal == "Shopee");
                Assert.Equal(!temFaixa, detalhe.GetProperty("calculo").GetProperty("shopee").GetProperty("faixasVazias").GetBoolean());
            }

            var vazio = new
            {
                nome = "  ",
                material = "PLA",
                minutos = 60,
                pesoG = 20m,
                lixoG = 0m,
                precoKg = 85m,
                energiaPorMinuto = 0.005m,
                depreciacao = 0.02m,
                manutencao = 0.01m,
                servico = 0m,
                taxaFalha = 0.05m,
                margemSite = 0.4m,
                descontoPct = 0m,
                freteCanal = 0m,
                enviado = false,
                itens = Array.Empty<object>()
            };
            var recusado = await admin.PutAsJsonAsync($"/api/admin/orcamentos/{id}", vazio);
            Assert.Equal(HttpStatusCode.BadRequest, recusado.StatusCode);
            Assert.Contains("Informe o nome.", await recusado.Content.ReadAsStringAsync());

            var salvar = new
            {
                nome = " Suporte da tela ",
                material = "PETG",
                minutos = 30,
                pesoG = 12.5m,
                lixoG = 1m,
                precoKg = 90m,
                energiaPorMinuto = 0.005m,
                depreciacao = 0.02m,
                manutencao = 0.01m,
                servico = 4m,
                taxaFalha = 0.05m,
                margemSite = 0.4m,
                descontoPct = 95m,
                freteCanal = 8m,
                enviado = true,
                itens = new object[]
                {
                    new { nome = "  ", quantidade = 1m, preco = 2m },
                    new { nome = " Embalagem ", quantidade = 2m, preco = 3m }
                }
            };
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"/api/admin/orcamentos/{id}", salvar)).StatusCode);
            var editado = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/orcamentos/{id}");
            Assert.Equal("Suporte da tela", editado.GetProperty("nome").GetString());
            Assert.Equal("PETG", editado.GetProperty("material").GetString());
            Assert.Equal(90m, editado.GetProperty("descontoPct").GetDecimal());
            Assert.True(editado.GetProperty("enviado").GetBoolean());
            var itens = editado.GetProperty("itens").EnumerateArray().ToList();
            Assert.Single(itens);
            Assert.Equal("Embalagem", itens[0].GetProperty("nome").GetString());
            var comDesconto = OrcamentoCalculoHelper.Orcar(
                90, 12.5m, 1, 0.005m, 0.02m, 0.01m, 30, 4, 0.4m, 0.05m, 0.9m,
                [new OrcamentoCalculoHelper.ItemEntrada { Quantidade = 2, Preco = 3 }]);
            Assert.Equal(comDesconto.Direto, editado.GetProperty("calculo").GetProperty("conta").GetProperty("precoSite").GetDecimal());
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/orcamentos/nao-existe")).StatusCode);
        }
        finally
        {
            if (id != null)
            {
                await using var escopo = fabrica.Services.CreateAsyncScope();
                var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
                var orcamento = await banco.OrcamentosInternos.FindAsync(id);
                if (orcamento != null) banco.OrcamentosInternos.Remove(orcamento);
                await banco.SaveChangesAsync();
            }
        }
    }
}
