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
        public const int DiaVencimiento = 15;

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

        // La membresia vence el dia 15: del mes mas viejo que se debe; si no se debe nada,
        // de este mes cuando todavia no se pago, o del siguiente cuando ya esta pago.
        public static DateOnly Vencimiento(
            DateTime hoyArgentina,
            (int Mes, int Anio)? deuda,
            bool pagoMesActual)
        {
            if (deuda is { } d)
                return new DateOnly(d.Anio, d.Mes, DiaVencimiento);

            var esteMes = new DateOnly(hoyArgentina.Year, hoyArgentina.Month, DiaVencimiento);
            return pagoMesActual ? esteMes.AddMonths(1) : esteMes;
        }
    }
}
