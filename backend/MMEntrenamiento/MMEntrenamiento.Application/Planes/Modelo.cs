namespace MMEntrenamiento.Application.Planes;

public record ResultadoLectura(IReadOnlyList<MesoLeido> Mesos, IReadOnlyList<ErrorHoja> Errores);
public record ErrorHoja(string Hoja, string Motivo);

public record MesoLeido(
    int Numero, EncabezadoPlan Encabezado, IReadOnlyList<DiaPlan> Dias,
    bool[][] SemanasCargadas, Apertura Apertura, bool TieneDatos);

public record EncabezadoPlan(
    IReadOnlyList<string> ObjetivosGenerales,
    IReadOnlyList<string> ObjetivosEspecificos,
    IReadOnlyList<CargaMaxima> CargasMaximas);

public record CargaMaxima(string Ejercicio, string Peso, string Repeticiones);

public record DiaPlan(
    int Numero, string? Titulo, IReadOnlyList<string?> FechasEntrenado, IReadOnlyList<bool> EntrenadoMarcado,
    IReadOnlyList<BloquePlan> Movilidad, IReadOnlyList<BloquePlan> Bloques);

public record BloquePlan(string Nombre, IReadOnlyList<EjercicioPlan> Ejercicios);
public record EjercicioPlan(string Nombre, IReadOnlyList<SemanaEjercicio> Semanas);
public record SemanaEjercicio(string? Series, string? Repeticiones, string? Peso, string? Color);
public record Apertura(int Dia, int Semana);
