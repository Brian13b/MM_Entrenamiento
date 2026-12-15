using MMEntrenamiento.Application.Planes;

namespace MMEntrenamiento.Application.Interfaces
{
    public interface IPlanService
    {
        // Lee el Excel del plan del alumno desde el enlace de OneDrive guardado en su perfil.
        // forzar = true ignora la copia en memoria y vuelve a descargar el archivo.
        Task<PlanLeidoDto> LeerPlanAsync(Guid usuarioId, bool forzar = false);
    }

    public record PlanLeidoDto(
        bool Disponible,
        string? Mensaje,
        IReadOnlyList<MesoLeido> Mesos,
        IReadOnlyList<ErrorHoja> Errores,
        DateTime? ActualizadoEl);
}
