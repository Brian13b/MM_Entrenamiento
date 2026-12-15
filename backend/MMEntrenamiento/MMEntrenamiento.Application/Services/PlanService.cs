using System.Collections.Concurrent;
using MMEntrenamiento.Application.Interfaces;
using MMEntrenamiento.Application.Planes;

namespace MMEntrenamiento.Application.Services
{
    // Lee el plan del alumno desde el Excel de OneDrive. Nunca devuelve el enlace ni falla con excepciones:
    // si no se puede leer, Disponible = false y un mensaje, para que el front use el respaldo (iframe).
    public class PlanService : IPlanService
    {
        private static readonly TimeSpan VidaCopia = TimeSpan.FromMinutes(5);
        private static readonly ConcurrentDictionary<Guid, (string Enlace, DateTime Hasta, PlanLeidoDto Plan)> Copias = new();

        private readonly ISeguimientoService _seguimiento;
        private readonly HttpClient _http;

        public PlanService(ISeguimientoService seguimiento, HttpClient http)
        {
            _seguimiento = seguimiento;
            _http = http;
        }

        public async Task<PlanLeidoDto> LeerPlanAsync(Guid usuarioId, bool forzar = false)
        {
            var guardado = (await _seguimiento.ObtenerPlanOneDriveAsync(usuarioId))?.DriveItemId;
            if (string.IsNullOrWhiteSpace(guardado))
                return NoDisponible("No hay un plan de entrenamiento vinculado.");

            var enlace = DescargadorEnlace.ExtraerEnlace(guardado);
            if (enlace is null)
                return NoDisponible("El enlace del plan no es de OneDrive.");

            if (!forzar && Copias.TryGetValue(usuarioId, out var copia)
                && copia.Enlace == guardado && copia.Hasta > DateTime.UtcNow)
                return copia.Plan;

            var (archivo, detalle) = await DescargadorEnlace.DescargarAsync(_http, enlace);
            if (archivo is null)
                return NoDisponible("OneDrive no dejó descargar el Excel con ese enlace. Revisá que esté compartido para ver.");

            using (archivo)
            {
                var lectura = LectorPlanExcel.Leer(archivo);
                var plan = new PlanLeidoDto(
                    lectura.Mesos.Count > 0,
                    lectura.Mesos.Count > 0 ? null : (lectura.Errores.FirstOrDefault()?.Motivo ?? "El Excel no tiene un plan que se pueda leer."),
                    lectura.Mesos, lectura.Errores, DateTime.UtcNow);

                Copias[usuarioId] = (guardado, DateTime.UtcNow + VidaCopia, plan);
                return plan;
            }
        }

        private static PlanLeidoDto NoDisponible(string mensaje) => new(false, mensaje, [], [], null);
    }
}
