using System.Drawing;

namespace MMEntrenamiento.Application.Planes;

public static class ClasificadorColor
{
    public static string? Clasificar(byte r, byte g, byte b)
    {
        var c = Color.FromArgb(r, g, b);
        var luminosidad = c.GetBrightness();
        if (luminosidad > 0.95f) return null;
        // Los grises son relleno de la plantilla, no marcan un ejercicio especial.
        if (c.GetSaturation() < 0.15f) return null;

        return c.GetHue() switch
        {
            < 15 or >= 345 => "rojo",
            < 40 => "naranja",
            < 70 => "amarillo",
            >= 180 and < 250 => "azul",
            >= 250 and < 330 => "violeta",
            _ => "otro"
        };
    }
}

public static class SeleccionPlan
{
    public static bool SemanaCargada(DiaPlan dia, int semana) =>
        dia.Bloques.SelectMany(b => b.Ejercicios)
            .Any(e => e.Semanas[semana - 1] is var s && (s.Repeticiones ?? s.Peso) is not null);

    /// <summary>Primera semana cargada sin fecha de entrenamiento; si todas tienen, la última cargada.</summary>
    public static int? SemanaSugerida(DiaPlan dia)
    {
        var cargadas = Enumerable.Range(1, 4).Where(s => SemanaCargada(dia, s)).ToList();
        if (cargadas.Count == 0) return null;
        var pendiente = cargadas.FirstOrDefault(s => dia.FechasEntrenado[s - 1] is null);
        return pendiente > 0 ? pendiente : cargadas[^1];
    }

    public static Apertura Abrir(IReadOnlyList<DiaPlan> dias)
    {
        var sugeridas = dias.Select(d => (Dia: d, Semana: SemanaSugerida(d)))
            .Where(x => x.Semana is not null)
            .ToList();
        if (sugeridas.Count == 0) return new(dias.Count > 0 ? dias[0].Numero : 1, 1);

        var pendientes = sugeridas
            .Where(x => x.Dia.FechasEntrenado[x.Semana!.Value - 1] is null)
            .OrderBy(x => x.Semana).ThenBy(x => x.Dia.Numero)
            .ToList();

        var elegido = pendientes.Count > 0 ? pendientes[0] : sugeridas[0];
        return new(elegido.Dia.Numero, elegido.Semana!.Value);
    }
}
