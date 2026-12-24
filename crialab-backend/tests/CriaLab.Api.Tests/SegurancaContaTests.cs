using System.Net;
using System.Net.Http.Json;
using CriaLab.Infrastructure.Identidade;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CriaLab.Api.Tests;

public class SegurancaContaTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string SenhaDeTeste = "Provisoria@123";
    private readonly WebApplicationFactory<Program> _fabrica = fabrica.ComBanco();

    [Fact]
    public async Task Cinco_senhas_erradas_bloqueiam_o_login()
    {
        var cliente = _fabrica.CreateClient();
        var email = $"bloqueio-{Guid.NewGuid():N}@teste.crialab.local";
        var cadastro = await cliente.PostAsJsonAsync("/api/conta/cadastrar", new { nomeCompleto = "Teste", nome = "Teste", email, senha = SenhaDeTeste, confirmarSenha = SenhaDeTeste, confirmacao = SenhaDeTeste });
        cadastro.EnsureSuccessStatusCode();
        for (var tentativa = 0; tentativa < 5; tentativa++)
        {
            var errada = await cliente.PostAsJsonAsync("/api/conta/entrar", new { email, senha = "errada" });
            Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);
        }

        var bloqueada = await cliente.PostAsJsonAsync("/api/conta/entrar", new { email, senha = SenhaDeTeste });
        Assert.Equal(HttpStatusCode.Locked, bloqueada.StatusCode);
    }

    [Fact]
    public async Task Pagamento_simulado_some_quando_desligado()
    {
        await using var semSimulacao = _fabrica.WithWebHostBuilder(builder => builder.UseSetting("Pagamento:PermitirSimulacao", "false"));
        using var cliente = await semSimulacao.EntrarClienteAsync();
        var opcoes = await cliente.LerAsync("/api/conta/pedidos/opcoes");
        Assert.False(opcoes.GetProperty("simularPagamento").GetBoolean());
        var pagar = await cliente.PostAsync("/api/conta/pedidos/ped-qualquer/pagar", null);
        Assert.Equal(HttpStatusCode.NotFound, pagar.StatusCode);
    }

    [Fact]
    public async Task Excesso_de_tentativas_responde_429()
    {
        await using var limitada = _fabrica.WithWebHostBuilder(builder => builder.UseSetting("Limites:TentativasPorMinuto", "2"));
        var cliente = limitada.CreateClient();
        var corpo = new { email = "ninguem@teste.crialab.local", senha = "errada" };
        await cliente.PostAsJsonAsync("/api/conta/entrar", corpo);
        await cliente.PostAsJsonAsync("/api/conta/entrar", corpo);
        var terceira = await cliente.PostAsJsonAsync("/api/conta/entrar", corpo);
        Assert.Equal(HttpStatusCode.TooManyRequests, terceira.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("curta")]
    public void Chave_fraca_impede_a_subida(string chave) =>
        Assert.Throws<InvalidOperationException>(() => new OpcoesJwt { Chave = chave }.ExigirChaveSegura());
}
