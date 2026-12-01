namespace MMEntrenamiento.Application.Services
{
    // Regla de deuda compartida por el directorio de usuarios y el resumen del alumno.
    //  - El mes anterior se debe siempre (aunque estemos en periodo de gracia), salvo que el
    //    alumno se haya dado de alta en el mes actual (no existia en el mes anterior).
    //  - El mes actual se debe recien pasado el periodo de gracia (dia > 10).
    //  - Se devuelve el mes mas viejo que se debe.
    public static class DeudaHelper
    {
        public const int DiasDeGracia = 10;

        public static (int Mes, int Anio)? MesMasViejoAdeudado(
            DateTime hoyArgentina,
            DateTime fechaAlta,
            bool pagoMesActual,
            bool pagoMesAnterior)
        {
            var mesAnterior = hoyArgentina.AddMonths(-1);
            var inicioMesActual = new DateTime(hoyArgentina.Year, hoyArgentina.Month, 1);

            bool existiaMesAnterior = fechaAlta < inicioMesActual;
            if (existiaMesAnterior && !pagoMesAnterior)
                return (mesAnterior.Month, mesAnterior.Year);

            if (hoyArgentina.Day > DiasDeGracia && !pagoMesActual)
                return (hoyArgentina.Month, hoyArgentina.Year);

            return null;
        }
    }
}
