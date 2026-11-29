using CriaLab.Application;

namespace CriaLab.Application.Features.Catalogo.ObterSobre;

public sealed class ObterSobreHandler(ILeitorSql sql)
{
    public async Task<SobreResposta> ExecutarAsync()
    {
        var identidades = await sql.ConsultarAsync<IdentidadeLinha>("""
            SELECT nome, cnpj, email, telefone, whatsapp, instagram, tiktok, youtube,
                   shopee, mercado_livre, endereco, horario
            FROM loja_identidades
            ORDER BY id
            LIMIT 1
            """);
        var identidade = identidades.FirstOrDefault();
        var parceiros = (await sql.ConsultarAsync<ParceiroLinha>("""
            SELECT id, nome, logo, url
            FROM parceiros
            WHERE pode_aparecer
            ORDER BY nome
            """))
            .Select(x => new ParceiroSobreResposta(x.Id, x.Nome, x.Logo, x.Url))
            .ToList();

        return new SobreResposta(
            new IdentidadeSobreResposta(
                identidade?.Nome ?? "",
                identidade?.Cnpj ?? "",
                identidade?.Email ?? "",
                identidade?.Telefone ?? "",
                identidade?.Whatsapp ?? "",
                identidade?.Instagram ?? "",
                identidade?.Tiktok ?? "",
                identidade?.Youtube ?? "",
                identidade?.Shopee ?? "",
                identidade?.MercadoLivre ?? "",
                identidade?.Endereco ?? "",
                identidade?.Horario ?? ""),
            parceiros);
    }

    private sealed class IdentidadeLinha
    {
        public string Nome { get; set; } = "";
        public string Cnpj { get; set; } = "";
        public string Email { get; set; } = "";
        public string Telefone { get; set; } = "";
        public string Whatsapp { get; set; } = "";
        public string Instagram { get; set; } = "";
        public string Tiktok { get; set; } = "";
        public string Youtube { get; set; } = "";
        public string Shopee { get; set; } = "";
        public string MercadoLivre { get; set; } = "";
        public string Endereco { get; set; } = "";
        public string Horario { get; set; } = "";
    }

    private sealed class ParceiroLinha
    {
        public string Id { get; set; } = "";
        public string Nome { get; set; } = "";
        public string Logo { get; set; } = "";
        public string Url { get; set; } = "";
    }
}
