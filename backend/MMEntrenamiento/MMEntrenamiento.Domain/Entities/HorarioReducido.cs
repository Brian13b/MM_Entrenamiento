
namespace MMEntrenamiento.Domain.Entities
{
    public class HorarioReducido
    {
        public int Id { get; set; }
        public DateOnly FechaFeriado { get; set; }
        public TimeOnly NuevaHoraInicio { get; set; }
        public TimeOnly NuevaHoraFin { get; set; }
        public bool Aplica { get; set; }
        // Día cerrado: sin turnos en toda la fecha (las horas de inicio/fin se ignoran)
        public bool Cerrado { get; set; }
        // Cupo general de los turnos de ESTA fecha (null = usa el cupo del horario base).
        // Solo afecta a este feriado: nunca modifica Horario.CupoMaximo, que comparten todas las semanas.
        public int? CupoMaximo { get; set; }
    }
}
