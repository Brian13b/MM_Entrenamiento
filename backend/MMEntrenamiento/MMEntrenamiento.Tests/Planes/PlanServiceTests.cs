using System.Net;
using Moq;
using MMEntrenamiento.Application.DTOs.Seguimiento;
using MMEntrenamiento.Application.Interfaces;
using MMEntrenamiento.Application.Services;

namespace MMEntrenamiento.Tests.Planes;

public class PlanServiceTests
{
    private const string Enlace = "https://1drv.ms/x/c/abc/IQxyz?e=1";

    private sealed class Manejador(Func<HttpResponseMessage> respuesta) : HttpMessageHandler
    {
        public int Llamadas;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Llamadas++;
            return Task.FromResult(respuesta());
        }
    }

    private static (PlanService Servicio, Manejador Http, Guid Id) Crear(string? enlace, Func<HttpResponseMessage>? respuesta = null)
    {
        var id = Guid.NewGuid();
        var seguimiento = new Mock<ISeguimientoService>();
        seguimiento.Setup(s => s.ObtenerPlanOneDriveAsync(id))
            .ReturnsAsync(enlace == null ? null : new OneDrivePlanDto { DriveItemId = enlace });
        var http = new Manejador(respuesta ?? (() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(LibroDePrueba.Crear().ToArray())
        }));
        return (new PlanService(seguimiento.Object, new HttpClient(http)), http, id);
    }

    [Fact]
    public async Task SinEnlace_NoDisponibleYNoDescarga()
    {
        var (servicio, http, id) = Crear(null);
        var plan = await servicio.LeerPlanAsync(id);
        Assert.False(plan.Disponible);
        Assert.Equal(0, http.Llamadas);
    }

    [Fact]
    public async Task EnlaceQueNoEsDeOneDrive_NoDisponibleYNoDescarga()
    {
        var (servicio, http, id) = Crear("https://sitio-malicioso.com/archivo.xlsx");
        var plan = await servicio.LeerPlanAsync(id);
        Assert.False(plan.Disponible);
        Assert.Equal(0, http.Llamadas);
    }

    [Fact]
    public async Task EnlaceValido_LeeElPlan()
    {
        var (servicio, _, id) = Crear(Enlace);
        var plan = await servicio.LeerPlanAsync(id);
        Assert.True(plan.Disponible);
        Assert.NotEmpty(plan.Mesos);
    }

    [Fact]
    public async Task DescargaFallida_NoDisponibleSinExcepcion()
    {
        var (servicio, _, id) = Crear(Enlace, () => new HttpResponseMessage(HttpStatusCode.Forbidden));
        var plan = await servicio.LeerPlanAsync(id);
        Assert.False(plan.Disponible);
        Assert.NotNull(plan.Mensaje);
    }

    [Fact]
    public async Task SegundaLecturaUsaLaCopia_YForzarVuelveADescargar()
    {
        var (servicio, http, id) = Crear(Enlace);
        await servicio.LeerPlanAsync(id);
        var tras1 = http.Llamadas;
        await servicio.LeerPlanAsync(id);
        Assert.Equal(tras1, http.Llamadas);
        await servicio.LeerPlanAsync(id, forzar: true);
        Assert.True(http.Llamadas > tras1);
    }
}
