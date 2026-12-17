using MMEntrenamiento.Application.Planes;

namespace MMEntrenamiento.Tests.Planes;

public class LectorTests
{
    private static MesoLeido Leer() => Assert.Single(LectorPlanExcel.Leer(LibroDePrueba.Crear()).Mesos);

    [Fact]
    public void LeeDiasBloquesYSemanas()
    {
        var meso = Leer();
        Assert.Equal(2, meso.Numero);
        Assert.Equal(3, meso.Dias.Count);
        Assert.Equal("TREN INFERIOR", meso.Dias[0].Titulo);
        Assert.Null(meso.Dias[2].Titulo);
        var bloque = Assert.Single(meso.Dias[0].Bloques);
        Assert.Equal("A1", bloque.Nombre);
        Assert.Equal(2, bloque.Ejercicios.Count);
        Assert.All(bloque.Ejercicios, e => Assert.Equal("3", e.Semanas[0].Series));
        Assert.Equal("90% - 95", bloque.Ejercicios[0].Semanas[0].Peso);
    }

    [Fact]
    public void LeeLasSeriesDeCadaSemana()
    {
        var ejercicios = Leer().Dias[0].Bloques[0].Ejercicios;
        Assert.All(ejercicios, e => Assert.Equal(["3", "3", "4", "4"], e.Semanas.Select(s => s.Series)));
    }

    [Fact]
    public void MuestraLosValoresComoEnLaPlanilla()
    {
        var ejercicios = Leer().Dias[0].Bloques[0].Ejercicios;
        Assert.Equal("90%", ejercicios[1].Semanas[0].Peso);
        Assert.Equal("7,5", ejercicios[0].Semanas[1].Peso);
        Assert.Equal("naranja", ejercicios[0].Semanas[1].Color);
        Assert.Null(ejercicios[0].Semanas[0].Color);
    }

    [Fact]
    public void LeeEntradaEnCalorYEncabezado()
    {
        var meso = Leer();
        Assert.Equal(["MOV", "E.C."], meso.Dias[1].Movilidad.Select(b => b.Nombre));
        Assert.Equal(["Ganar fuerza"], meso.Encabezado.ObjetivosGenerales);
        Assert.Equal(["Mejorar la sentadilla"], meso.Encabezado.ObjetivosEspecificos);
        Assert.Equal("107", Assert.Single(meso.Encabezado.CargasMaximas).Peso);
    }

    [Fact]
    public void IgnoraHojasNuevasVaciasYRellenosGrises()
    {
        Assert.Empty(LectorPlanExcel.Leer(LibroDePrueba.Crear()).Errores);
        Assert.Null(ClasificadorColor.Clasificar(0xBF, 0xBF, 0xBF));
    }

    [Fact]
    public void AbreElPrimerDiaPendiente()
    {
        var meso = Leer();
        Assert.Equal(new Apertura(2, 1), meso.Apertura);
        Assert.Equal([true, true, false, false], meso.SemanasCargadas[0]);
    }

    [Fact]
    public void UnArchivoQueNoEsExcelDaErrorSinRomper()
    {
        var resultado = LectorPlanExcel.Leer(new MemoryStream([1, 2, 3]));
        Assert.Empty(resultado.Mesos);
        Assert.Single(resultado.Errores);
    }

    [Theory]
    [InlineData("https://example.com/x")]
    [InlineData("http://onedrive.live.com/embed?x=1")]
    [InlineData("hola")]
    public void RechazaLoQueNoEsOneDrive(string pegado) => Assert.Null(DescargadorEnlace.ExtraerEnlace(pegado));

    [Fact]
    public void TomaElEnlaceDelCodigoDeInsercion()
    {
        var uri = DescargadorEnlace.ExtraerEnlace("<iframe src=\"https://1drv.ms/x/c/abc?e=1&amp;action=embedview\"></iframe>");
        Assert.Equal("https://1drv.ms/x/c/abc?e=1&action=embedview", uri!.AbsoluteUri);
    }
}

public class LectorPlanExcelMensajesTests
{
    private static MemoryStream Libro(params string[] hojas)
    {
        var libro = new ClosedXML.Excel.XLWorkbook();
        foreach (var nombre in hojas) libro.AddWorksheet(nombre).Cell(5, 4).Value = "algo";
        var ms = new MemoryStream();
        libro.SaveAs(ms);
        ms.Position = 0;
        return ms;
    }

    [Fact]
    public void HojasMesoSinDias_ExplicaQueFaltaElEncabezado()
    {
        var r = LectorPlanExcel.Leer(Libro("Meso 31", "Meso 30"));

        Assert.Empty(r.Mesos);
        var error = Assert.Single(r.Errores);
        Assert.Contains("Meso 31", error.Motivo);
        Assert.Contains("DIA", error.Motivo);
    }

    [Fact]
    public void SinHojasMeso_AvisaQueNoHayHojasMeso()
    {
        var r = LectorPlanExcel.Leer(Libro("Resumen"));

        var error = Assert.Single(r.Errores);
        Assert.Contains("Meso", error.Motivo);
        Assert.DoesNotContain("DIA", error.Motivo);
    }
}

public class LectorPlanExcelColorFechaTests
{
    private static DiaPlan LeerConFechas(params (int Columna, string Color)[] pintadas)
    {
        var libro = new ClosedXML.Excel.XLWorkbook(LibroDePrueba.Crear());
        // Fila "DIA 1: fecha" del primer día; las semanas empiezan en las columnas C, F, I y L.
        foreach (var (columna, color) in pintadas)
            libro.Worksheet("Meso 2").Cell(10, columna).Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml(color);
        var ms = new MemoryStream();
        libro.SaveAs(ms);
        ms.Position = 0;
        return Assert.Single(LectorPlanExcel.Leer(ms).Mesos).Dias[0];
    }

    [Fact]
    public void MarcaComoEntrenadasLasSemanasConLaFechaAmarilla()
    {
        var dia = LeerConFechas((3, "#FFFF00"), (9, "#FFE699"));

        Assert.Equal([true, false, true, false], dia.EntrenadoMarcado);
    }

    [Fact]
    public void ElVerdeDeLaPlantillaYOtrosColoresNoMarcanNada()
    {
        var dia = LeerConFechas((3, "#00B050"), (6, "#FF0000"));

        Assert.Equal([false, false, false, false], dia.EntrenadoMarcado);
    }
}

public class LectorPlanExcelEjercicioCargadaTests
{
    [Fact]
    public void UnEjercicioLlamadoCargada_NoCortaLaLecturaDelDia()
    {
        var libro = new ClosedXML.Excel.XLWorkbook(LibroDePrueba.Crear());
        var hoja = libro.Worksheet("Meso 2");
        // El primer ejercicio del último día pasa a llamarse como el movimiento "Cargada".
        var ultimo = hoja.Column(2).CellsUsed().Last(c => c.GetString() == "Peso muerto convencional");
        ultimo.Value = "Cargada + empuje de cadera";
        var ms = new MemoryStream();
        libro.SaveAs(ms);
        ms.Position = 0;

        var dias = Assert.Single(LectorPlanExcel.Leer(ms).Mesos).Dias;

        var dia3 = dias[2];
        Assert.Equal(dias[0].Bloques.Sum(b => b.Ejercicios.Count), dia3.Bloques.Sum(b => b.Ejercicios.Count));
        Assert.Contains(dia3.Bloques.SelectMany(b => b.Ejercicios), e => e.Nombre.StartsWith("Cargada"));
    }
}
