using CriaLab.Application.Admin;
using CriaLab.Domain.Calculos;
using CriaLab.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace CriaLab.Infrastructure.Admin;

public sealed class MarketingAdmin(ContextoAplicacao db) : IMarketingAdmin
{
    public async Task<MarketingAdminResposta> ObterAsync(CancellationToken cancelamento = default)
    {
        var cupom = await db.Cupons.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync(cancelamento)
            ?? new Cupom { Codigo = RegrasMarketing.CodigoPadrao, Percentual = RegrasMarketing.PercentualPadrao, Ativo = true };
        var parceiros = await db.Parceiros.AsNoTracking().OrderBy(x => x.Nome)
            .Select(x => new ParceiroAdmin(x.Id, x.Nome, x.Url, x.Logo, x.PodeAparecer))
            .ToListAsync(cancelamento);
        var menus = await db.MenusAjuda.AsNoTracking().OrderBy(x => x.Id)
            .Select(x => new MenuAjudaAdmin(x.Id, x.Texto))
            .ToListAsync(cancelamento);
        return new MarketingAdminResposta(
            new CupomAdmin(cupom.Codigo, Math.Round(cupom.Percentual * 100m, 1), cupom.Ativo),
            parceiros,
            menus);
    }

    public async Task<ResultadoAdmin> SalvarCupomAsync(CupomAdmin cupom, CancellationToken cancelamento = default)
    {
        var atual = await db.Cupons.OrderBy(x => x.Id).FirstOrDefaultAsync(cancelamento);
        if (atual is null)
        {
            atual = new Cupom { Id = "cup-" + Guid.NewGuid().ToString("N")[..6] };
            db.Cupons.Add(atual);
        }

        atual.Codigo = RegrasMarketing.Codigo(cupom.Codigo);
        atual.Percentual = RegrasMarketing.Fracao(cupom.Percentual);
        atual.Ativo = cupom.Ativo;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> SalvarParceiroAsync(string? id, SalvarParceiro parceiro, CancellationToken cancelamento = default)
    {
        var nome = (parceiro.Nome ?? "").Trim();
        var url = (parceiro.Url ?? "").Trim();
        var logo = (parceiro.Logo ?? "").Trim();
        if (nome.Length == 0)
            return ResultadoAdmin.Invalido("Informe o nome do parceiro.");
        if (!RegrasMarketing.UrlValida(url))
            return ResultadoAdmin.Invalido("Use um link que comece com http:// ou https://.");

        var atual = id is null
            ? db.Parceiros.Add(new Parceiro { Id = "par-" + Guid.NewGuid().ToString("N")[..8] }).Entity
            : await db.Parceiros.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (atual is null)
            return ResultadoAdmin.Ausente;
        if (logo.Length > 0 && logo != atual.Logo && !RegrasMarketing.LogoValida(logo))
            return ResultadoAdmin.Invalido("Envie o logo pelo campo de imagem.");

        atual.Nome = nome;
        atual.Url = url;
        atual.PodeAparecer = parceiro.PodeAparecer;
        if (logo.Length > 0)
            atual.Logo = logo;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> AlternarParceiroAsync(string id, CancellationToken cancelamento = default)
    {
        var parceiro = await db.Parceiros.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (parceiro is null)
            return ResultadoAdmin.Ausente;
        parceiro.PodeAparecer = !parceiro.PodeAparecer;
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }

    public async Task<ResultadoAdmin> RemoverParceiroAsync(string id, CancellationToken cancelamento = default) =>
        await db.Parceiros.Where(x => x.Id == id).ExecuteDeleteAsync(cancelamento) == 0
            ? ResultadoAdmin.Ausente
            : ResultadoAdmin.Feito;

    public async Task<ResultadoAdmin> SalvarAjudaAsync(string id, string? texto, CancellationToken cancelamento = default)
    {
        var menu = await db.MenusAjuda.FirstOrDefaultAsync(x => x.Id == id, cancelamento);
        if (menu is null)
            return ResultadoAdmin.Ausente;
        menu.Texto = (texto ?? "").Trim();
        await db.SaveChangesAsync(cancelamento);
        return ResultadoAdmin.Feito;
    }
}
