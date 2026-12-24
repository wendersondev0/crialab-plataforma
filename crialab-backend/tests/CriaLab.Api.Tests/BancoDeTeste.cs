[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]

namespace CriaLab.Api.Tests;

public static class BancoDeTeste
{
    private const string VariavelDoNome = "CRIALAB_BANCO_TESTE";
    private const string NomePadrao = "crialab_api_teste";

    public static string Conexao { get; } =
        $"Host=localhost;Port=5432;Database={Environment.GetEnvironmentVariable(VariavelDoNome) ?? NomePadrao};Username=postgres;Password=@123Mudar";
}
