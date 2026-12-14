import { useState, useEffect, useCallback } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import toast from 'react-hot-toast';
import { ArrowLeftIcon, ExclamationTriangleIcon, CheckIcon, XMarkIcon, MagnifyingGlassIcon, PlusIcon, ArrowTopRightOnSquareIcon, TrashIcon, ChevronLeftIcon, ChevronRightIcon } from '@heroicons/react/24/outline';
import { asistenciaService } from '../../services/asistenciaService';
import { seguimientoService } from '../../services/seguimientoService';
import { administracionService } from '../../services/administracionService';
import { reservasService } from '../../services/reservasService';
import { etiquetaTurno, formatearHora, esNotFound } from '../../utils/fechas';
import { PlanDeAlumno } from '../../components/plan/VistaPlan';
import { obtenerUrlEditable } from '../../utils/onedrive';
import { useConfirm } from '../../hooks/useConfirm';

// ==========================================
// DETALLE Y ASISTENCIA DE LA CLASE
// ==========================================
const tieneLesiones = (ficha) => {
  const texto = ficha?.lesiones?.trim();
  return !!texto && !/^(ninguna?|no|-|n\/a)$/i.test(texto);
};

const PanelDetalles = ({ alumno, ficha }) => {
  if (!alumno) return null;
  const lesion = tieneLesiones(ficha);
  
  return (
    <div className="animate-fade-in bg-white rounded-3xl p-6 md:p-8 shadow-sm border border-gray-100 flex flex-col h-full">
      <div className="hidden lg:flex gap-6 border-b border-gray-100 pb-3 mb-6">
        <span className="font-bold text-mm-dark border-b-2 border-mm-purple pb-3 -mb-3">{alumno.nombreCompleto}</span>
      </div>

      {ficha === undefined ? (
        <p className="text-sm text-gray-400">Cargando datos...</p>
      ) : ficha === null ? (
        <p className="text-sm text-red-500 font-medium">No se pudo cargar la ficha técnica.</p>
      ) : (
        <div className="flex flex-col gap-8 flex-1">
          <div>
            <h3 className="text-[11px] font-bold text-gray-400 uppercase tracking-widest mb-4">Ficha Técnica</h3>
            <div className="bg-gray-50 rounded-2xl p-5 flex flex-col gap-4">
              <div className="flex flex-col md:flex-row md:items-center justify-between gap-1">
                <span className="text-sm font-medium text-gray-500">Objetivos</span>
                <span className="text-sm font-bold text-mm-dark text-right">{ficha.objetivos || 'Sin objetivos cargados'}</span>
              </div>
              <hr className="border-gray-200" />
              <div className="flex flex-col md:flex-row md:items-center justify-between gap-1">
                <span className="text-sm font-medium text-gray-500">Lesiones</span>
                <span className={`text-sm font-bold text-right ${lesion ? 'text-amber-600' : 'text-mm-dark'}`}>{ficha.lesiones || 'Ninguna'}</span>
              </div>
            </div>
          </div>

          <div className="flex-1 flex flex-col">
            <h3 className="text-[11px] font-bold text-gray-400 uppercase tracking-widest mb-4 flex items-center justify-between">
              <span>Plan de Entrenamiento</span>
              {ficha.driveItemId && (
                 <a href={obtenerUrlEditable(ficha.driveItemId)} target="_blank" rel="noopener noreferrer" className="text-mm-purple hover:underline flex items-center gap-1">
                   Abrir normal <ArrowTopRightOnSquareIcon className="w-3 h-3" />
                 </a>
              )}
            </h3>
            <div className="flex-1 min-h-100 bg-gray-50 rounded-2xl overflow-hidden border border-gray-100 relative">
              {ficha.driveItemId ? (
                <PlanDeAlumno usuarioId={alumno.usuarioId} urlRespaldo={ficha.driveItemId} urlEditable={obtenerUrlEditable(ficha.driveItemId)} />
              ) : (
                <div className="absolute inset-0 flex flex-col items-center justify-center text-center p-6">
                  <span className="text-4xl mb-2">📋</span>
                  <p className="text-sm font-bold text-gray-400">Sin plan vinculado</p>
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export const AsistenciaClase = () => {
  const { turnoId: horarioIdUrl } = useParams();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const [confirmar, confirmDialog] = useConfirm();

  const [detalle, setDetalle] = useState(null);
  const [noEncontrado, setNoEncontrado] = useState(false);
  const [hayError, setHayError] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);

  const [asistencia, setAsistencia] = useState({});
  const [fichas, setFichas] = useState({});
  const [alumnoSeleccionado, setAlumnoSeleccionado] = useState(null);

  const [claseAnterior, setClaseAnterior] = useState(null);
  const [claseSiguiente, setClaseSiguiente] = useState(null);
  
  const [busquedaAlumno, setBusquedaAlumno] = useState('');
  const [usuariosSistema, setUsuariosSistema] = useState([]);
  const [isBuscando, setIsBuscando] = useState(false);

  useEffect(() => {
    administracionService.getUsuarios().then(res => setUsuariosSistema(res || []));
  }, []);

  const cargar = useCallback(async () => {
    try {
      setIsLoading(true);
      setHayError(false);
      setNoEncontrado(false);

      const fecha = searchParams.get('fecha');
      
      const data = await asistenciaService.getDetalleClase(horarioIdUrl, fecha);
      
      if (fecha) data.fecha = fecha;
      setDetalle(data);

      const inicial = {};
      data.alumnosPresentes.forEach((a) => { inicial[a.reservaId] = a.estado !== 'Ausente'; });
      setAsistencia(inicial);

      const resultados = await Promise.allSettled(
        data.alumnosPresentes.map((a) => seguimientoService.getFichaAlumno(a.usuarioId))
      );
      const mapa = {};
      data.alumnosPresentes.forEach((a, i) => {
        mapa[a.usuarioId] = resultados[i].status === 'fulfilled' ? resultados[i].value : null;
      });
      setFichas(mapa);

      try {
        const grillaDelDia = await reservasService.getGrillaPorFecha(fecha); 
        
        const indexActual = grillaDelDia.findIndex(t => 
          (t.horarioId && t.horarioId.toString() === horarioIdUrl.toString()) ||
          (t.id && t.id.toString() === horarioIdUrl.toString()) ||
          (t.turnoId && t.turnoId.toString() === horarioIdUrl.toString())
        );

        if (indexActual > 0) {
          setClaseAnterior(grillaDelDia[indexActual - 1]);
        } else {
          setClaseAnterior(null);
        }

        if (indexActual !== -1 && indexActual < grillaDelDia.length - 1) {
          setClaseSiguiente(grillaDelDia[indexActual + 1]);
        } else {
          setClaseSiguiente(null);
        }
      } catch (e) {
        console.error("No se pudo cargar la grilla para los botones de navegación", e);
      }
      
      if (data.alumnosPresentes.length > 0 && !alumnoSeleccionado) {
        setAlumnoSeleccionado(data.alumnosPresentes[0].reservaId);
      }
      
    } catch (error) {
      if (esNotFound(error)) {
        setDetalle({
          turnoId: null,
          horarioId: horarioIdUrl, 
          fecha: searchParams.get('fecha'),
          horaInicio: searchParams.get('hora') || '00:00:00',
          alumnosPresentes: [],
          alumnosQueAvisaron: []
        });
        setAsistencia({});
        setFichas({});
      } else {
        setHayError(true);
        toast.error('No se pudo cargar la clase.');
      }
    } finally {
      setIsLoading(false);
    }
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [horarioIdUrl, searchParams]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect
    cargar();
  }, [cargar]);

  const marcar = (e, reservaId, presente) => {
    e.stopPropagation();
    setAsistencia((prev) => ({ ...prev, [reservaId]: presente }));
  };

  const handleGuardar = async () => {
    try {
      setIsSaving(true);
      const idReal = detalle.turnoId || horarioIdUrl; 
      
      const respuesta = await asistenciaService.guardarAsistencia({
        turnoId: Number(idReal),
        asistencias: detalle.alumnosPresentes.map((a) => ({ reservaId: a.reservaId, asistio: !!asistencia[a.reservaId] }))
      });
      toast.success(respuesta?.message || 'Asistencia guardada.');
      await cargar();
    } catch (error) {
      toast.error(error.response?.data?.message || 'No se pudo guardar la asistencia.');
    } finally {
      setIsSaving(false);
    }
  };

  const handleRevertir = async () => {
    const ok = await confirmar({
      title: '¿Borrar asistencia guardada?',
      message: 'Los alumnos volverán a figurar con reserva activa (sin asistencia tomada) y podrán gestionar su turno normalmente.',
      confirmText: 'Sí, revertir',
      confirmButtonColor: 'bg-red-500 hover:bg-red-600'
    });

    if (!ok) return;

    try {
      setIsSaving(true);
      const idReal = detalle.turnoId || horarioIdUrl;
      const respuesta = await asistenciaService.revertirAsistencia(Number(idReal));
      toast.success(respuesta?.message || 'Asistencia borrada correctamente.');
      await cargar();
    } catch (error) {
      toast.error(error.response?.data?.message || 'No se pudo revertir la asistencia.');
    } finally {
      setIsSaving(false);
    }
  };

  const anotarAlumnoRapido = async (usuarioId, nombre) => {
    try {
      setIsBuscando(true);
      await reservasService.reservarTurno({
        horarioId: horarioIdUrl,
        fecha: detalle.fecha,
        usuarioId: usuarioId
      });
      toast.success(`${nombre} anotado a la clase.`);
      setBusquedaAlumno('');
      await cargar();
    } catch (error) {
      toast.error(error.response?.data?.message || 'No se pudo anotar al alumno.');
    } finally {
      setIsBuscando(false);
    }
  };

  const navegarAClase = (horarioId, horaInicio) => {
    const nuevaRuta = window.location.pathname.replace(horarioIdUrl, horarioId);
    const fechaActual = searchParams.get('fecha');
    
    navigate(`${nuevaRuta}?fecha=${fechaActual}&hora=${horaInicio}`);
  };

  const volver = () => {
    const rutaGrilla = window.location.pathname.startsWith('/admin') 
      ? '/admin/horarios'
      : '/profe/turnos';
    navigate(rutaGrilla);
  };

  if (isLoading && !detalle) {
    return (
      <div className="flex flex-col items-center justify-center min-h-[40vh] animate-pulse">
        <div className="w-10 h-10 border-4 border-mm-purple border-t-transparent rounded-full animate-spin mb-4"></div>
        <p className="text-sm font-bold text-mm-dark opacity-50">Cargando clase...</p>
      </div>
    );
  }

  if (noEncontrado || hayError || !detalle) {
    return (
      <div className="max-w-lg mx-auto text-center bg-mm-surface rounded-4xl p-8 shadow-sm border border-gray-100 mt-10">
        <p className="text-sm font-bold text-mm-dark opacity-60 mb-4">
          {noEncontrado ? 'No encontramos esa clase.' : 'No pudimos cargar la clase.'}
        </p>
        <button onClick={volver} className="bg-mm-light text-mm-dark px-6 py-2 rounded-full font-semibold text-sm">Volver a la grilla</button>
      </div>
    );
  }

  const alumnos = detalle.alumnosPresentes;
  const presentes = alumnos.filter((a) => asistencia[a.reservaId]).length;
  const alumnoActivo = alumnos.find(a => a.reservaId === alumnoSeleccionado);
  const fichaActiva = alumnoActivo ? fichas[alumnoActivo.usuarioId] : null;

  const asistenciaYaGuardada = alumnos.length > 0 && alumnos.some(
    (a) => a.estado === 'Asistio' || a.estado === 'Ausente'
  );

  const idsPresentes = alumnos.map(a => a.usuarioId);
  const resultadosBusqueda = busquedaAlumno 
    ? usuariosSistema
        .filter(u => u.rol === 'Alumno' && !idsPresentes.includes(u.id) && u.nombreCompleto.toLowerCase().includes(busquedaAlumno.toLowerCase()))
        .slice(0, 3)
    : [];

  return (
    <div className="animate-fade-in max-w-7xl mx-auto pb-10">
      {confirmDialog}
      
      <div className="flex items-center gap-4 mb-6 md:mb-8">
        <button onClick={volver} className="w-10 h-10 bg-white rounded-full flex items-center justify-center text-mm-dark shadow-sm hover:bg-gray-50 transition-colors active:scale-95">
          <ArrowLeftIcon className="w-5 h-5" />
        </button>
        <div>
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="text-2xl md:text-3xl font-display font-black text-mm-dark leading-none">
              Turno de las {formatearHora(detalle.horaInicio)} hs
            </h1>
            
            {alumnos.length > 0 && (
              <span className={`text-[11px] font-bold px-3 py-1 rounded-full uppercase tracking-wider flex items-center gap-1.5 ${
                asistenciaYaGuardada 
                  ? 'bg-green-100 text-green-700 border border-green-200' 
                  : 'bg-gray-100 text-gray-500 border border-gray-200'
              }`}>
                <span className={`w-2 h-2 rounded-full ${asistenciaYaGuardada ? 'bg-green-500' : 'bg-gray-400'}`} />
                {asistenciaYaGuardada ? 'Asistencia Guardada' : 'Asistencia sin guardar'}
              </span>
            )}
          </div>
          <p className="text-sm font-bold text-gray-400 mt-1 uppercase tracking-wider">{etiquetaTurno(detalle.fecha, detalle.horaInicio)}</p>
        </div>
        <div className="ml-auto flex items-center gap-2">
          {claseAnterior && (
            <button
              onClick={() => navegarAClase(claseAnterior.horarioId, claseAnterior.horaInicio)}
              className="flex items-center gap-1 bg-white border border-gray-200 px-3 py-2 rounded-xl text-sm font-bold text-gray-600 hover:text-mm-purple hover:border-purple-200 transition-colors shadow-sm"
              title="Ir a la clase anterior"
            >
              <ChevronLeftIcon className="w-4 h-4" />
              <span className="hidden sm:inline">Anterior</span>
            </button>
          )}
          {claseSiguiente && (
            <button
              onClick={() => navegarAClase(claseSiguiente.horarioId, claseSiguiente.horaInicio)}
              className="flex items-center gap-1 bg-white border border-gray-200 px-3 py-2 rounded-xl text-sm font-bold text-gray-600 hover:text-mm-purple hover:border-purple-200 transition-colors shadow-sm"
              title="Ir a la clase siguiente"
            >
              <span className="hidden sm:inline">Siguiente</span>
              <ChevronRightIcon className="w-4 h-4" />
            </button>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-8">
        
        {/* COLUMNA IZQUIERDA */}
        <div className="lg:col-span-4 flex flex-col gap-4">

          {/* BUSCADOR RÁPIDO PARA ANOTAR */}
          <div className="relative z-20">
            <div className="relative flex items-center">
              <MagnifyingGlassIcon className="w-5 h-5 text-gray-400 absolute left-4" />
              <input
                type="text"
                placeholder="Anotar alumno a la clase..."
                value={busquedaAlumno}
                onChange={(e) => setBusquedaAlumno(e.target.value)}
                className="w-full bg-white border border-mm-purple text-mm-dark rounded-2xl pl-11 pr-4 py-3 text-sm font-bold outline-none focus:ring-2 focus:ring-mm-purple/20 transition-all shadow-sm"
              />
            </div>
            
            {busquedaAlumno && (
              <div className="absolute top-full left-0 right-0 mt-2 bg-white rounded-xl overflow-hidden shadow-lg border border-gray-100">
                {resultadosBusqueda.length > 0 ? (
                  resultadosBusqueda.map(u => (
                    <button
                      key={u.id}
                      onClick={() => anotarAlumnoRapido(u.id, u.nombreCompleto)}
                      disabled={isBuscando}
                      className="w-full text-left px-4 py-3 text-sm font-bold text-mm-dark hover:bg-purple-50 border-b border-gray-50 last:border-0 transition-colors flex justify-between items-center group"
                    >
                      {u.nombreCompleto}
                      <span className="flex items-center gap-1 text-[10px] bg-purple-100 text-mm-purple px-2 py-1 rounded-md">
                        <PlusIcon className="w-3 h-3" /> Anotar
                      </span>
                    </button>
                  ))
                ) : (
                  <div className="px-4 py-3 text-sm text-gray-500 text-center font-medium">No se encontraron alumnos disponibles.</div>
                )}
              </div>
            )}
          </div>

          <div className="flex items-center justify-between px-2 mb-2 mt-4">
            <span className="text-xs font-bold text-gray-400 uppercase tracking-wider">Asistencia ({presentes}/{alumnos.length})</span>
          </div>

          {alumnos.length === 0 ? (
            <div className="bg-white rounded-3xl p-8 text-center shadow-sm border border-gray-100">
              <p className="text-sm font-bold text-mm-dark opacity-40">No hay alumnos inscriptos.</p>
            </div>
          ) : (
            <div className="flex flex-col gap-3">
              {alumnos.map((alumno) => {
                const ficha = fichas[alumno.usuarioId];
                const lesion = tieneLesiones(ficha);
                const isSelected = alumnoSeleccionado === alumno.reservaId;
                const presente = !!asistencia[alumno.reservaId];
                const iniciales = alumno.nombreCompleto.split(' ').map(n => n[0]).join('').substring(0, 2).toUpperCase();

                const fechaClase = new Date(`${detalle.fecha}T${detalle.horaInicio}`);
                const claseYaArranco = new Date() > fechaClase;

                const esPrimeraSemana = alumno.primeraClase;
                const bgTurnoActivo = esPrimeraSemana ? 'bg-green-50' : 'bg-white';
                const borderTurnoActivo = esPrimeraSemana ? 'border-green-300' : 'border-mm-purple';

                return (
                  <div key={alumno.reservaId} className="flex flex-col gap-2 relative">
                    <div 
                      onClick={() => setAlumnoSeleccionado(alumno.reservaId)}
                      className={`cursor-pointer rounded-2xl p-3 flex items-center gap-3 transition-all duration-200 border-2 ${
                        isSelected 
                          ? `${bgTurnoActivo} ${borderTurnoActivo} shadow-md scale-[1.02]` 
                          : `${esPrimeraSemana ? 'bg-green-50/50' : 'bg-white'} border-transparent shadow-sm hover:border-purple-100`
                      } ${!presente ? 'opacity-60 grayscale-30' : ''}`}
                    >
                      <div className={`w-10 h-10 rounded-full flex items-center justify-center shrink-0 font-bold text-sm ${isSelected ? 'bg-purple-100 text-mm-purple' : 'bg-gray-100 text-gray-500'}`}>
                        {alumno.fotoPerfilUrl ? (
                          <img 
                            src={alumno.fotoPerfilUrl} 
                            alt={alumno.nombreCompleto} 
                            className="w-full h-full rounded-full object-cover shadow-sm"
                          />
                        ) : (
                          <span className="flex items-center justify-center w-full h-full">
                            {iniciales}
                          </span>
                        )}
                      </div>

                      <div className="flex-1 min-w-0">
                        <p className={`font-bold text-sm truncate ${!presente ? 'text-gray-500 line-through' : 'text-mm-dark'}`}>
                          {alumno.nombreCompleto}
                        </p>
                        <div className="flex items-center gap-2 mt-0.5">
                          {lesion && <ExclamationTriangleIcon className="w-3.5 h-3.5 text-amber-500" />}
                          {esPrimeraSemana && (
                            <span className="text-[10px] font-bold text-green-700 bg-green-200 px-2 py-0.5 rounded-full uppercase tracking-wider">
                              Primera semana
                            </span>
                          )}
                        </div>
                      </div>

                      <div className="flex items-center gap-2">
                        {!claseYaArranco && (
                          <button
                            onClick={async (e) => {
                              e.stopPropagation();
                              const ok = await confirmar({
                                title: '¿Cancelar la clase?',
                                message: `¿Quitar a ${alumno.nombreCompleto} de la clase? Se liberará su crédito.`,
                                confirmText: 'Sí, quitar',
                                confirmButtonColor: 'bg-red-500 hover:bg-red-600'
                              });
                              
                              if (ok) {
                                try {
                                  await reservasService.cancelarClase({ 
                                    usuarioId: alumno.usuarioId, 
                                    turnoId: detalle.turnoId || horarioIdUrl,
                                    motivo: "Cancelado por el profe al tomar asistencia" 
                                  });
                                  toast.success("Clase cancelada");
                                  await cargar();
                                } catch (error) {
                                  toast.error(error.response?.data?.message || "No se pudo cancelar");
                                }
                              }
                            }}
                            className="w-8 h-8 rounded-lg flex items-center justify-center text-gray-300 hover:bg-red-50 hover:text-red-500 transition-colors border border-transparent hover:border-red-100"
                            title="Cancelar asistencia y devolver crédito"
                          >
                            <TrashIcon className="w-4 h-4" />
                          </button>
                        )}

                        {/* Botones de Asistencia */}
                        <div className="flex items-center bg-gray-50 rounded-xl p-1 shrink-0 border border-gray-100">
                          <button
                            onClick={(e) => marcar(e, alumno.reservaId, true)}
                            className={`w-8 h-8 rounded-lg flex items-center justify-center transition-colors ${presente ? 'bg-mm-purple text-white shadow-sm' : 'text-gray-300 hover:text-mm-purple'}`}
                          >
                            <CheckIcon className="w-5 h-5" />
                          </button>
                          <button
                            onClick={(e) => marcar(e, alumno.reservaId, false)}
                            className={`w-8 h-8 rounded-lg flex items-center justify-center transition-colors ${!presente ? 'bg-mm-dark text-white shadow-sm' : 'text-gray-300 hover:text-mm-dark'}`}
                          >
                            <XMarkIcon className="w-5 h-5" />
                          </button>
                        </div>
                      </div>
                    </div>

                    {isSelected && (
                      <div className="lg:hidden mt-2 mb-4">
                         <PanelDetalles alumno={alumnoActivo} ficha={fichaActiva} />
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          )}

          {detalle.alumnosQueAvisaron.length > 0 && (
            <div className="mt-4">
              <span className="text-xs font-bold text-gray-400 uppercase tracking-wider px-2">Avisaron que no vienen</span>
              <div className="flex flex-col gap-2 mt-3">
                {detalle.alumnosQueAvisaron.map((a) => (
                  <div key={a.usuarioId} className="bg-white rounded-2xl p-4 border border-gray-100 shadow-sm opacity-60">
                    <p className="font-bold text-sm text-gray-500 line-through">{a.nombreCompleto}</p>
                    {a.motivo && <p className="text-xs text-gray-400 mt-0.5">{a.motivo}</p>}
                  </div>
                ))}
              </div>
            </div>
          )}

          {alumnos.length > 0 && (
            <div className="mt-6 pb-6 flex flex-col gap-2.5">
              <button
                onClick={handleGuardar}
                disabled={isSaving}
                className="w-full bg-mm-purple text-white font-bold rounded-2xl py-4 text-sm shadow-sm disabled:opacity-70 active:scale-95 transition-all hover:bg-mm-purple/80"
              >
                {isSaving ? 'Procesando...' : 'Guardar asistencia'}
              </button>

              {asistenciaYaGuardada && (
                <button
                  onClick={handleRevertir}
                  disabled={isSaving}
                  className="w-full bg-white border border-red-200 text-red-500 font-bold rounded-2xl py-3 text-xs uppercase tracking-wider shadow-sm disabled:opacity-70 active:scale-95 transition-all hover:bg-red-50"
                >
                  Borrar asistencia
                </button>
              )}
            </div>
          )}
        </div>

        {/* COLUMNA DERECHA: Ficha y Plan */}
        <div className="hidden lg:block lg:col-span-8">
          {alumnoActivo ? (
            <PanelDetalles alumno={alumnoActivo} ficha={fichaActiva} />
          ) : (
             <div className="bg-white rounded-3xl p-12 border border-gray-100 shadow-sm text-center h-full flex flex-col items-center justify-center">
                <p className="text-lg font-bold text-gray-400">Seleccioná un alumno de la lista para ver su ficha y plan.</p>
             </div>
          )}
        </div>

      </div>
    </div>
  );
};