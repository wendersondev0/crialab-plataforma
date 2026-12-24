using CriaLab.Application.Admin;

namespace CriaLab.Api.Features.Admin;

public static class RespostaAdmin
{
    public static IResult ParaHttp(this ResultadoAdmin resultado)
    {
        if (!resultado.Encontrado)
            return Results.NotFound();
        return resultado.Erros.Count == 0
            ? Results.NoContent()
            : Results.Json(new { erros = resultado.Erros }, statusCode: StatusCodes.Status400BadRequest);
    }

    public static async Task<IResult> ParaHttpAsync(this Task<ResultadoAdmin> resultado) => (await resultado).ParaHttp();
}
