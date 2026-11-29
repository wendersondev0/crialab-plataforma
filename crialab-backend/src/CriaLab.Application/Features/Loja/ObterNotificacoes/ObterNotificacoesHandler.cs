using CriaLab.Application;
using CriaLab.Domain.Calculos;

namespace CriaLab.Application.Features.Loja.ObterNotificacoes;

public sealed record NotificacoesResposta(IReadOnlyList<AvisoTopo> Itens);

public sealed class ObterNotificacoesHandler(ILeitorSql sql)
{
    public async Task<NotificacoesResposta> ExecutarAsync(string? usuarioId)
    {
        if (string.IsNullOrEmpty(usuarioId))
            return new NotificacoesResposta([]);

        var nomes = await sql.ConsultarAsync<NomeLinha>(
            "SELECT nome_completo FROM asp_net_users WHERE id = @id",
            new { id = usuarioId });
        var orcamentos = await sql.ConsultarAsync<OrcamentoLinha>("""
            SELECT titulo, status, criado_em
            FROM orcamentos_cliente
            WHERE usuario_id = @id
            """, new { id = usuarioId });
        var pedidos = await sql.ConsultarAsync<PedidoLinha>("""
            SELECT status, criado_em
            FROM pedidos
            WHERE usuario_id = @id
            """, new { id = usuarioId });
        var nome = nomes.FirstOrDefault()?.NomeCompleto ?? "";
        var perguntas = string.IsNullOrWhiteSpace(nome)
            ? []
            : await sql.ConsultarAsync<PerguntaLinha>("""
                SELECT autor, resposta, criado_em
                FROM perguntas_produto
                WHERE autor = @nome
                """, new { nome });

        return new NotificacoesResposta(NotificacoesTopo.Montar(
            orcamentos.Select(x => new OrcamentoAviso(x.Titulo, x.Status, x.CriadoEm)),
            pedidos.Select(x => new PedidoAviso(x.Status, x.CriadoEm)),
            perguntas.Select(x => new PerguntaAviso(x.Autor, x.Resposta, x.CriadoEm)),
            nome));
    }

    private sealed class NomeLinha
    {
        public string NomeCompleto { get; set; } = "";
    }

    private sealed class OrcamentoLinha
    {
        public string Titulo { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime CriadoEm { get; set; }
    }

    private sealed class PedidoLinha
    {
        public string Status { get; set; } = "";
        public DateTime CriadoEm { get; set; }
    }

    private sealed class PerguntaLinha
    {
        public string Autor { get; set; } = "";
        public string Resposta { get; set; } = "";
        public DateTime CriadoEm { get; set; }
    }
}
