using CriaLab.Domain.Entidades;
using CriaLab.Domain.Status;

namespace CriaLab.Domain.Calculos;

public static class ImpressaoCalculo
{
    public static readonly string[] TiposManutencao = ["Bico", "PTFE", "Placa", "Limpeza"];

    private static readonly (string Status, string Rotulo)[] PrioridadeDaMesa =
    [
        (StatusImpressao.Erro, "Com erro"),
        (StatusImpressao.Pausada, "Pausada"),
        (StatusImpressao.Imprimindo, "Imprimindo"),
        (StatusImpressao.NaFila, "Na fila")
    ];

    public static bool Encerrado(string status) => status is StatusImpressao.Concluida or StatusImpressao.Cancelada;

    public static bool Falhou(ImpressaoJob job) => job.Status == StatusImpressao.Concluida && job.Sucesso == false;

    public static bool TemChoque(IEnumerable<ImpressaoJob> jobs, ImpressaoJob atual) =>
        !Encerrado(atual.Status)
        && jobs.Any(outro =>
            outro.Id != atual.Id
            && outro.MaquinaId == atual.MaquinaId
            && !Encerrado(outro.Status)
            && outro.Inicio < atual.Fim
            && atual.Inicio < outro.Fim);

    public static string RotuloDaMaquina(IEnumerable<string> status)
    {
        var presentes = status.ToHashSet();
        return PrioridadeDaMesa.FirstOrDefault(item => presentes.Contains(item.Status)).Rotulo ?? "Disponível";
    }

    public static (int Progresso, int? MinutosRestantes) Andamento(ImpressaoJob job, DateTime agora)
    {
        if (job.Inicio is not { } inicio || job.Fim is not { } fim || fim <= inicio)
            return (0, null);
        var fracao = Math.Clamp((agora - inicio).TotalMinutes / (fim - inicio).TotalMinutes, 0, 1);
        return ((int)Math.Round(fracao * 100), Math.Max(0, (int)Math.Round((fim - agora).TotalMinutes)));
    }

    public static decimal Horas(ImpressaoJob job) =>
        job.Inicio is { } inicio && job.Fim is { } fim && fim > inicio ? (decimal)(fim - inicio).TotalHours : 0;

    public static decimal TaxaDeFalha(int falhas, int concluidas) =>
        concluidas == 0 ? 0 : Math.Round((decimal)falhas / concluidas, 4);
}
