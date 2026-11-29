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

public class ContaListasTests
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
    public async Task Favorito_da_conta_aparece_e_sai_so_do_dono()
    {
        await using var fabrica = CriarFabrica();
        var cliente = fabrica.CreateClient();
        await EntrarAsync(cliente);
        var produtos = await cliente.GetFromJsonAsync<JsonElement>("/api/loja/produtos");
        var produtoId = produtos.GetProperty("produtos")[0].GetProperty("id").GetString()!;

        var marcado = await cliente.PostAsync($"/api/loja/favoritos/{produtoId}", null);
        Assert.Equal(HttpStatusCode.OK, marcado.StatusCode);

        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/favoritos");
        Assert.Contains(lista.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == produtoId);

        var outro = fabrica.CreateClient();
        await EntrarAsync(outro);
        var alheio = await outro.DeleteAsync($"/api/conta/favoritos/{produtoId}");
        Assert.Equal(HttpStatusCode.NoContent, alheio.StatusCode);
        var segue = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/favoritos");
        Assert.Contains(segue.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == produtoId);

        var removeu = await cliente.DeleteAsync($"/api/conta/favoritos/{produtoId}");
        Assert.Equal(HttpStatusCode.NoContent, removeu.StatusCode);
        var vazio = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/favoritos");
        Assert.DoesNotContain(vazio.GetProperty("itens").EnumerateArray(), x => x.GetProperty("id").GetString() == produtoId);
    }

    [Fact]
    public async Task Orcamento_respondido_com_valor_vira_pedido_e_recusa_fecha()
    {
        await using var fabrica = CriarFabrica();
        var cliente = fabrica.CreateClient();
        var usuarioId = await EntrarAsync(cliente);
        var aceitar = "orc-teste-" + Guid.NewGuid().ToString("N")[..8];
        var recusar = "orc-teste-" + Guid.NewGuid().ToString("N")[..8];
        var aberto = "orc-teste-" + Guid.NewGuid().ToString("N")[..8];
        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var db = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            db.OrcamentosCliente.Add(NovoOrcamento(aceitar, usuarioId, StatusOrcamento.Respondido, 90));
            db.OrcamentosCliente.Add(NovoOrcamento(recusar, usuarioId, StatusOrcamento.Respondido, 40));
            db.OrcamentosCliente.Add(NovoOrcamento(aberto, usuarioId, StatusOrcamento.Aguardando, null));
            await db.SaveChangesAsync();
        }

        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/orcamentos?filtro=abertos");
        Assert.Equal(3, lista.GetProperty("abertos").GetInt32());

        var semValor = await cliente.PostAsync($"/api/conta/orcamentos/{aberto}/aceitar", null);
        Assert.Equal(HttpStatusCode.Conflict, semValor.StatusCode);

        var aceito = await cliente.PostAsync($"/api/conta/orcamentos/{aceitar}/aceitar", null);
        Assert.Equal(HttpStatusCode.OK, aceito.StatusCode);
        var corpo = await aceito.Content.ReadFromJsonAsync<JsonElement>();
        var pedidoId = corpo.GetProperty("pedidoId").GetString();
        var pedidos = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/pedidos?filtro=abertos");
        var pedido = pedidos.GetProperty("pedidos").EnumerateArray().Single(x => x.GetProperty("id").GetString() == pedidoId);
        Assert.Equal("aguardando pagamento", pedido.GetProperty("status").GetString());
        Assert.Equal("orcamento", pedido.GetProperty("forma").GetString());

        var recusado = await cliente.PostAsync($"/api/conta/orcamentos/{recusar}/recusar", null);
        Assert.Equal(HttpStatusCode.OK, recusado.StatusCode);
        Assert.Contains("recusado", await recusado.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Perguntas_separam_as_do_nome_da_pessoa()
    {
        await using var fabrica = CriarFabrica();
        var cliente = fabrica.CreateClient();
        var usuarioId = await EntrarAsync(cliente);
        var nome = "Pessoa " + Guid.NewGuid().ToString("N")[..6];
        var dados = await cliente.PutAsJsonAsync("/api/conta/eu", new { nomeCompleto = nome, telefoneContato = "", documento = "" });
        Assert.Equal(HttpStatusCode.OK, dados.StatusCode);
        var produtos = await cliente.GetFromJsonAsync<JsonElement>("/api/loja/produtos");
        var produtoId = produtos.GetProperty("produtos")[0].GetProperty("id").GetString()!;
        var aguardando = "perg-teste-" + Guid.NewGuid().ToString("N")[..8];
        var respondida = "perg-teste-" + Guid.NewGuid().ToString("N")[..8];
        await using (var escopo = fabrica.Services.CreateAsyncScope())
        {
            var db = escopo.ServiceProvider.GetRequiredService<ContextoAplicacao>();
            db.PerguntasProduto.Add(new PerguntaProduto
            {
                Id = aguardando,
                ProdutoId = produtoId,
                Autor = nome,
                Texto = "Cabe na mesa?",
                Resposta = "",
                CriadoEm = DateTime.UtcNow
            });
            db.PerguntasProduto.Add(new PerguntaProduto
            {
                Id = respondida,
                ProdutoId = produtoId,
                Autor = nome,
                Texto = "Qual a cor?",
                Resposta = "Teal.",
                CriadoEm = DateTime.UtcNow.AddMinutes(-1)
            });
            db.PerguntasProduto.Add(new PerguntaProduto
            {
                Id = "perg-alheia-" + Guid.NewGuid().ToString("N")[..6],
                ProdutoId = produtoId,
                Autor = "Outra pessoa",
                Texto = "Não é desta conta.",
                CriadoEm = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/conta/perguntas?filtro=aguardando");
        Assert.Equal(2, lista.GetProperty("total").GetInt32());
        Assert.Contains(lista.GetProperty("perguntas").EnumerateArray(), x => x.GetProperty("id").GetString() == aguardando);
        Assert.DoesNotContain(lista.GetProperty("perguntas").EnumerateArray(), x => x.GetProperty("id").GetString() == respondida);
        Assert.False(string.IsNullOrWhiteSpace(usuarioId));
    }

    private static OrcamentoCliente NovoOrcamento(string id, string usuarioId, string status, decimal? valor) => new()
    {
        Id = id,
        UsuarioId = usuarioId,
        ProdutoId = "peca",
        Titulo = "Peça da tela",
        Status = status,
        Detalhes = "Medida 8 cm",
        Valor = valor,
        CriadoEm = DateTime.UtcNow
    };

    private static async Task<string> EntrarAsync(HttpClient cliente)
    {
        var email = $"lista.{Guid.NewGuid():N}@teste.crialab.local";
        var cadastro = await cliente.PostAsJsonAsync("/api/conta/cadastrar", new
        {
            nomeCompleto = "Lista tela",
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
