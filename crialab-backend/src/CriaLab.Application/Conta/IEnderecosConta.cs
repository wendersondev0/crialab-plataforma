namespace CriaLab.Application.Conta;

public sealed record EnderecoContaItem(string Id, string Rotulo, string Cep, string Linha);

public interface IEnderecosConta
{
    Task<IReadOnlyList<EnderecoContaItem>> ListarAsync(string usuarioId, CancellationToken cancelamento = default);

    Task<EnderecoContaItem?> GuardarAsync(string usuarioId, string? rotulo, string? linha, string? cep, CancellationToken cancelamento = default);

    Task<bool> RemoverAsync(string usuarioId, string id, CancellationToken cancelamento = default);
}
