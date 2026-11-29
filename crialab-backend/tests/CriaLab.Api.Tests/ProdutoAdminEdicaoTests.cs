using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CriaLab.Domain.Entidades;
using CriaLab.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CriaLab.Api.Tests;

public class ProdutoAdminEdicaoTests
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
    public async Task Admin_cria_edita_recusa_foto_invalida_e_remove_foto()
    {
        await using var fabrica = CriarFabrica();
        var admin = fabrica.CreateClient();
        await EntrarAdminAsync(admin);

        var rascunhoResposta = await admin.GetAsync("/api/admin/produtos/rascunho");
        var rascunhoTexto = await rascunhoResposta.Content.ReadAsStringAsync();
        Assert.True(rascunhoResposta.IsSuccessStatusCode, rascunhoTexto);
        var rascunho = JsonDocument.Parse(rascunhoTexto).RootElement;
        var id = rascunho.GetProperty("id").GetString()!;
        Assert.Equal("pausado", rascunho.GetProperty("situacao").GetString());

        var semTitulo = await admin.PutAsJsonAsync($"/api/admin/produtos/{id}", new { titulo = "  " });
        Assert.Equal(HttpStatusCode.BadRequest, semTitulo.StatusCode);
        Assert.Contains("Informe o título.", await semTitulo.Content.ReadAsStringAsync());

        var salvo = await admin.PutAsJsonAsync($"/api/admin/produtos/{id}", new
        {
            titulo = "Peça da tela admin",
            descricao = "Descrição da tela",
            categoriaId = rascunho.GetProperty("categoriaId").GetString(),
            modalidadeId = "personalizado",
            situacao = "publicado",
            preco = 12.5m,
            material = "PLA",
            prazoDias = 5,
            aVista = true,
            variacoes = new[]
            {
                new { id = "", nome = "Cor", tipo = "cor", opcoes = new[] { new { id = "", nome = "Teal", hex = "#008080" } } }
            },
            etapas = new[] { new { id = "", nome = "Medida", tipo = "texto", acresce = 2.5m } }
        });
        Assert.Equal(HttpStatusCode.NoContent, salvo.StatusCode);

        var obtido = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/produtos/{id}");
        Assert.Equal("Peça da tela admin", obtido.GetProperty("titulo").GetString());
        Assert.True(obtido.GetProperty("personalizavel").GetBoolean());
        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            var gravado = await banco.Produtos.FindAsync(id);
            Assert.Equal("personalizado", gravado?.Tipo);
        }
        Assert.Equal("Teal", obtido.GetProperty("variacoes")[0].GetProperty("opcoes")[0].GetProperty("nome").GetString());

        using var conteudo = new MultipartFormDataContent();
        conteudo.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("nao-imagem")), "arquivo", "nota.txt");
        var recusado = await admin.PostAsync("/api/admin/uploads/foto", conteudo);
        Assert.Equal(HttpStatusCode.BadRequest, recusado.StatusCode);
        Assert.Contains("Use JPG, PNG, WEBP ou GIF.", await recusado.Content.ReadAsStringAsync());

        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            banco.ProdutoFotos.Add(new ProdutoFoto
            {
                ProdutoId = id,
                Arquivo = "fotos/nao-existe.png",
                Sessao = "2026-11-29",
                Legenda = "Prévia",
                Ordem = 0
            });
            await banco.SaveChangesAsync();
        }

        var comFoto = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/produtos/{id}");
        var fotoId = comFoto.GetProperty("fotos")[0].GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/produtos/{id}/fotos/{fotoId}")).StatusCode);
        var semFoto = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/produtos/{id}");
        Assert.Equal(0, semFoto.GetProperty("fotos").GetArrayLength());

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/produtos/{id}")).StatusCode);
    }

    private static async Task EntrarAdminAsync(HttpClient cliente)
    {
        var login = await cliente.PostAsJsonAsync("/api/conta/entrar", new
        {
            email = "crialab.dm@gmail.com",
            senha = "@123Mudar"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var sessao = await login.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());
    }
}
