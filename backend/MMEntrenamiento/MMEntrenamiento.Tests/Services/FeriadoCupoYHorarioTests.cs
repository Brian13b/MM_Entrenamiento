using System;
using System.Collections.Generic;
using System.Linq;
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
    public class FeriadoCupoYHorarioTests
    {
        private static DateOnly Fecha => DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));

        private static Horario H(int id, int hora, int cupo, DayOfWeek? dia = null) => new()
        {
            Id = id,
            DiaSemana = dia ?? Fecha.DayOfWeek,
            HoraInicio = new TimeOnly(hora, 0),
            HoraFin = new TimeOnly(hora + 1, 0),
            CupoMaximo = cupo
        };

        // ---------- Regla única de cupo ----------

        [Fact]
        public void Cupo_DiaNormal_UsaElDelHorarioBase_IgnorandoOverrides()
        {
            var turno = new Turno { CupoMaximo = 3 };
            DisponibilidadHorarios.CupoEfectivo(H(1, 9, 10), null, turno, 15).Should().Be(10);
        }

        [Fact]
        public void Cupo_Feriado_PrioridadTurnoLuegoFeriadoLuegoHorarioLuegoEstandar()
        {
            var reducido = new HorarioReducido { Aplica = true, CupoMaximo = 6 };

            DisponibilidadHorarios.CupoEfectivo(H(1, 9, 10), reducido, new Turno { CupoMaximo = 4 }, 15).Should().Be(4);
            DisponibilidadHorarios.CupoEfectivo(H(1, 9, 10), reducido, new Turno(), 15).Should().Be(6);
            DisponibilidadHorarios.CupoEfectivo(H(1, 9, 10), new HorarioReducido { Aplica = true }, null, 15).Should().Be(10);
            DisponibilidadHorarios.CupoEfectivo(H(1, 9, 0), new HorarioReducido { Aplica = true }, null, 15).Should().Be(15);
        }

        // ---------- Repos ----------

        private (Mock<IUnitOfWork> uow, Mock<IGenericRepository<Turno>> turnos, Mock<IGenericRepository<Horario>> horarios, HorarioService svc)
            Armar(HorarioReducido? registro, List<Turno> turnosDelDia, List<Horario> horariosBase)
        {
            var uow = new Mock<IUnitOfWork>();

            var turnos = new Mock<IGenericRepository<Turno>>();
            turnos.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Turno, bool>>>(), It.IsAny<Expression<Func<Turno, object>>[]>()))
                  .ReturnsAsync(turnosDelDia);
            turnos.Setup(r => r.AnyAsync(It.IsAny<Expression<Func<Turno, bool>>>())).ReturnsAsync(false);

            var reducidos = new Mock<IGenericRepository<HorarioReducido>>();
            reducidos.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<HorarioReducido, bool>>>(), It.IsAny<Expression<Func<HorarioReducido, object>>[]>()))
                     .ReturnsAsync(registro);

            var horarios = new Mock<IGenericRepository<Horario>>();
            horarios.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Horario, bool>>>(), It.IsAny<Expression<Func<Horario, object>>[]>()))
                    .ReturnsAsync(horariosBase);
            foreach (var h in horariosBase)
                horarios.Setup(r => r.GetByIdAsync(h.Id)).ReturnsAsync(h);
            horarios.Setup(r => r.AddAsync(It.IsAny<Horario>())).Callback<Horario>(h => horariosBase.Add(h)).Returns(Task.CompletedTask);

            uow.Setup(u => u.Turnos).Returns(turnos.Object);
            uow.Setup(u => u.HorariosReducidos).Returns(reducidos.Object);
            uow.Setup(u => u.Horarios).Returns(horarios.Object);

            return (uow, turnos, horarios, new HorarioService(uow.Object));
        }

        private static Turno T(int horarioId, Horario horario, int anotados, int? cupo = null) => new()
        {
            HorarioId = horarioId,
            Horario = horario,
            Fecha = Fecha,
            OcupacionActual = anotados,
            CupoMaximo = cupo,
            EsFeriado = true,
            Reservas = Enumerable.Range(0, anotados)
                .Select(_ => new Reserva { UsuarioId = Guid.NewGuid(), Estado = EstadoReserva.Activa }).ToList()
        };

        // ---------- Ajustar horario ----------

        [Fact]
        public async Task AjustarHorario_Ampliar_AgregaTurnosNuevosYNoTocaLosExistentes()
        {
            var h9 = H(1, 9, 8); var h10 = H(2, 10, 8);
            var registro = new HorarioReducido { FechaFeriado = Fecha, Aplica = true, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(11, 0) };
            var t9 = T(1, h9, 3); var t10 = T(2, h10, 2);
            var (uow, turnos, _, svc) = Armar(registro, new List<Turno> { t9, t10 }, new List<Horario> { h9, h10 });

            var res = await svc.AjustarHorarioFeriadoAsync(new AjustarHorarioFeriadoDto
            {
                FechaFeriado = Fecha, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(13, 0)
            });

            res.Exito.Should().BeTrue();
            registro.NuevaHoraFin.Should().Be(new TimeOnly(13, 0));
            turnos.Verify(r => r.Delete(It.IsAny<Turno>()), Times.Never);
            turnos.Verify(r => r.AddAsync(It.Is<Turno>(t => t.EsFeriado && t.Fecha == Fecha)), Times.Exactly(2)); // 11 y 12
            t9.Reservas.Count(r => r.Estado == EstadoReserva.Activa).Should().Be(3);
            t10.Reservas.Count(r => r.Estado == EstadoReserva.Activa).Should().Be(2);
        }

        [Fact]
        public async Task AjustarHorario_HoraNuevaSinHorarioBase_CreaMoldeConCupoCero_SoloParaEseDia()
        {
            var h9 = H(1, 9, 8);
            var registro = new HorarioReducido { FechaFeriado = Fecha, Aplica = true, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(10, 0) };
            var (_, _, horarios, svc) = Armar(registro, new List<Turno> { T(1, h9, 1) }, new List<Horario> { h9 });

            var res = await svc.AjustarHorarioFeriadoAsync(new AjustarHorarioFeriadoDto
            {
                FechaFeriado = Fecha, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(11, 0)
            });

            res.Exito.Should().BeTrue();
            horarios.Verify(r => r.AddAsync(It.Is<Horario>(h => h.CupoMaximo == 0 && h.HoraInicio == new TimeOnly(10, 0))), Times.Once);
            h9.CupoMaximo.Should().Be(8); // el horario base no se modifica
        }

        [Fact]
        public async Task AjustarHorario_Achicar_RechazaSiUnTurnoConReservasQuedaAfuera()
        {
            var h9 = H(1, 9, 8); var h10 = H(2, 10, 8);
            var registro = new HorarioReducido { FechaFeriado = Fecha, Aplica = true, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(11, 0) };
            var (uow, turnos, _, svc) = Armar(registro, new List<Turno> { T(1, h9, 0), T(2, h10, 4) }, new List<Horario> { h9, h10 });

            var res = await svc.AjustarHorarioFeriadoAsync(new AjustarHorarioFeriadoDto
            {
                FechaFeriado = Fecha, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(10, 0)
            });

            res.Exito.Should().BeFalse();
            res.Mensaje.Should().Contain("10:00").And.Contain("4");
            turnos.Verify(r => r.Delete(It.IsAny<Turno>()), Times.Never);
            registro.NuevaHoraFin.Should().Be(new TimeOnly(11, 0));
            uow.Verify(u => u.CompleteAsync(), Times.Never);
        }

        [Fact]
        public async Task AjustarHorario_Achicar_EliminaTurnosVaciosFueraDelRango()
        {
            var h9 = H(1, 9, 8); var h10 = H(2, 10, 8);
            var registro = new HorarioReducido { FechaFeriado = Fecha, Aplica = true, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(11, 0) };
            var vacio = T(2, h10, 0);
            var (_, turnos, _, svc) = Armar(registro, new List<Turno> { T(1, h9, 2), vacio }, new List<Horario> { h9, h10 });

            var res = await svc.AjustarHorarioFeriadoAsync(new AjustarHorarioFeriadoDto
            {
                FechaFeriado = Fecha, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(10, 0)
            });

            res.Exito.Should().BeTrue();
            turnos.Verify(r => r.Delete(vacio), Times.Once);
        }

        [Fact]
        public async Task AjustarHorario_DebeFallar_SiElDiaNoEsFeriadoReducido()
        {
            var (uow, _, _, svc) = Armar(null, new List<Turno>(), new List<Horario>());

            var res = await svc.AjustarHorarioFeriadoAsync(new AjustarHorarioFeriadoDto
            {
                FechaFeriado = Fecha, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(10, 0)
            });

            res.Exito.Should().BeFalse();
            uow.Verify(u => u.CompleteAsync(), Times.Never);
        }

        // ---------- Cupo en feriado ----------

        [Fact]
        public async Task CupoTurno_SeGuardaSoloEnElTurnoDeEsaFecha_NoEnElHorarioBase()
        {
            var h9 = H(1, 9, 8);
            var registro = new HorarioReducido { FechaFeriado = Fecha, Aplica = true, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(10, 0) };
            var turno = T(1, h9, 3);
            var (_, _, _, svc) = Armar(registro, new List<Turno> { turno }, new List<Horario> { h9 });

            var res = await svc.ActualizarCupoFeriadoAsync(new ActualizarCupoFeriadoDto { FechaFeriado = Fecha, HorarioId = 1, CupoMaximo = 12 });

            res.Exito.Should().BeTrue();
            turno.CupoMaximo.Should().Be(12);
            h9.CupoMaximo.Should().Be(8);
            registro.CupoMaximo.Should().BeNull();
        }

        [Fact]
        public async Task CupoTurno_Rechaza_SiElNuevoCupoEsMenorQueLosAnotados()
        {
            var h9 = H(1, 9, 8);
            var registro = new HorarioReducido { FechaFeriado = Fecha, Aplica = true, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(10, 0) };
            var turno = T(1, h9, 5);
            var (uow, _, _, svc) = Armar(registro, new List<Turno> { turno }, new List<Horario> { h9 });

            var res = await svc.ActualizarCupoFeriadoAsync(new ActualizarCupoFeriadoDto { FechaFeriado = Fecha, HorarioId = 1, CupoMaximo = 4 });

            res.Exito.Should().BeFalse();
            turno.CupoMaximo.Should().BeNull();
            uow.Verify(u => u.CompleteAsync(), Times.Never);
        }

        [Fact]
        public async Task CupoGeneral_SeGuardaEnElFeriado_Y_RechazaSiAlgunTurnoSinCupoPropioSeExcede()
        {
            var h9 = H(1, 9, 8); var h10 = H(2, 10, 8);
            var registro = new HorarioReducido { FechaFeriado = Fecha, Aplica = true, NuevaHoraInicio = new TimeOnly(9, 0), NuevaHoraFin = new TimeOnly(11, 0) };
            var (_, _, _, svc) = Armar(registro, new List<Turno> { T(1, h9, 3), T(2, h10, 7, cupo: 10) }, new List<Horario> { h9, h10 });

            // El turno de 10 tiene cupo propio (7 anotados), no cuenta para el cupo general
            (await svc.ActualizarCupoFeriadoAsync(new ActualizarCupoFeriadoDto { FechaFeriado = Fecha, CupoMaximo = 4 })).Exito.Should().BeTrue();
            registro.CupoMaximo.Should().Be(4);

            (await svc.ActualizarCupoFeriadoAsync(new ActualizarCupoFeriadoDto { FechaFeriado = Fecha, CupoMaximo = 2 })).Exito.Should().BeFalse();
            registro.CupoMaximo.Should().Be(4);
        }
    }
}
