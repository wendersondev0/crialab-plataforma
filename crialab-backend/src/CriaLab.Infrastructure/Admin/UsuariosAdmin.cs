using CriaLab.Application.Admin;
using CriaLab.Application.Identidade;
using CriaLab.Domain.Identidade;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class UsuariosAdmin(
    UserManager<UsuarioAplicacao> usuarios,
    RoleManager<IdentityRole> papeis,
    ISessaoRefresh sessoes,
    ContextoAplicacao db) : IUsuariosAdmin
{
    private const int AnosDeBloqueio = 100;
    private const string FaltaAdministrador = "A oficina precisa de pelo menos uma pessoa com o papel Administrador.";

    public async Task<UsuariosResposta> ListarAsync(string? busca, string euId, CancellationToken cancelamento = default)
    {
        var papelPorId = await db.Roles.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name ?? "", cancelamento);
        var vinculos = (await db.UserRoles.AsNoTracking().ToListAsync(cancelamento)).ToLookup(x => x.UserId, x => papelPorId[x.RoleId]);
        var comHistorico = (await db.Pedidos.Select(x => x.UsuarioId)
            .Union(db.OrcamentosCliente.Select(x => x.UsuarioId))
            .ToListAsync(cancelamento)).ToHashSet();
        var termo = (busca ?? "").Trim();
        var pessoas = await usuarios.Users.AsNoTracking().OrderBy(x => x.NomeCompleto).ThenBy(x => x.Email).ToListAsync(cancelamento);

        return new UsuariosResposta(
            pessoas.Where(x => Combina(x, termo)).Select(x => new UsuarioAdmin(
                x.Id, NomeDe(x), x.Email ?? "", x.TelefoneContato ?? "", x.Documento ?? "", vinculos[x.Id].Order().ToList(),
                Bloqueado(x), comHistorico.Contains(x.Id), x.Id == euId, x.CriadoEm)).ToList(),
            papelPorId.Values
                .Select(x => new PapelAdmin(x, vinculos.Count(pessoa => pessoa.Contains(x)), RegrasConta.PapelDoSistema(x)))
                .OrderByDescending(x => x.Sistema).ThenBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase)
                .ToList());
    }

    public async Task<ResultadoAdmin> CriarAsync(SalvarUsuario pedido)
    {
        var usuario = new UsuarioAplicacao { EmailConfirmed = true };
        var erros = Preencher(usuario, pedido);
        if (string.IsNullOrEmpty(pedido.Senha))
            erros.Add("Informe a senha.");
        if (erros.Count > 0)
            return ResultadoAdmin.Invalido([.. erros]);

        usuario.UserName = usuario.Email = Limpo(pedido.Email);
        await using var transacao = await db.Database.BeginTransactionAsync();
        var criado = await usuarios.CreateAsync(usuario, pedido.Senha!);
        if (!criado.Succeeded)
            return Recusado(criado);
        var vinculado = await usuarios.AddToRolesAsync(usuario, pedido.Administrador ? [Papeis.Usuario, Papeis.Administrador] : [Papeis.Usuario]);
        if (!vinculado.Succeeded)
            return Recusado(vinculado);
        await transacao.CommitAsync();
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> SalvarAsync(string id, SalvarUsuario pedido)
    {
        var usuario = await usuarios.FindByIdAsync(id);
        if (usuario is null)
            return ResultadoAdmin.Ausente;
        var erros = Preencher(usuario, pedido);
        if (erros.Count > 0)
            return ResultadoAdmin.Invalido([.. erros]);

        await using var transacao = await db.Database.BeginTransactionAsync();
        usuario.UserName = usuario.Email = Limpo(pedido.Email);
        var atualizado = await usuarios.UpdateAsync(usuario);
        if (!atualizado.Succeeded)
            return Recusado(atualizado);
        if (!string.IsNullOrEmpty(pedido.Senha))
        {
            var token = await usuarios.GeneratePasswordResetTokenAsync(usuario);
            var trocada = await usuarios.ResetPasswordAsync(usuario, token, pedido.Senha);
            if (!trocada.Succeeded)
                return Recusado(trocada);
            await sessoes.RemoverAsync(usuario);
        }

        await transacao.CommitAsync();
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> AlternarBloqueioAsync(string id, string euId)
    {
        if (id == euId)
            return ResultadoAdmin.Invalido("Você não pode bloquear a sua própria conta.");
        var usuario = await usuarios.FindByIdAsync(id);
        if (usuario is null)
            return ResultadoAdmin.Ausente;
        if (Bloqueado(usuario))
            return Resultado(await usuarios.SetLockoutEndDateAsync(usuario, null));
        if (await UnicoAdministradorAsync(usuario, somenteAtivos: true))
            return ResultadoAdmin.Invalido("A oficina precisa de pelo menos uma pessoa com acesso de administrador.");

        await usuarios.SetLockoutEnabledAsync(usuario, true);
        var bloqueado = await usuarios.SetLockoutEndDateAsync(usuario, DateTimeOffset.UtcNow.AddYears(AnosDeBloqueio));
        await sessoes.RemoverAsync(usuario);
        return Resultado(bloqueado);
    }

    public async Task<ResultadoAdmin> ApagarAsync(string id, string euId, CancellationToken cancelamento = default)
    {
        if (id == euId)
            return ResultadoAdmin.Invalido("Você não pode apagar a sua própria conta.");
        var usuario = await usuarios.FindByIdAsync(id);
        if (usuario is null)
            return ResultadoAdmin.Ausente;
        if (await UnicoAdministradorAsync(usuario, somenteAtivos: false))
            return ResultadoAdmin.Invalido(FaltaAdministrador);
        if (await db.Pedidos.AnyAsync(x => x.UsuarioId == id, cancelamento) || await db.OrcamentosCliente.AnyAsync(x => x.UsuarioId == id, cancelamento))
            return ResultadoAdmin.Invalido("Essa conta tem pedidos ou orçamentos. Bloqueie em vez de apagar.");

        await using var transacao = await db.Database.BeginTransactionAsync(cancelamento);
        await db.Favoritos.Where(x => x.UsuarioId == id).ExecuteDeleteAsync(cancelamento);
        await db.EnderecosCliente.Where(x => x.UsuarioId == id).ExecuteDeleteAsync(cancelamento);
        var apagado = await usuarios.DeleteAsync(usuario);
        if (!apagado.Succeeded)
            return Recusado(apagado);
        await transacao.CommitAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> CriarPapelAsync(string? nome)
    {
        var limpo = Limpo(nome);
        if (!RegrasConta.PapelValido(limpo))
            return ResultadoAdmin.Invalido("Use de 2 a 40 letras ou números. Pode ter espaço, hífen ou _.");
        if (await papeis.RoleExistsAsync(limpo))
            return ResultadoAdmin.Invalido("Esse papel já existe.");
        return Resultado(await papeis.CreateAsync(new IdentityRole(limpo)));
    }

    public async Task<ResultadoAdmin> ExcluirPapelAsync(string nome)
    {
        if (RegrasConta.PapelDoSistema(nome))
            return ResultadoAdmin.Invalido("Usuário e Administrador são papéis do sistema.");
        var papel = await papeis.FindByNameAsync(nome);
        if (papel is null)
            return ResultadoAdmin.Ausente;
        if (await db.UserRoles.AnyAsync(x => x.RoleId == papel.Id))
            return ResultadoAdmin.Invalido("Tire esse papel das pessoas antes de apagar.");
        return Resultado(await papeis.DeleteAsync(papel));
    }

    public async Task<ResultadoAdmin> DefinirPapeisAsync(string id, IReadOnlyList<string>? escolhidos, string euId)
    {
        var usuario = await usuarios.FindByIdAsync(id);
        if (usuario is null)
            return ResultadoAdmin.Ausente;
        var pedidos = (escolhidos ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var catalogo = await papeis.Roles.Select(x => x.Name!).ToListAsync();
        var novos = catalogo.Where(pedidos.Contains).ToList();
        var atuais = await usuarios.GetRolesAsync(usuario);
        if (atuais.Contains(Papeis.Administrador) && !novos.Contains(Papeis.Administrador))
        {
            if (id == euId)
                return ResultadoAdmin.Invalido("Você não pode tirar Administrador da sua própria conta.");
            if (await UnicoAdministradorAsync(usuario, somenteAtivos: true))
                return ResultadoAdmin.Invalido(FaltaAdministrador);
        }

        await using var transacao = await db.Database.BeginTransactionAsync();
        var retirados = await usuarios.RemoveFromRolesAsync(usuario, atuais.Except(novos));
        if (!retirados.Succeeded)
            return Recusado(retirados);
        var incluidos = await usuarios.AddToRolesAsync(usuario, novos.Except(atuais));
        if (!incluidos.Succeeded)
            return Recusado(incluidos);
        await transacao.CommitAsync();
        return ResultadoAdmin.Feito;
    }

    private static string Limpo(string? texto) => (texto ?? "").Trim();

    private static string NomeDe(UsuarioAplicacao usuario) =>
        string.IsNullOrWhiteSpace(usuario.NomeCompleto) ? usuario.Email ?? "Pessoa" : usuario.NomeCompleto.Trim();

    private static bool Bloqueado(UsuarioAplicacao usuario) => usuario.LockoutEnd > DateTimeOffset.UtcNow;

    private static bool Combina(UsuarioAplicacao usuario, string termo) =>
        new[] { usuario.NomeCompleto, usuario.Email, usuario.TelefoneContato, usuario.Documento }
            .Any(texto => (texto ?? "").Contains(termo, StringComparison.CurrentCultureIgnoreCase));

    private static List<string> Preencher(UsuarioAplicacao usuario, SalvarUsuario pedido)
    {
        var telefone = Limpo(pedido.Telefone);
        var documento = Limpo(pedido.Documento);
        var erros = RegrasConta.Validar(Limpo(pedido.Nome), Limpo(pedido.Email), telefone, documento).ToList();
        if ((pedido.Senha ?? "") != (pedido.Confirmar ?? ""))
            erros.Add("As senhas não conferem.");
        if (erros.Count > 0)
            return erros;
        usuario.NomeCompleto = Limpo(pedido.Nome);
        usuario.TelefoneContato = telefone.Length == 0 ? null : telefone;
        usuario.Documento = documento.Length == 0 ? null : documento;
        return erros;
    }

    private static ResultadoAdmin Recusado(IdentityResult resultado) =>
        ResultadoAdmin.Invalido(resultado.Errors.Select(x => x.Description).Distinct().ToArray());

    private static ResultadoAdmin Resultado(IdentityResult resultado) => resultado.Succeeded ? ResultadoAdmin.Feito : Recusado(resultado);

    private async Task<bool> UnicoAdministradorAsync(UsuarioAplicacao usuario, bool somenteAtivos)
    {
        var administradores = await usuarios.GetUsersInRoleAsync(Papeis.Administrador);
        var outros = administradores.Where(x => x.Id != usuario.Id && !(somenteAtivos && Bloqueado(x)));
        return administradores.Any(x => x.Id == usuario.Id) && !outros.Any();
    }
}
