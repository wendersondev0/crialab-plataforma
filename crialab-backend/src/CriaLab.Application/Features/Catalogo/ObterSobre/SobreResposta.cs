namespace CriaLab.Application.Features.Catalogo.ObterSobre;

public sealed record SobreResposta(
    IdentidadeSobreResposta Identidade,
    IReadOnlyList<ParceiroSobreResposta> Parceiros);

public sealed record IdentidadeSobreResposta(
    string Nome,
    string Cnpj,
    string Email,
    string Telefone,
    string Whatsapp,
    string Instagram,
    string Tiktok,
    string Youtube,
    string Shopee,
    string MercadoLivre,
    string Endereco,
    string Horario);

public sealed record ParceiroSobreResposta(string Id, string Nome, string Logo, string Url);
