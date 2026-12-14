using ClosedXML.Excel;

namespace MMEntrenamiento.Tests.Planes;

/// <summary>Arma un Excel con la estructura de la plantilla, con datos inventados.</summary>
public static class LibroDePrueba
{
    public static MemoryStream Crear()
    {
        var libro = new XLWorkbook();
        var h = libro.Worksheets.Add("Meso 2");

        h.Cell("A1").Value = "Nombre: Alumno de Ejemplo";
        h.Cell("B3").Value = "Objetivos generales";
        h.Range("B3:B4").Merge();
        h.Cell("C3").Value = "* Ganar fuerza";
        h.Cell("C4").Value = "*";
        h.Cell("E3").Value = "Objetivos específicos";
        h.Cell("E4").Value = "Mejorar la sentadilla";
        h.Cell("H3").Value = "Test de cargas máximas";
        h.Cell("H4").Value = "Peso muerto";
        h.Cell("I4").Value = 107;
        h.Cell("J4").Value = 1;

        var fila = 7;
        var titulos = new[] { "TREN INFERIOR", "TREN SUPERIOR", "" };
        for (var dia = 1; dia <= 3; dia++)
        {
            h.Cell(fila, 1).Value = "MOV";
            h.Cell(fila, 2).Value = "Movilidad de cadera";
            h.Cell(fila, 3).Value = 2;
            h.Cell(fila, 4).Value = 10;
            h.Cell(fila + 1, 1).Value = "E.C.";
            h.Cell(fila + 1, 2).Value = "Trote suave";
            h.Cell(fila + 1, 4).Value = "5 min";
            fila += 2;

            h.Cell(fila, 3).Value = "S1 - CARGADA: 1/12";
            h.Cell(fila + 1, 3).Value = dia == 1 ? "DIA 1: 1/12" : $"DIA {dia}:";
            h.Cell(fila + 1, 6).Value = $"DIA {dia}:";
            fila += 2;

            h.Cell(fila, 2).Value = titulos[dia - 1] == "" ? $"DIA {dia}" : $"DIA {dia} - {titulos[dia - 1]}";
            foreach (var c in new[] { 3, 6, 9, 12 })
            {
                h.Cell(fila, c).Value = "SERIE";
                h.Cell(fila, c + 1).Value = "REP";
                h.Cell(fila, c + 2).Value = "PESO";
            }
            fila++;

            h.Cell(fila, 1).Value = "A1";
            h.Range(fila, 1, fila + 1, 1).Merge();
            h.Cell(fila, 2).Value = "Peso muerto convencional";
            h.Cell(fila + 1, 2).Value = "Salto horizontal";
            foreach (var c in new[] { 3, 6 })
            {
                h.Cell(fila, c).Value = 3;
                h.Range(fila, c, fila + 1, c).Merge();
                h.Cell(fila, c + 1).Value = 2;
                h.Cell(fila + 1, c + 1).Value = 2;
            }
            foreach (var c in new[] { 9, 12 })
            {
                h.Cell(fila, c).Value = 4;
                h.Range(fila, c, fila + 1, c).Merge();
            }
            h.Cell(fila, 5).Value = "90% - 95";
            h.Cell(fila, 8).Value = 7.5;
            h.Cell(fila, 6).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8CBAD");
            h.Cell(fila + 1, 5).Value = 0.9;
            h.Cell(fila + 1, 5).Style.NumberFormat.Format = "0%";
            fila += 3;
        }

        libro.Worksheets.Add("Meso 2 (2)");
        libro.Worksheets.Add("Notas");
        libro.Worksheets.Add("Meso 3").Cell("B3").Value = "Aca va el plan";
        h.Cell(12, 12).Style.Fill.BackgroundColor = XLColor.FromHtml("#BFBFBF");

        var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        memoria.Position = 0;
        return memoria;
    }
}
