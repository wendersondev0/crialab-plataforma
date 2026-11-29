using System.Security.Claims;
using CriaLab.Application.Identidade;
using CriaLab.Domain.Identidade;
using Microsoft.AspNetCore.Identity;

namespace CriaLab.Application.Features.Identidade.AtualizarDados;

public sealed class AtualizarDadosHandler(UserManager<UsuarioAplicacao> usuarios)
{
    public async Task<ResultadoIdentidade<UsuarioResposta>> ExecutarAsync(ClaimsPrincipal principal, AtualizarDadosPedido pedido)
    {
        var id = usuarios.GetUserId(principal);
        if (string.IsNullOrWhiteSpace(id))
        {
            return ResultadoIdentidade<UsuarioResposta>.Falha(401, "Não autenticado.");
        }

        var usuario = await usuarios.FindByIdAsync(id);
        if (usuario is null)
        {
            return ResultadoIdentidade<UsuarioResposta>.Falha(401, "Não autenticado.");
        }

        usuario.NomeCompleto = pedido.NomeCompleto?.Trim() ?? "";
        usuario.TelefoneContato = Limpar(pedido.TelefoneContato);
        usuario.Documento = Limpar(pedido.Documento);
        var atualizacao = await usuarios.UpdateAsync(usuario);
        if (!atualizacao.Succeeded)
        {
            return ResultadoIdentidade<UsuarioResposta>.Falha(400, atualizacao.Errors.Select(e => e.Description).ToArray());
        }

        var papeis = await usuarios.GetRolesAsync(usuario);
        return ResultadoIdentidade<UsuarioResposta>.Ok(
            new UsuarioResposta(usuario.Id, usuario.Email!, usuario.NomeCompleto, usuario.TelefoneContato, usuario.Documento, papeis.ToArray()));
    }

    private static string? Limpar(string? valor)
    {
        var texto = valor?.Trim();
        return string.IsNullOrEmpty(texto) ? null : texto;
    }
}
