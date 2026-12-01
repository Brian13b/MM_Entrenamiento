import { useState, useEffect, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { CalendarDaysIcon } from '@heroicons/react/24/solid';
import { useAuthStore } from '../../store/useAuthStore';
import toast from 'react-hot-toast';

import { reservasService } from '../../services/reservasService';
import { membresiasService } from '../../services/membresiasService';
import { administracionService } from '../../services/administracionService';
import { usuarioService } from '../../services/usuarioService';
import { ConfirmDialog } from '../../components/ui/ConfirmDialog';
import { etiquetaTurno, etiquetaTipoReserva, esNotFound, claseYaInicio } from '../../utils/fechas';

const MENSAJE_SIN_AVISOS = "No hay avisos nuevos por el momento.";

const vacioSi404 = (promesa, valorVacio) =>
  promesa.catch((error) => {
    if (esNotFound(error)) return valorVacio;
    throw error;
  });

export const InicioAlumno = () => {
  const navigate = useNavigate();
  const { usuario } = useAuthStore();
  const usuarioId = usuario?.id;

  const [datosDashboard, setDatosDashboard] = useState(null);
  const [isLoading, setIsLoading] = useState(true);
  const [hayError, setHayError] = useState(false);

  const [showCancelModal, setShowCancelModal] = useState(false);
  const [classToCancel, setClassToCancel] = useState(null);
  const [isProcessing, setIsProcessing] = useState(false);

  const fetchDashboard = useCallback(async () => {
    try {
      setIsLoading(true);
      setHayError(false);

      const [misTurnos, billeteras, anuncio, resumen] = await Promise.all([
        reservasService.getMisTurnos(),
        vacioSi404(membresiasService.getMisCreditos(), []),
        administracionService.getAnuncioGlobal(),
        usuarioService.getMiResumen()
      ]);

      const fechaHoy = new Date();
      const billeteraMesActual = billeteras.find(
        (b) => b.mes === fechaHoy.getMonth() + 1 && b.anio === fechaHoy.getFullYear()
      );

      setDatosDashboard({
        creditos: billeteraMesActual?.totalDisponibles ?? 0,
        turnosFijosSemana: misTurnos.turnosFijosActivos ?? 0,
        mensajeImportante: anuncio?.mensaje || MENSAJE_SIN_AVISOS,
        plan: resumen.plan,
        deudor: resumen.deudor,
        mesDeuda: resumen.mesDeuda,
        anioDeuda: resumen.anioDeuda,
        proximasClases: misTurnos.proximasClases ?? []
      });
    } catch (error) {
      setHayError(true);
      toast.error("Error al cargar tu información.");
      console.error(error);
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (usuarioId) {
      // eslint-disable-next-line react-hooks/set-state-in-effect
      fetchDashboard();
    } else {
      setIsLoading(false);
    }
  }, [usuarioId, fetchDashboard]);

  const abrirModalCancelacion = (cls) => {
    setClassToCancel(cls);
    setShowCancelModal(true);
  };

  const confirmarCancelacion = async () => {
    if (!classToCancel) return;

    try {
      setIsProcessing(true);
      const respuesta = await reservasService.cancelarClase({ turnoId: classToCancel.turnoId });
      toast.success(respuesta?.message || "Clase cancelada.");
      await fetchDashboard();
      setShowCancelModal(false);
    } catch (error) {
      toast.error(error.response?.data?.message || "No se pudo cancelar la clase.");
    } finally {
      setIsProcessing(false);
      setClassToCancel(null);
    }
  };

  if (hayError && !datosDashboard) {
    return (
      <div className="flex flex-col items-center justify-center h-64 gap-4">
        <p className="text-sm font-medium text-gray-500">No pudimos cargar tu información.</p>
        <button onClick={fetchDashboard} className="bg-mm-purple text-white px-6 py-2 rounded-full font-semibold text-sm">
          Reintentar
        </button>
      </div>
    );
  }

  if (isLoading || !datosDashboard) {
    return (
      <div className="flex justify-center items-center h-64 text-mm-purple animate-pulse">
        <span className="font-bold text-lg">Cargando tu información...</span>
      </div>
    );
  }

  return (
    <>
      <ConfirmDialog
        isOpen={showCancelModal}
        title="¿Cancelar reserva?"
        message={<>Estás por cancelar tu turno del <strong className="text-mm-dark">{classToCancel && etiquetaTurno(classToCancel.fecha, classToCancel.horaInicio)} hs</strong>. Recuperarás tu crédito para usarlo en otro momento.</>}
        confirmText="Sí, cancelar"
        isLoading={isProcessing}
        onConfirm={confirmarCancelacion}
        onCancel={() => setShowCancelModal(false)}
      />

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-5 gap-6 items-stretch animate-fade-in pt-2">

        {/* Widget: Créditos */}
        <div className="md:col-span-1 lg:col-span-2 bg-mm-surface rounded-4xl p-6 md:p-8 shadow-sm border border-gray-100 flex flex-col justify-between">
          <div className="flex items-start justify-between mb-1">
            <span className="text-sm font-medium tracking-wide uppercase text-mm-dark opacity-50">
              Tus Créditos
            </span>
            {datosDashboard.plan && (
              <div className={`text-xs px-3 py-1 rounded-full font-bold ${datosDashboard.plan.estado === 'Activo' ? 'bg-purple-50 text-mm-purple' : 'bg-red-50 text-red-600'}`}>
                {datosDashboard.plan.estado}
              </div>
            )}
          </div>

          <div className="flex items-end gap-4 mt-2 mb-4">
            <span className="text-[72px] sm:text-[88px] font-display font-black text-mm-purple leading-none tracking-tighter">
              {datosDashboard.creditos}
            </span>
            <div className="pb-3 flex flex-col">
              <span className="text-sm font-medium text-mm-dark opacity-60">créditos</span>
              <span className="text-sm font-medium text-mm-dark opacity-60">disponibles</span>
            </div>
          </div>

          <div className="flex items-center gap-2 rounded-2xl px-4 py-3 bg-mm-light">
            <span className="text-sm md:text-base font-medium text-mm-dark">
              Tienes <span className="text-mm-purple font-bold">{datosDashboard.turnosFijosSemana} turnos fijos</span> esta semana
            </span>
          </div>
        </div>

        {/* Widget: Información y Membresía */}
        <div className="md:col-span-1 lg:col-span-3 bg-mm-surface rounded-4xl p-6 md:p-8 shadow-sm border border-gray-100 flex flex-col justify-between">
          <div>
            <span className="text-sm font-medium tracking-wide uppercase text-mm-dark opacity-50">
              Información importante
            </span>
            <p className="text-sm md:text-base font-semibold my-4 text-mm-dark leading-relaxed">
              {datosDashboard.mensajeImportante}
            </p>
          </div>

          <div className="flex flex-col sm:flex-row items-center justify-center gap-2 sm:gap-6 rounded-2xl px-4 py-4 bg-mm-dark mt-auto">
            {datosDashboard.plan ? (
              (() => {
                const hoy = new Date();
                hoy.setHours(0, 0, 0, 0);
                
                const anioActual = hoy.getFullYear();
                const mesActual = hoy.getMonth();

                if (!datosDashboard.deudor) {
                  const fechaVenc = new Date(anioActual, mesActual + 1, 15);
                  const diasRestantes = Math.ceil((fechaVenc.getTime() - hoy.getTime()) / (1000 * 3600 * 24));
                  
                  return (
                      <>
                        <p className="text-sm font-medium text-mm-light text-center">
                          ¡Gracias por confiar en <span className="text-mm-purple font-bold">MM Entrenamiento</span>!
                        </p>
                        <span className="h-px w-full sm:h-5 sm:w-px bg-gray-600 my-1 sm:my-0" />
                        <p className="text-sm font-medium text-mm-light text-center">
                          Tu membresía vence en <span className="text-mm-purple font-bold">{diasRestantes} {diasRestantes === 1 ? 'día' : 'días'}</span>.
                        </p>
                      </>
                    );
                } else {
                  // Vence el 15 del mes más viejo que debe (puede ser el mes anterior).
                  const fechaVenc = datosDashboard.mesDeuda
                    ? new Date(datosDashboard.anioDeuda, datosDashboard.mesDeuda - 1, 15)
                    : new Date(anioActual, mesActual, 15);
                  const diferenciaTiempo = fechaVenc.getTime() - hoy.getTime();
                  const diasRestantes = Math.ceil(diferenciaTiempo / (1000 * 3600 * 24));

                  if (diasRestantes > 0) {
                    return (
                      <>
                        <p className="text-sm font-medium text-mm-light text-center">
                          Recordá que el <span className="text-mm-purple font-bold">día 15</span> vence la membresía.
                        </p>
                        <span className="h-px w-full sm:h-5 sm:w-px bg-gray-600 my-1 sm:my-0" />
                        <p className="text-sm font-medium text-mm-light text-center">
                          Faltan <span className="text-mm-purple font-bold">{diasRestantes} {diasRestantes === 1 ? 'día' : 'días'}</span>, no te olvides de <span className="text-mm-purple font-bold">abonarla</span>.
                        </p>
                      </>
                    );
                } else if (diasRestantes === 0) {
                    return (
                      <>
                        <p className="text-sm font-bold text-mm-purple text-center">
                          ¡Tu membresía vence hoy 15!
                        </p>
                        <span className="h-px w-full sm:h-5 sm:w-px bg-gray-600 my-1 sm:my-0" />
                        <p className="text-sm font-medium text-mm-light text-center">
                          No te olvides de <span className="text-mm-purple font-bold">abonarla</span>.
                        </p>
                      </>
                    );
                  } else {
                    const diasVencida = Math.abs(diasRestantes);
                    return (
                      <>
                        <p className="text-sm font-bold text-mm-light text-center">
                          Tu membresía se encuentra vencida hace {diasVencida} {diasVencida === 1 ? 'día' : 'días'}.
                        </p>
                        <span className="h-px w-full sm:h-5 sm:w-px bg-gray-600 my-1 sm:my-0" />
                        <p className="text-sm font-medium text-mm-light text-center">
                          Por favor, <span className="text-mm-purple font-bold">regularizá tu situación</span>.
                        </p>
                      </>
                    );
                  }
                }
              })()
            ) : (
              <p className="text-sm font-medium text-mm-light text-center">
                Todavía no tenés una membresía asignada. Consultá con administración.
              </p>
            )}
          </div>
        </div>

        {/* Lista: Próximas Clases */}
        <div className="md:col-span-2 lg:col-span-5 mt-4 pb-6">
          <div className="flex items-center justify-between mb-4 px-1">
            <h2 className="text-lg md:text-xl font-bold text-mm-dark">Próximas Clases</h2>
            <button
              onClick={() => navigate('/alumno/mis-turnos')}
              className="text-sm font-bold text-mm-purple hover:underline cursor-pointer"
            >
              Ver todas
            </button>
          </div>

          {datosDashboard.proximasClases.length === 0 ? (
            <div className="bg-mm-surface rounded-4xl p-8 text-center shadow-sm border border-gray-100">
              <p className="text-sm md:text-base text-mm-dark opacity-50 font-medium">No tenés clases próximas reservadas</p>
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
              {/* PUNTO 13: slice(0, 4) limita la lista a las primeras 4 clases */}
              {datosDashboard.proximasClases.slice(0, 4).map((cls) => (
                <div
                  key={cls.turnoId}
                  className="bg-mm-surface rounded-3xl p-4 flex items-center gap-4 shadow-sm border border-gray-100 transition-all hover:shadow-md"
                >
                  <div className="w-12 h-12 rounded-xl flex items-center justify-center shrink-0 bg-mm-light">
                    <CalendarDaysIcon className="w-6 h-6 text-mm-purple" />
                  </div>
                  <div className="flex-1 min-w-0">
                    <p className="text-[10px] font-bold mb-0.5 uppercase tracking-wider text-mm-purple truncate">
                      {etiquetaTipoReserva(cls.tipoReserva)}
                    </p>
                    <p className="text-sm md:text-base font-bold text-mm-dark truncate">
                      {etiquetaTurno(cls.fecha, cls.horaInicio)}
                    </p>
                  </div>
                  
                  {claseYaInicio(cls.fecha, cls.horaInicio) ? (
                    <span className="text-[11px] font-bold shrink-0 text-gray-400 bg-gray-100 px-3 py-2 rounded-xl text-center leading-tight cursor-not-allowed">
                      Clase<br />iniciada
                    </span>
                  ) : (
                    <button
                      onClick={() => abrirModalCancelacion(cls)}
                      className="text-[11px] font-bold shrink-0 text-red-500 hover:bg-red-50 px-3 py-2 rounded-xl transition-colors text-center leading-tight"
                    >
                      Cancelar<br />Clase
                    </button>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </>
  );
};