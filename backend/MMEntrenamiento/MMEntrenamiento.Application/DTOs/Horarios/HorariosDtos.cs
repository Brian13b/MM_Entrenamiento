namespace MMEntrenamiento.Application.DTOs.Horarios
{
    public class CrearHorarioDto
    {
        public DayOfWeek DiaSemana { get; set; }
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public int CupoMaximo { get; set; }
    }

    public class HorarioDto
    {
        public int Id { get; set; }
        public DayOfWeek DiaSemana { get; set; }
        public string NombreDia { get; set; } = string.Empty;
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public int CupoMaximo { get; set; }
    }

    public class CrearHorarioMasivoDto
    {
        public List<DayOfWeek> DiasSemana { get; set; } = new();
        public TimeOnly HoraInicio { get; set; }
        public TimeOnly HoraFin { get; set; }
        public int CupoMaximo { get; set; }
    }

    public class ActualizarHorarioDto
    {
        public int CupoMaximo { get; set; }
    }

    public class ConfigurarHorarioReducidoDto
    {
        public DateOnly FechaFeriado { get; set; }
        public TimeOnly NuevaHoraInicio { get; set; }
        public TimeOnly NuevaHoraFin { get; set; }
    }

    public class CerrarDiaDto
    {
        public DateOnly FechaFeriado { get; set; }
    }

    public class ReabrirDiaDto
    {
        public DateOnly FechaFeriado { get; set; }
    }

    public class DiaEspecialDto
    {
        public DateOnly Fecha { get; set; }
        public bool Cerrado { get; set; }
        public TimeOnly? HoraInicio { get; set; }
        public TimeOnly? HoraFin { get; set; }
    }
}