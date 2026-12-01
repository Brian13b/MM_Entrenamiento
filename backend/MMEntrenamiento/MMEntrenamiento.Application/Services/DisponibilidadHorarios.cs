using MMEntrenamiento.Application.Interfaces.Repositories;
using MMEntrenamiento.Domain.Entities;

namespace MMEntrenamiento.Application.Services
{
    public static class DisponibilidadHorarios
    {
        public const int CupoPorDefecto = 15;

        public static Task<HorarioReducido?> ObtenerReducidoAsync(IUnitOfWork unitOfWork, DateOnly fecha)
            => unitOfWork.HorariosReducidos.FirstOrDefaultAsync(r => r.FechaFeriado == fecha && r.Aplica);

        public static bool EstaDisponible(Horario horario, HorarioReducido? reducido)
            => reducido == null
               || (!reducido.Cerrado && horario.HoraInicio >= reducido.NuevaHoraInicio && horario.HoraFin <= reducido.NuevaHoraFin);

        // Cupo "de referencia" del día de la semana, para los turnos de feriado cuyo horario base tiene cupo 0.
        public static int CupoEstandar(IEnumerable<Horario> horariosDelDia)
        {
            var conCupo = horariosDelDia.Where(h => h.CupoMaximo > 0).ToList();
            return conCupo.Count > 0 ? conCupo.Max(h => h.CupoMaximo) : CupoPorDefecto;
        }

        // Única regla de capacidad de un turno en una fecha concreta.
        // Prioridad: cupo propio del turno > cupo del feriado > cupo del horario base > cupo estándar del día.
        // Los dos primeros solo existen en feriados y valen para esa fecha únicamente.
        public static int CupoEfectivo(Horario horario, HorarioReducido? reducido, Turno? turno, int cupoEstandar)
        {
            if (reducido == null) return horario.CupoMaximo;

            if (turno?.CupoMaximo is > 0) return turno.CupoMaximo.Value;
            if (reducido.CupoMaximo is > 0) return reducido.CupoMaximo.Value;
            return horario.CupoMaximo > 0 ? horario.CupoMaximo : cupoEstandar;
        }
    }
}
