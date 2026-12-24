namespace CriaLab.Application.Admin;

public sealed record UsuarioAdmin(
    string Id, string Nome, string Email, string Telefone, string Documento, IReadOnlyList<string> Papeis,
    bool Bloqueado, bool TemHistorico, bool Eu, DateTime CriadoEm);

public sealed record PapelAdmin(string Nome, int Pessoas, bool Sistema);

public sealed record UsuariosResposta(IReadOnlyList<UsuarioAdmin> Pessoas, IReadOnlyList<PapelAdmin> Papeis);

public sealed record SalvarUsuario(
    string? Nome, string? Email, string? Telefone, string? Documento, string? Senha, string? Confirmar, bool Administrador);

public interface IUsuariosAdmin
{
    Task<UsuariosResposta> ListarAsync(string? busca, string euId, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> CriarAsync(SalvarUsuario pedido);
    Task<ResultadoAdmin> SalvarAsync(string id, SalvarUsuario pedido);
    Task<ResultadoAdmin> AlternarBloqueioAsync(string id, string euId);
    Task<ResultadoAdmin> ApagarAsync(string id, string euId, CancellationToken cancelamento = default);
    Task<ResultadoAdmin> CriarPapelAsync(string? nome);
    Task<ResultadoAdmin> ExcluirPapelAsync(string nome);
    Task<ResultadoAdmin> DefinirPapeisAsync(string id, IReadOnlyList<string>? papeis, string euId);
}
