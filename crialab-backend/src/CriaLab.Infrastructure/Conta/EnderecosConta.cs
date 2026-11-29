using CriaLab.Application.Conta;
using CriaLab.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Conta;

public sealed class EnderecosConta(ContextoAplicacao db) : IEnderecosConta
{
    public async Task<IReadOnlyList<EnderecoContaItem>> ListarAsync(string usuarioId, CancellationToken cancelamento = default)
    {
        return await db.EnderecosCliente.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId)
            .OrderBy(x => x.Id)
            .Select(x => new EnderecoContaItem(x.Id, x.Rotulo, x.Cep, x.Linha))
            .ToListAsync(cancelamento);
    }

    public async Task<EnderecoContaItem?> GuardarAsync(
        string usuarioId,
        string? rotulo,
        string? linha,
        string? cep,
        CancellationToken cancelamento = default)
    {
        var texto = linha?.Trim() ?? "";
        var digitos = new string((cep ?? "").Where(char.IsDigit).ToArray());
        if (texto.Length == 0 || digitos.Length == 0)
            return null;

        var item = new EnderecoCliente
        {
            Id = "end-" + Guid.NewGuid().ToString("N")[..8],
            UsuarioId = usuarioId,
            Rotulo = string.IsNullOrWhiteSpace(rotulo) ? "Extra" : rotulo.Trim(),
            Linha = texto,
            Cep = digitos
        };
        db.EnderecosCliente.Add(item);
        await db.SaveChangesAsync(cancelamento);
        return new EnderecoContaItem(item.Id, item.Rotulo, item.Cep, item.Linha);
    }

    public async Task<bool> RemoverAsync(string usuarioId, string id, CancellationToken cancelamento = default)
    {
        var item = await db.EnderecosCliente.FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId, cancelamento);
        if (item is null)
            return false;

        db.EnderecosCliente.Remove(item);
        await db.SaveChangesAsync(cancelamento);
        return true;
    }
}
