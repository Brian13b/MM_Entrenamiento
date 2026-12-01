using MMEntrenamiento.Application.DTOs.Horarios;
using MMEntrenamiento.Application.DTOs.Reservas;

namespace MMEntrenamiento.Application.Interfaces
{
    public interface IHorarioService
    {
        Task<(bool Exito, string Mensaje)> CrearHorarioAsync(CrearHorarioDto request);
        Task<IEnumerable<HorarioDto>> ObtenerTodosAsync();
        Task<IEnumerable<TurnoDisponibleDto>> ObtenerGrillaFijosAsync();
        Task<(bool Exito, string Mensaje)> CrearHorariosMasivosAsync(CrearHorarioMasivoDto request);
        Task<(bool Exito, string Mensaje)> ActualizarHorarioAsync(int id, int nuevoCupo);
        Task<IEnumerable<TurnoDisponibleDto>> ObtenerOperativaDiariaAsync(DateOnly fecha);
        Task<(bool Exito, string Mensaje)> ConfigurarHorarioReducidoAsync(ConfigurarHorarioReducidoDto request);
        Task<(bool Exito, string Mensaje)> AjustarHorarioFeriadoAsync(AjustarHorarioFeriadoDto request);
        Task<(bool Exito, string Mensaje)> ActualizarCupoFeriadoAsync(ActualizarCupoFeriadoDto request);
        Task<(bool Exito, string Mensaje)> CerrarDiaAsync(CerrarDiaDto request);
        Task<(bool Exito, string Mensaje)> ReabrirDiaAsync(ReabrirDiaDto request);
        Task<IEnumerable<DiaEspecialDto>> ObtenerDiasEspecialesAsync();
        Task<(bool Exito, string Mensaje)> EliminarHorarioAsync(int id);
    }
}
