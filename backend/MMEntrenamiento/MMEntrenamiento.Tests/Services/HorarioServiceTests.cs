using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;
using MMEntrenamiento.Application.DTOs.Horarios;
using MMEntrenamiento.Application.Interfaces.Repositories;
using MMEntrenamiento.Application.Services;
using MMEntrenamiento.Domain.Entities;
using MMEntrenamiento.Domain.Enums;

namespace MMEntrenamiento.Tests.Services
{
    public class HorarioServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly HorarioService _horarioService;

        public HorarioServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _horarioService = new HorarioService(_unitOfWorkMock.Object);
        }

        [Fact]
        public async Task CrearHorario_DebeFallar_CuandoHoraFinEsMenorOIgualAInicio()
        {
            // Arrange
            var request = new CrearHorarioDto
            {
                DiaSemana = DayOfWeek.Monday,
                HoraInicio = new TimeOnly(18, 0, 0), 
                HoraFin = new TimeOnly(17, 0, 0),
                CupoMaximo = 10
            };

            // Act
            var resultado = await _horarioService.CrearHorarioAsync(request);

            // Assert
            resultado.Exito.Should().BeFalse();
            resultado.Mensaje.Should().Be("La hora de finalización debe ser posterior a la de inicio.");
        }

        [Fact]
        public async Task CrearHorario_DebeFallar_CuandoYaExisteUnHorarioIgual()
        {
            // Arrange
            var request = new CrearHorarioDto
            {
                DiaSemana = DayOfWeek.Monday,
                HoraInicio = new TimeOnly(18, 0, 0),
                HoraFin = new TimeOnly(19, 0, 0),
                CupoMaximo = 10
            };

            // Simulamos que el repositorio encuentra una coincidencia
            _unitOfWorkMock.Setup(u => u.Horarios.AnyAsync(It.IsAny<Expression<Func<Horario, bool>>>()))
                           .ReturnsAsync(true);

            // Act
            var resultado = await _horarioService.CrearHorarioAsync(request);

            // Assert
            resultado.Exito.Should().BeFalse();
            resultado.Mensaje.Should().Be("Ya existe un horario configurado para ese día y hora.");
        }

        private static DateOnly FechaFutura => DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));

        private (Mock<IGenericRepository<Turno>> turnos, Mock<IGenericRepository<HorarioReducido>> reducidos, Mock<IGenericRepository<CreditoMes>> creditos)
            ConfigurarRepos(List<Turno> turnosDelDia, HorarioReducido? registroExistente, CreditoMes? credito = null)
        {
            var turnos = new Mock<IGenericRepository<Turno>>();
            turnos.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Turno, bool>>>(), It.IsAny<Expression<Func<Turno, object>>[]>()))
                  .ReturnsAsync(turnosDelDia);

            var reducidos = new Mock<IGenericRepository<HorarioReducido>>();
            reducidos.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<HorarioReducido, bool>>>(), It.IsAny<Expression<Func<HorarioReducido, object>>[]>()))
                     .ReturnsAsync(registroExistente);

            var creditos = new Mock<IGenericRepository<CreditoMes>>();
            creditos.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<CreditoMes, bool>>>(), It.IsAny<Expression<Func<CreditoMes, object>>[]>()))
                    .ReturnsAsync(credito);

            _unitOfWorkMock.Setup(u => u.Turnos).Returns(turnos.Object);
            _unitOfWorkMock.Setup(u => u.HorariosReducidos).Returns(reducidos.Object);
            _unitOfWorkMock.Setup(u => u.CreditosMes).Returns(creditos.Object);

            return (turnos, reducidos, creditos);
        }

        [Fact]
        public async Task CerrarDia_CancelaReservasActivas_DevuelveCreditosYMarcaElDiaComoCerrado()
        {
            var fecha = FechaFutura;
            var turno = new Turno
            {
                Fecha = fecha,
                Reservas = new List<Reserva>
                {
                    new() { UsuarioId = Guid.NewGuid(), Estado = EstadoReserva.Activa },
                    new() { UsuarioId = Guid.NewGuid(), Estado = EstadoReserva.Cancelada }
                }
            };
            var credito = new CreditoMes { CreditosBase = 8, CreditosUsados = 3 };
            var (turnos, reducidos, _) = ConfigurarRepos(new List<Turno> { turno }, null, credito);

            var resultado = await _horarioService.CerrarDiaAsync(new CerrarDiaDto { FechaFeriado = fecha });

            resultado.Exito.Should().BeTrue();
            credito.CreditosUsados.Should().Be(2); // solo la reserva activa devuelve crédito
            turnos.Verify(r => r.Delete(turno), Times.Once);
            reducidos.Verify(r => r.AddAsync(It.Is<HorarioReducido>(h => h.Cerrado && h.Aplica && h.FechaFeriado == fecha)), Times.Once);
            _unitOfWorkMock.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task CerrarDia_DebeFallar_ConFechaPasada()
        {
            ConfigurarRepos(new List<Turno>(), null);

            var resultado = await _horarioService.CerrarDiaAsync(
                new CerrarDiaDto { FechaFeriado = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)) });

            resultado.Exito.Should().BeFalse();
            _unitOfWorkMock.Verify(u => u.CompleteAsync(), Times.Never);
        }

        [Fact]
        public async Task CerrarDia_DebeFallar_SiYaHayAsistenciaRegistrada()
        {
            var fecha = FechaFutura;
            var turno = new Turno
            {
                Fecha = fecha,
                Reservas = new List<Reserva> { new() { UsuarioId = Guid.NewGuid(), Estado = EstadoReserva.Asistio } }
            };
            var (turnos, _, _) = ConfigurarRepos(new List<Turno> { turno }, null);

            var resultado = await _horarioService.CerrarDiaAsync(new CerrarDiaDto { FechaFeriado = fecha });

            resultado.Exito.Should().BeFalse();
            turnos.Verify(r => r.Delete(It.IsAny<Turno>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.CompleteAsync(), Times.Never);
        }

        [Fact]
        public async Task ReabrirDia_QuitaElCierre_ParaQueVuelvaLaGrillaNormal()
        {
            var fecha = FechaFutura;
            var registro = new HorarioReducido { FechaFeriado = fecha, Aplica = true, Cerrado = true };
            ConfigurarRepos(new List<Turno>(), registro);

            var resultado = await _horarioService.ReabrirDiaAsync(new ReabrirDiaDto { FechaFeriado = fecha });

            resultado.Exito.Should().BeTrue();
            registro.Aplica.Should().BeFalse();
            registro.Cerrado.Should().BeFalse();
            _unitOfWorkMock.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task ReabrirDia_DebeFallar_SiElDiaNoTieneCierreNiHorarioReducido()
        {
            ConfigurarRepos(new List<Turno>(), null);

            var resultado = await _horarioService.ReabrirDiaAsync(new ReabrirDiaDto { FechaFeriado = FechaFutura });

            resultado.Exito.Should().BeFalse();
            _unitOfWorkMock.Verify(u => u.CompleteAsync(), Times.Never);
        }
    }
}