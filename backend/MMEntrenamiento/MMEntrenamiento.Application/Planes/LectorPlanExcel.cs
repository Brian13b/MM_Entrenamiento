using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

namespace MMEntrenamiento.Application.Planes;

/// <summary>
/// Convierte el Excel de planes en el modelo que muestra la app.
/// Columnas: A = bloque, B = ejercicio, C-E / F-H / I-K / L-N = semanas 1 a 4 (serie, rep, peso).
/// </summary>
public static partial class LectorPlanExcel
{
    private static readonly int[] ColumnaSemana = [3, 6, 9, 12];

    [GeneratedRegex(@"^\s*meso\s*(\d+)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex NombreMeso();

    [GeneratedRegex(@"^DIA\s*(\d+)\s*(?:[-–—:]\s*(.*))?$")]
    private static partial Regex EncabezadoDia();

    public static ResultadoLectura Leer(Stream xlsx)
    {
        XLWorkbook libro;
        try { libro = new XLWorkbook(xlsx); }
        catch (Exception)
        {
            return new([], [new("(archivo)", "No es un Excel (.xlsx) que se pueda abrir.")]);
        }

        var culturaAnterior = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-AR");
        try
        {
            using (libro)
            {
                var mesos = new List<MesoLeido>();
                var errores = new List<ErrorHoja>();
                var hojasMeso = new List<string>();

                foreach (var hoja in libro.Worksheets)
                {
                    var m = NombreMeso().Match(hoja.Name);
                    if (!m.Success || hoja.Visibility != XLWorksheetVisibility.Visible) continue;
                    hojasMeso.Add(hoja.Name);

                    try
                    {
                        var meso = LeerHoja(libro, hoja, int.Parse(m.Groups[1].Value));
                        if (meso.Dias.Count == 0 && hoja.CellsUsed().Any(c => Normalizar(c.GetFormattedString()) == "SERIE"))
                            errores.Add(new(hoja.Name, "No se encontró ningún encabezado \"DIA n\" con \"SERIE\" al lado."));
                        else if (meso.Dias.Count > 0)
                            mesos.Add(meso);
                    }
                    catch (Exception ex)
                    {
                        errores.Add(new(hoja.Name, $"No se pudo leer la hoja: {ex.Message}"));
                    }
                }

                if (mesos.Count == 0 && errores.Count == 0)
                {
                    if (hojasMeso.Count == 0)
                        errores.Add(new("(archivo)", "No hay hojas visibles llamadas \"Meso <número>\"."));
                    else
                        errores.Add(new("(archivo)",
                            $"Encontré las hojas {string.Join(", ", hojasMeso)}, pero ninguna tiene días cargados: " +
                            "falta el encabezado \"DIA n\" en la columna B con \"SERIE\" a su derecha (o la hoja está vacía)."));
                }

                return new(mesos.OrderByDescending(x => x.Numero).ToList(), errores);
            }
        }
        finally { CultureInfo.CurrentCulture = culturaAnterior; }
    }

    private static MesoLeido LeerHoja(XLWorkbook libro, IXLWorksheet hoja, int numero)
    {
        var ultima = hoja.LastRowUsed()?.RowNumber() ?? 0;
        var encabezados = new List<int>();
        for (var f = 1; f <= ultima; f++)
            if (EsEncabezadoDia(hoja, f)) encabezados.Add(f);

        var dias = new List<DiaPlan>();
        foreach (var f in encabezados)
        {
            var m = EncabezadoDia().Match(Normalizar(Texto(hoja, f, 2)));
            var original = Texto(hoja, f, 2) ?? "";
            var corte = original.IndexOfAny(['-', '–', '—', ':']);
            var titulo = corte >= 0 ? original[(corte + 1)..].Trim() : "";

            dias.Add(new DiaPlan(
                int.Parse(m.Groups[1].Value),
                titulo.Length == 0 ? null : titulo,
                ColumnaSemana.Select(c => DespuesDeDosPuntos(Texto(hoja, f - 1, c))).ToList(),
                // El profe pinta de amarillo la celda de la fecha al dar el día por entrenado, aunque no escriba la fecha.
                // Otros colores (el verde de la plantilla, por ejemplo) no marcan nada.
                ColumnaSemana.Select(c => ColorDe(libro, hoja.Cell(f - 1, c)) == "amarillo").ToList(),
                LeerMovilidad(libro, hoja, f),
                LeerBloques(libro, hoja, f + 1, ultima)));
        }

        var primerDia = encabezados.Count > 0 ? encabezados[0] : ultima;
        var cargadas = dias.Select(d => Enumerable.Range(1, 4)
            .Select(s => SeleccionPlan.SemanaCargada(d, s)).ToArray()).ToArray();

        return new MesoLeido(
            numero, LeerEncabezado(hoja, primerDia), dias, cargadas,
            SeleccionPlan.Abrir(dias), cargadas.Any(d => d.Any(x => x)));
    }

    private static bool EsEncabezadoDia(IXLWorksheet hoja, int fila) =>
        EncabezadoDia().IsMatch(Normalizar(Texto(hoja, fila, 2))) &&
        Normalizar(Texto(hoja, fila, 3)).StartsWith("SERIE");

    // La fila de semana dice "S1 - CARGADA: fecha". Hay que pedir ese formato: un ejercicio
    // llamado "Cargada" (el movimiento) no puede confundirse con el separador.
    [GeneratedRegex(@"^S\d+\s*[-–—:]?\s*CARGADA")]
    private static partial Regex SemanaCargada();

    private static bool EsFilaCargada(IXLWorksheet hoja, int fila) =>
        Enumerable.Range(1, 14).Any(c => SemanaCargada().IsMatch(Normalizar(Texto(hoja, fila, c))));

    private static List<BloquePlan> LeerBloques(XLWorkbook libro, IXLWorksheet hoja, int desde, int ultima)
    {
        var filas = new List<int>();
        for (var f = desde; f <= ultima; f++)
        {
            if (Texto(hoja, f, 2) is null || EsFilaCargada(hoja, f) || EsEncabezadoDia(hoja, f)) break;
            filas.Add(f);
        }
        return Agrupar(libro, hoja, filas, semanas: 4);
    }

    /// <summary>Entrada en calor: filas seguidas con ejercicio, justo arriba de la fila CARGADA.</summary>
    private static List<BloquePlan> LeerMovilidad(XLWorkbook libro, IXLWorksheet hoja, int encabezado)
    {
        var cargada = 0;
        for (var f = encabezado - 1; f >= Math.Max(1, encabezado - 4); f--)
            if (EsFilaCargada(hoja, f)) { cargada = f; break; }
        if (cargada == 0) return [];

        var filas = new List<int>();
        for (var f = cargada - 1; f >= 1; f--)
        {
            var nombre = Normalizar(Texto(hoja, f, 2));
            if (nombre.Length == 0 || EsEncabezadoDia(hoja, f) || EsFilaCargada(hoja, f)) break;
            // Una fila con datos en la semana 2 es un ejercicio del día anterior, no entrada en calor.
            if (Texto(hoja, f, 6) is { } x && double.TryParse(x, out _)) break;
            filas.Insert(0, f);
        }
        return Agrupar(libro, hoja, filas, semanas: 1);
    }

    private static List<BloquePlan> Agrupar(XLWorkbook libro, IXLWorksheet hoja, List<int> filas, int semanas)
    {
        var bloques = new List<(string Nombre, List<EjercicioPlan> Ejercicios)>();
        foreach (var f in filas)
        {
            var nombre = Texto(hoja, f, 1) ?? "";
            if (bloques.Count == 0 || (nombre.Length > 0 && nombre != bloques[^1].Nombre))
                bloques.Add((nombre, []));

            var datos = Enumerable.Range(0, semanas).Select(s =>
            {
                var c = ColumnaSemana[s];
                var color = Enumerable.Range(c, 3)
                    .Select(col => ColorDe(libro, hoja.Cell(f, col)))
                    .FirstOrDefault(x => x is not null);
                return new SemanaEjercicio(Texto(hoja, f, c), Texto(hoja, f, c + 1), Texto(hoja, f, c + 2), color);
            }).ToList();

            bloques[^1].Ejercicios.Add(new EjercicioPlan(Texto(hoja, f, 2)!, datos));
        }
        return bloques.Select(b => new BloquePlan(b.Nombre, b.Ejercicios)).ToList();
    }

    private static EncabezadoPlan LeerEncabezado(IXLWorksheet hoja, int hasta)
    {
        var generales = new List<string>();
        var especificos = new List<string>();
        var cargas = new List<CargaMaxima>();

        foreach (var celda in hoja.Range(1, 1, Math.Max(1, hasta - 1), 14).CellsUsed())
        {
            var f = celda.Address.RowNumber;
            var c = celda.Address.ColumnNumber;
            var rotulo = Normalizar(Texto(hoja, f, c));

            if (rotulo.StartsWith("OBJETIVOS GENERALES")) generales = Objetivos(hoja, celda, hasta);
            else if (rotulo.StartsWith("OBJETIVOS ESPECIFICOS")) especificos = Objetivos(hoja, celda, hasta);
            else if (rotulo.StartsWith("TEST"))
                for (var r = f + 1; r < hasta && Texto(hoja, r, c) is { } ej; r++)
                    cargas.Add(new(ej, Texto(hoja, r, c + 1) ?? "", Texto(hoja, r, c + 2) ?? ""));
        }
        return new(generales, especificos, cargas);
    }

    /// <summary>En la plantilla están a la derecha del rótulo, una fila por objetivo; si no, debajo.</summary>
    private static List<string> Objetivos(IXLWorksheet hoja, IXLCell rotulo, int hasta)
    {
        var area = rotulo.IsMerged() ? rotulo.MergedRange() : rotulo.AsRange();
        var primera = area.RangeAddress.FirstAddress.RowNumber;
        var ultima = area.RangeAddress.LastAddress.RowNumber;
        var derecha = area.RangeAddress.LastAddress.ColumnNumber + 1;

        var aLaDerecha = Enumerable.Range(primera, ultima - primera + 1)
            .Select(f => Texto(hoja, f, derecha))
            .Where(t => t is not null)
            .Select(t => t!.TrimStart('*', ' '))
            .ToList();

        var lista = aLaDerecha.Count > 0
            ? aLaDerecha
            : ListaDebajo(hoja, primera, rotulo.Address.ColumnNumber, hasta);
        return lista.Where(t => t.Length > 0).ToList();
    }

    private static List<string> ListaDebajo(IXLWorksheet hoja, int fila, int columna, int hasta)
    {
        var lista = new List<string>();
        for (var f = fila + 1; f < hasta && Texto(hoja, f, columna) is { } t; f++)
        {
            if (Normalizar(t).StartsWith("OBJETIVOS") || Normalizar(t).StartsWith("TEST")) break;
            lista.Add(t);
        }
        return lista;
    }

    /// <summary>Texto tal como se ve en la planilla. Las celdas combinadas valen para todas sus filas.</summary>
    private static string? Texto(IXLWorksheet hoja, int fila, int columna)
    {
        if (fila < 1) return null;
        var celda = hoja.Cell(fila, columna);
        if (celda.IsMerged())
        {
            var origen = celda.MergedRange().FirstCell();
            // Solo se propaga hacia abajo: un título combinado a lo ancho no se repite por columna.
            if (origen.Address.ColumnNumber == columna) celda = origen;
        }
        var texto = celda.GetFormattedString().Trim();
        return texto.Length == 0 ? null : texto;
    }

    private static string Normalizar(string? texto)
    {
        if (texto is null) return "";
        var sinAcentos = texto.Normalize(NormalizationForm.FormD)
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark);
        return new string(sinAcentos.ToArray()).ToUpperInvariant().Trim();
    }

    private static string? DespuesDeDosPuntos(string? texto)
    {
        var corte = texto?.IndexOf(':') ?? -1;
        if (corte < 0) return null;
        var resto = texto![(corte + 1)..].Trim();
        return resto.Length == 0 ? null : resto;
    }

    private static string? ColorDe(XLWorkbook libro, IXLCell celda) =>
        RellenoDe(libro, celda) is { } c ? ClasificadorColor.Clasificar(c.R, c.G, c.B) : null;

    private static Color? RellenoDe(XLWorkbook libro, IXLCell celda)
    {
        if (celda.IsMerged()) celda = celda.MergedRange().FirstCell();
        var relleno = celda.Style.Fill;
        if (relleno.PatternType == XLFillPatternValues.None) return null;
        var xl = relleno.BackgroundColor;
        if (xl.ColorType == XLColorType.Theme)
        {
            var color = libro.Theme.ResolveThemeColor(xl.ThemeColor).Color;
            var tinte = xl.ThemeTint;
            int Aclarar(int v) => (int)Math.Round(tinte >= 0 ? v + (255 - v) * tinte : v * (1 + tinte));
            return Color.FromArgb(Aclarar(color.R), Aclarar(color.G), Aclarar(color.B));
        }
        return xl.Color;
    }
}
