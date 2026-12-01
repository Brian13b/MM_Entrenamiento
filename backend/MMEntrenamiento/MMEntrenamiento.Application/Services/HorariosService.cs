using MMEntrenamiento.Application.DTOs.Horarios;
using MMEntrenamiento.Application.DTOs.Reservas;
using MMEntrenamiento.Application.Interfaces;
using MMEntrenamiento.Application.Interfaces.Repositories;
using MMEntrenamiento.Domain.Entities;
using MMEntrenamiento.Domain.Enums;
using System.Globalization;

namespace MMEntrenamiento.Application.Services
{
    public class HorarioService : IHorarioService
    {
        private readonly IUnitOfWork _unitOfWork;

        public HorarioService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<(bool Exito, string Mensaje)> CrearHorarioAsync(CrearHorarioDto request)
        {
            if (request.HoraFin <= request.HoraInicio)
                return (false, "La hora de finalización debe ser posterior a la de inicio.");

            bool existe = await _unitOfWork.Horarios.AnyAsync(h =>
                h.DiaSemana == request.DiaSemana &&
                h.HoraInicio == request.HoraInicio);

            if (existe) return (false, "Ya existe un horario configurado para ese día y hora.");

            var nuevoHorario = new Horario
            {
                DiaSemana = request.DiaSemana,
                HoraInicio = request.HoraInicio,
                HoraFin = request.HoraFin,
                CupoMaximo = request.CupoMaximo
            };

            await _unitOfWork.Horarios.AddAsync(nuevoHorario);
            await _unitOfWork.CompleteAsync();

            return (true, "Horario creado exitosamente.");
        }

        public async Task<(bool Exito, string Mensaje)> ActualizarHorarioAsync(int id, int nuevoCupo)
        {
            var horario = await _unitOfWork.Horarios.GetByIdAsync(id);
            if (horario == null)
                return (false, "El horario no existe.");

            horario.CupoMaximo = nuevoCupo;

            _unitOfWork.Horarios.Update(horario);
            await _unitOfWork.CompleteAsync();

            return (true, "Cupo del horario actualizado correctamente.");
        }

        public async Task<IEnumerable<HorarioDto>> ObtenerTodosAsync()
        {
            var horarios = await _unitOfWork.Horarios.GetAllAsync();
            var cultura = new CultureInfo("es-ES");

            return horarios.OrderBy(h => h.DiaSemana).ThenBy(h => h.HoraInicio).Select(h => new HorarioDto
            {
                Id = h.Id,
                DiaSemana = h.DiaSemana,
                NombreDia = cultura.DateTimeFormat.GetDayName(h.DiaSemana),
                HoraInicio = h.HoraInicio,
                HoraFin = h.HoraFin,
                CupoMaximo = h.CupoMaximo
            });
        }

        public async Task<IEnumerable<TurnoDisponibleDto>> ObtenerGrillaFijosAsync()
        {
            var horarios = await _unitOfWork.Horarios.GetAllAsync();

            var fijosActivos = await _unitOfWork.TurnosFijos.FindWithIncludesAsync(
                tf => tf.Activo,
                "Usuario"
            );

            var resultado = new List<TurnoDisponibleDto>();

            foreach (var horario in horarios.OrderBy(h => h.DiaSemana).ThenBy(h => h.HoraInicio))
            {
                var anotados = fijosActivos.Where(f => f.HorarioId == horario.Id).ToList();

                resultado.Add(new TurnoDisponibleDto
                {
                    HorarioId = horario.Id,
                    DiaSemana = (int)horario.DiaSemana,
                    HoraInicio = horario.HoraInicio,
                    HoraFin = horario.HoraFin,
                    CupoMaximo = horario.CupoMaximo,
                    OcupacionActual = anotados.Count,
                    Inscriptos = anotados.Select(a => new AlumnoInscriptoDto
                    {
                        UsuarioId = a.UsuarioId,
                        NombreCompleto = a.Usuario?.NombreCompleto ?? "Alumno",
                        TipoReserva = "Fija"
                    }).ToList()
                });
            }
            return resultado;
        }

        public async Task<(bool Exito, string Mensaje)> CrearHorariosMasivosAsync(CrearHorarioMasivoDto request)
        {
            int creados = 0;

            foreach (var dia in request.DiasSemana)
            {
                var horaActual = request.HoraInicio;

                while (horaActual < request.HoraFin)
                {
                    var horaFinTurno = horaActual.AddHours(1);

                    if (horaFinTurno > request.HoraFin) break;

                    bool existe = await _unitOfWork.Horarios.AnyAsync(
                        h => h.DiaSemana == dia && h.HoraInicio == horaActual);

                    if (!existe)
                    {
                        var nuevoHorario = new Horario
                        {
                            DiaSemana = dia,
                            HoraInicio = horaActual,
                            HoraFin = horaFinTurno,
                            CupoMaximo = request.CupoMaximo
                        };

                        await _unitOfWork.Horarios.AddAsync(nuevoHorario);
                        creados++;
                    }

                    horaActual = horaFinTurno;
                }
            }

            await _unitOfWork.CompleteAsync();
            return (true, $"Se crearon {creados} turnos de 1 hora exitosamente.");
        }

        public async Task<IEnumerable<TurnoDisponibleDto>> ObtenerOperativaDiariaAsync(DateOnly fecha)
        {
            var diaSemana = fecha.DayOfWeek;

            var reducido = await DisponibilidadHorarios.ObtenerReducidoAsync(_unitOfWork, fecha);
            if (reducido?.Cerrado == true) return new List<TurnoDisponibleDto>();

            var horariosBase = (await _unitOfWork.Horarios.FindAsync(h => h.DiaSemana == diaSemana)).ToList();

            IEnumerable<Horario> horariosDelDia;
            int cupoEstandar = DisponibilidadHorarios.CupoEstandar(horariosBase);

            if (reducido != null)
            {
                horariosDelDia = horariosBase
                    .Where(h => h.HoraInicio >= reducido.NuevaHoraInicio && h.HoraInicio < reducido.NuevaHoraFin)
                    .OrderBy(h => h.HoraInicio);
            }
            else
            {
                horariosDelDia = horariosBase
                    .Where(h => h.CupoMaximo > 0)
                    .OrderBy(h => h.HoraInicio);
            }

            var turnosDelDia = (await _unitOfWork.Turnos.FindWithIncludesAsync(
                t => t.Fecha == fecha, "Reservas.Usuario")).ToList();

            var resultado = new List<TurnoDisponibleDto>();

            foreach (var horario in horariosDelDia)
            {
                var turno = turnosDelDia.FirstOrDefault(t => t.HorarioId == horario.Id);

                var reservasValidas = turno?.Reservas
                    .Where(r => r.Estado == EstadoReserva.Activa ||
                                r.Estado == EstadoReserva.Asistio ||
                                r.Estado == EstadoReserva.Ausente)
                    .ToList() ?? new List<Reserva>();

                bool asistenciaTomada = reservasValidas.Any(
                    r => r.Estado == EstadoReserva.Asistio || r.Estado == EstadoReserva.Ausente
                );

                resultado.Add(new TurnoDisponibleDto
                {
                    TurnoId = turno?.Id,
                    HorarioId = horario.Id,
                    HoraInicio = horario.HoraInicio,
                    HoraFin = horario.HoraFin,
                    CupoMaximo = DisponibilidadHorarios.CupoEfectivo(horario, reducido, turno, cupoEstandar),
                    OcupacionActual = reservasValidas.Count,
                    AsistenciaTomada = asistenciaTomada,
                    Inscriptos = reservasValidas.Select(r => new AlumnoInscriptoDto
                    {
                        UsuarioId = r.UsuarioId,
                        NombreCompleto = r.Usuario?.NombreCompleto ?? "Alumno",
                        TipoReserva = r.Tipo.ToString()
                    }).ToList()
                });
            }

            return resultado;
        }

        public async Task<(bool Exito, string Mensaje)> ConfigurarHorarioReducidoAsync(ConfigurarHorarioReducidoDto request)
        {
            if (request.NuevaHoraFin <= request.NuevaHoraInicio)
                return (false, "La hora de finalización debe ser posterior a la de inicio.");

            if (request.FechaFeriado < DateOnly.FromDateTime(DateTime.UtcNow))
                return (false, "No se puede configurar un horario reducido en una fecha pasada.");

            if (request.CupoMaximo is <= 0)
                return (false, "El cupo del feriado debe ser mayor a 0.");

            var turnosExistentes = (await _unitOfWork.Turnos.FindAsync(
                t => t.Fecha == request.FechaFeriado, t => t.Reservas)).ToList();

            if (turnosExistentes.Any(t => t.Reservas.Any(r => r.Estado == EstadoReserva.Asistio || r.Estado == EstadoReserva.Ausente)))
                return (false, "Ese día ya tiene asistencia registrada, no se puede reemplazar su grilla.");

            var horarioReducido = await _unitOfWork.HorariosReducidos.FirstOrDefaultAsync(r => r.FechaFeriado == request.FechaFeriado);
            if (horarioReducido == null)
            {
                horarioReducido = new HorarioReducido { FechaFeriado = request.FechaFeriado };
                await _unitOfWork.HorariosReducidos.AddAsync(horarioReducido);
            }
            horarioReducido.NuevaHoraInicio = request.NuevaHoraInicio;
            horarioReducido.NuevaHoraFin = request.NuevaHoraFin;
            horarioReducido.Aplica = true;
            horarioReducido.Cerrado = false;
            horarioReducido.CupoMaximo = request.CupoMaximo;

            int reservasCanceladas = await CancelarReservasYBorrarTurnosAsync(turnosExistentes);
            await _unitOfWork.CompleteAsync();

            var horariosDelDia = await _unitOfWork.Horarios.FindAsync(h => h.DiaSemana == request.FechaFeriado.DayOfWeek);
            var horaActual = request.NuevaHoraInicio;
            int creados = 0;

            while (horaActual < request.NuevaHoraFin)
            {
                var horaFinTurno = horaActual.AddHours(1);
                if (horaFinTurno > request.NuevaHoraFin) break;

                var molde = horariosDelDia.FirstOrDefault(h => h.HoraInicio == horaActual);

                if (molde == null)
                {
                    molde = new Horario
                    {
                        DiaSemana = request.FechaFeriado.DayOfWeek,
                        HoraInicio = horaActual,
                        HoraFin = horaFinTurno,
                        CupoMaximo = 0
                    };
                    await _unitOfWork.Horarios.AddAsync(molde);
                    await _unitOfWork.CompleteAsync();
                    horariosDelDia = await _unitOfWork.Horarios.FindAsync(h => h.DiaSemana == request.FechaFeriado.DayOfWeek);
                }

                await _unitOfWork.Turnos.AddAsync(new Turno
                {
                    HorarioId = molde.Id,
                    Fecha = request.FechaFeriado,
                    OcupacionActual = 0,
                    EsFeriado = true
                });

                creados++;
                horaActual = horaFinTurno;
            }

            await _unitOfWork.CompleteAsync();
            return (true, $"Feriado configurado. Se generaron {creados} turnos. Se cancelaron {reservasCanceladas} reservas antiguas.");
        }

        // Cancela las reservas activas (devolviendo el crédito) y borra los turnos recibidos.
        // No guarda: el llamador hace el CompleteAsync.
        private async Task<int> CancelarReservasYBorrarTurnosAsync(IEnumerable<Turno> turnos)
        {
            int reservasCanceladas = 0;
            foreach (var turno in turnos)
            {
                foreach (var reserva in turno.Reservas.Where(r => r.Estado == EstadoReserva.Activa))
                {
                    reservasCanceladas++;
                    var creditoMes = await _unitOfWork.CreditosMes.FirstOrDefaultAsync(
                        c => c.UsuarioId == reserva.UsuarioId && c.Anio == turno.Fecha.Year && c.Mes == turno.Fecha.Month);

                    if (creditoMes != null && creditoMes.CreditosUsados > 0)
                    {
                        creditoMes.CreditosUsados--;
                        _unitOfWork.CreditosMes.Update(creditoMes);
                    }
                }
                _unitOfWork.Turnos.Delete(turno);
            }
            return reservasCanceladas;
        }

        // Cambia solo el rango horario de un feriado ya configurado, SIN tocar los turnos ni reservas que
        // siguen dentro del rango. Si un turno con reservas quedaría afuera, rechaza y lo informa.
        public async Task<(bool Exito, string Mensaje)> AjustarHorarioFeriadoAsync(AjustarHorarioFeriadoDto request)
        {
            if (request.NuevaHoraFin <= request.NuevaHoraInicio)
                return (false, "La hora de finalización debe ser posterior a la de inicio.");

            if (request.FechaFeriado < DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3)))
                return (false, "No se puede modificar un feriado en una fecha pasada.");

            var registro = await _unitOfWork.HorariosReducidos.FirstOrDefaultAsync(
                r => r.FechaFeriado == request.FechaFeriado && r.Aplica);
            if (registro == null || registro.Cerrado)
                return (false, "Ese día no tiene un horario reducido configurado. Configuralo primero.");

            var turnosExistentes = (await _unitOfWork.Turnos.FindAsync(
                t => t.Fecha == request.FechaFeriado, t => t.Reservas, t => t.Horario)).ToList();

            if (turnosExistentes.Any(t => t.Reservas.Any(r => r.Estado == EstadoReserva.Asistio || r.Estado == EstadoReserva.Ausente)))
                return (false, "Ese día ya tiene asistencia registrada, no se puede modificar su horario.");

            // Franjas de 1 hora que quedan dentro del nuevo rango
            var franjas = new List<(TimeOnly Inicio, TimeOnly Fin)>();
            for (var hora = request.NuevaHoraInicio; hora < request.NuevaHoraFin; )
            {
                var fin = hora.AddHours(1);
                if (fin > request.NuevaHoraFin || fin <= hora) break;
                franjas.Add((hora, fin));
                hora = fin;
            }
            if (franjas.Count == 0)
                return (false, "El rango debe incluir al menos un turno de 1 hora.");

            var inicios = franjas.Select(f => f.Inicio).ToHashSet();
            var turnosAfuera = turnosExistentes.Where(t => !inicios.Contains(t.Horario.HoraInicio)).ToList();

            var conReservas = turnosAfuera
                .Where(t => t.Reservas.Any(r => r.Estado == EstadoReserva.Activa))
                .OrderBy(t => t.Horario.HoraInicio)
                .ToList();
            if (conReservas.Count > 0)
            {
                var detalle = string.Join(", ", conReservas.Select(t =>
                    $"{t.Horario.HoraInicio:HH\\:mm} ({t.Reservas.Count(r => r.Estado == EstadoReserva.Activa)} anotados)"));
                return (false, $"No se puede achicar el horario: hay alumnos anotados en turnos que quedarían afuera: {detalle}.");
            }

            // Turnos fuera del rango sin reservas activas: se eliminan (y sus reservas ya canceladas)
            foreach (var turno in turnosAfuera)
                _unitOfWork.Turnos.Delete(turno);

            var horariosDelDia = (await _unitOfWork.Horarios.FindAsync(h => h.DiaSemana == request.FechaFeriado.DayOfWeek)).ToList();
            int turnosCreados = 0;

            foreach (var (inicio, fin) in franjas)
            {
                if (turnosExistentes.Any(t => t.Horario.HoraInicio == inicio)) continue;

                // Si la hora no existe en la grilla normal se crea un molde con cupo 0:
                // no aparece en días comunes, solo se usa en feriados.
                var molde = horariosDelDia.FirstOrDefault(h => h.HoraInicio == inicio);
                if (molde == null)
                {
                    molde = new Horario
                    {
                        DiaSemana = request.FechaFeriado.DayOfWeek,
                        HoraInicio = inicio,
                        HoraFin = fin,
                        CupoMaximo = 0
                    };
                    await _unitOfWork.Horarios.AddAsync(molde);
                    await _unitOfWork.CompleteAsync();
                    horariosDelDia.Add(molde);
                }

                // Puede existir un turno creado al reservar en ese horario antes de ampliar el rango
                var yaExiste = await _unitOfWork.Turnos.AnyAsync(t => t.HorarioId == molde.Id && t.Fecha == request.FechaFeriado);
                if (yaExiste) continue;

                await _unitOfWork.Turnos.AddAsync(new Turno
                {
                    HorarioId = molde.Id,
                    Fecha = request.FechaFeriado,
                    OcupacionActual = 0,
                    EsFeriado = true
                });
                turnosCreados++;
            }

            registro.NuevaHoraInicio = request.NuevaHoraInicio;
            registro.NuevaHoraFin = request.NuevaHoraFin;
            await _unitOfWork.CompleteAsync();

            return (true, $"Horario del feriado actualizado. Se agregaron {turnosCreados} turnos y se quitaron {turnosAfuera.Count}. Las reservas existentes se mantienen.");
        }

        // Cambia el cupo SOLO de esta fecha: de un turno puntual (HorarioId) o de todo el feriado (HorarioId null).
        // Nunca toca Horario.CupoMaximo, que es el de la plantilla semanal.
        public async Task<(bool Exito, string Mensaje)> ActualizarCupoFeriadoAsync(ActualizarCupoFeriadoDto request)
        {
            if (request.CupoMaximo <= 0)
                return (false, "El cupo debe ser mayor a 0.");

            if (request.FechaFeriado < DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3)))
                return (false, "No se puede modificar el cupo de una fecha pasada.");

            var registro = await _unitOfWork.HorariosReducidos.FirstOrDefaultAsync(
                r => r.FechaFeriado == request.FechaFeriado && r.Aplica);
            if (registro == null || registro.Cerrado)
                return (false, "Ese día no tiene un horario reducido configurado.");

            var turnos = (await _unitOfWork.Turnos.FindAsync(
                t => t.Fecha == request.FechaFeriado, t => t.Reservas, t => t.Horario)).ToList();

            if (request.HorarioId == null)
            {
                // Cupo general: solo importan los turnos que no tienen cupo propio
                var excedidos = turnos
                    .Where(t => t.CupoMaximo == null && t.OcupacionActual > request.CupoMaximo)
                    .OrderBy(t => t.Horario.HoraInicio)
                    .ToList();
                if (excedidos.Count > 0)
                {
                    var detalle = string.Join(", ", excedidos.Select(t => $"{t.Horario.HoraInicio:HH\\:mm} ({t.OcupacionActual} anotados)"));
                    return (false, $"No se puede bajar el cupo a {request.CupoMaximo}: hay turnos con más alumnos anotados: {detalle}.");
                }

                registro.CupoMaximo = request.CupoMaximo;
                await _unitOfWork.CompleteAsync();
                return (true, $"Cupo del feriado actualizado a {request.CupoMaximo}.");
            }

            var horario = await _unitOfWork.Horarios.GetByIdAsync(request.HorarioId.Value);
            if (horario == null || horario.DiaSemana != request.FechaFeriado.DayOfWeek
                || !DisponibilidadHorarios.EstaDisponible(horario, registro))
                return (false, "Ese turno no forma parte del feriado.");

            var turno = turnos.FirstOrDefault(t => t.HorarioId == horario.Id);
            if (turno != null && turno.OcupacionActual > request.CupoMaximo)
                return (false, $"No se puede bajar el cupo a {request.CupoMaximo}: ya hay {turno.OcupacionActual} alumnos anotados.");

            if (turno == null)
            {
                turno = new Turno { HorarioId = horario.Id, Fecha = request.FechaFeriado, OcupacionActual = 0, EsFeriado = true };
                await _unitOfWork.Turnos.AddAsync(turno);
            }

            turno.CupoMaximo = request.CupoMaximo;
            await _unitOfWork.CompleteAsync();
            return (true, $"Cupo del turno de las {horario.HoraInicio:HH\\:mm} actualizado a {request.CupoMaximo} (solo para esta fecha).");
        }

        public async Task<(bool Exito, string Mensaje)> CerrarDiaAsync(CerrarDiaDto request)
        {
            if (request.FechaFeriado < DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3)))
                return (false, "No se puede cerrar una fecha pasada.");

            var turnosExistentes = (await _unitOfWork.Turnos.FindAsync(
                t => t.Fecha == request.FechaFeriado, t => t.Reservas)).ToList();

            if (turnosExistentes.Any(t => t.Reservas.Any(r => r.Estado == EstadoReserva.Asistio || r.Estado == EstadoReserva.Ausente)))
                return (false, "Ese día ya tiene asistencia registrada, no se puede cerrar.");

            var registro = await _unitOfWork.HorariosReducidos.FirstOrDefaultAsync(r => r.FechaFeriado == request.FechaFeriado);
            if (registro == null)
            {
                registro = new HorarioReducido { FechaFeriado = request.FechaFeriado };
                await _unitOfWork.HorariosReducidos.AddAsync(registro);
            }
            registro.NuevaHoraInicio = default;
            registro.NuevaHoraFin = default;
            registro.Aplica = true;
            registro.Cerrado = true;

            int reservasCanceladas = await CancelarReservasYBorrarTurnosAsync(turnosExistentes);
            await _unitOfWork.CompleteAsync();

            return (true, $"Día cerrado. Se cancelaron {reservasCanceladas} reservas y se devolvieron los créditos.");
        }

        public async Task<(bool Exito, string Mensaje)> ReabrirDiaAsync(ReabrirDiaDto request)
        {
            if (request.FechaFeriado < DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3)))
                return (false, "No se puede restaurar una fecha pasada.");

            var registro = await _unitOfWork.HorariosReducidos.FirstOrDefaultAsync(
                r => r.FechaFeriado == request.FechaFeriado && r.Aplica);
            if (registro == null)
                return (false, "Ese día no tiene un cierre ni un horario reducido configurado.");

            var turnosExistentes = (await _unitOfWork.Turnos.FindAsync(
                t => t.Fecha == request.FechaFeriado, t => t.Reservas)).ToList();

            if (turnosExistentes.Any(t => t.Reservas.Any(r => r.Estado == EstadoReserva.Asistio || r.Estado == EstadoReserva.Ausente)))
                return (false, "Ese día ya tiene asistencia registrada, no se puede restaurar.");

            registro.Aplica = false;
            registro.Cerrado = false;

            // Si era horario reducido hay turnos de feriado con reservas: se limpian para volver a la grilla normal.
            // Si era día cerrado no hay turnos y esto no hace nada.
            int reservasCanceladas = await CancelarReservasYBorrarTurnosAsync(turnosExistentes);
            await _unitOfWork.CompleteAsync();

            var detalle = reservasCanceladas > 0
                ? $" Se cancelaron {reservasCanceladas} reservas del horario reducido y se devolvieron los créditos."
                : string.Empty;
            return (true, $"Día restaurado a la grilla normal. Los turnos fijos se regeneran en el próximo barrido nocturno.{detalle}");
        }

        public async Task<IEnumerable<DiaEspecialDto>> ObtenerDiasEspecialesAsync()
        {
            var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));
            var registros = await _unitOfWork.HorariosReducidos.FindAsync(r => r.Aplica && r.FechaFeriado >= hoy);

            return registros
                .OrderBy(r => r.FechaFeriado)
                .Select(r => new DiaEspecialDto
                {
                    Fecha = r.FechaFeriado,
                    Cerrado = r.Cerrado,
                    HoraInicio = r.Cerrado ? null : r.NuevaHoraInicio,
                    HoraFin = r.Cerrado ? null : r.NuevaHoraFin,
                    CupoMaximo = r.Cerrado ? null : r.CupoMaximo
                })
                .ToList();
        }

        public async Task<(bool Exito, string Mensaje)> EliminarHorarioAsync(int id)
        {
            var horario = await _unitOfWork.Horarios.GetByIdAsync(id);

            if (horario == null)
                return (false, "El horario no existe.");

            var fechaHoy = DateOnly.FromDateTime(DateTime.UtcNow);

            var turnosFuturos = await _unitOfWork.Turnos.FindAsync(
                t => t.HorarioId == id && t.Fecha >= fechaHoy,
                t => t.Reservas
            );

            int reservasCanceladas = 0;

            foreach (var turno in turnosFuturos)
            {
                var reservasActivas = turno.Reservas.Where(r => r.Estado == EstadoReserva.Activa).ToList();

                foreach (var reserva in reservasActivas)
                {
                    var creditoMes = await _unitOfWork.CreditosMes.FirstOrDefaultAsync(
                        c => c.UsuarioId == reserva.UsuarioId && c.Anio == turno.Fecha.Year && c.Mes == turno.Fecha.Month
                    );

                    if (creditoMes != null && creditoMes.CreditosUsados > 0)
                    {
                        creditoMes.CreditosUsados--;
                        _unitOfWork.CreditosMes.Update(creditoMes);
                    }
                    reservasCanceladas++;
                }
            }

            var turnosFijos = await _unitOfWork.TurnosFijos.FindAsync(tf => tf.HorarioId == id && tf.Activo);
            foreach (var tf in turnosFijos)
            {
                tf.Activo = false;
                _unitOfWork.TurnosFijos.Update(tf);
            }

            _unitOfWork.Horarios.Delete(horario);
            await _unitOfWork.CompleteAsync();

            return (true, $"Horario eliminado. Se cancelaron {reservasCanceladas} reservas futuras y se devolvieron los créditos correspondientes.");
        }
    }
}