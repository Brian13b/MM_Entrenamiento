import { useCallback, useEffect, useState } from 'react';
import { seguimientoService } from '../../services/seguimientoService';
import { PlanFrame } from '../perfil/PlanFrame';
import Encabezado from './Encabezado';
import PlanAlumno from './PlanAlumno';
import PlanStaff from './PlanStaff';

const accion = 'rounded-xl bg-gray-100 px-3 py-1.5 text-sm font-medium text-gray-600 hover:bg-gray-200 disabled:opacity-40';

const hora = (iso) => new Date(iso).toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' });

/**
 * Muestra el plan leído del Excel. Si no se puede leer (sin enlace válido, plantilla distinta,
 * OneDrive no responde), cae al iframe de antes con el mismo enlace.
 *
 * cargar(actualizar) -> { disponible, mensaje, mesos, errores, actualizadoEl }
 */
export const VistaPlan = ({ cargar, vista = 'alumno', urlRespaldo, urlEditable, alto }) => {
  const [plan, setPlan] = useState(null);
  const [cargando, setCargando] = useState(true);
  const [errorRed, setErrorRed] = useState(false);
  const [numero, setNumero] = useState(null);

  const leer = useCallback(async (actualizar) => {
    setCargando(true);
    setErrorRed(false);
    try {
      const datos = await cargar(actualizar);
      setPlan(datos);
      // El meso actual es el más alto con algo cargado; si ninguno tiene datos, el primero.
      setNumero((previo) => previo ?? (datos.mesos.find((m) => m.tieneDatos) ?? datos.mesos[0])?.numero ?? null);
    } catch {
      setErrorRed(true);
    } finally {
      setCargando(false);
    }
  }, [cargar]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect
    leer(false);
  }, [leer]);

  if (cargando && !plan) {
    return <p className="p-6 text-sm font-bold text-gray-400 animate-pulse">Cargando plan...</p>;
  }

  const meso = plan?.disponible ? plan.mesos.find((m) => m.numero === numero) : null;

  if (!meso) {
    // Respaldo: el iframe de siempre. Profes y admin además ven por qué no se pudo leer.
    return (
      <div className="space-y-2">
        {vista === 'staff' && (errorRed || plan?.mensaje) && (
          <p className="rounded-xl bg-amber-100 p-3 text-xs text-amber-900">
            {errorRed ? 'No se pudo consultar el plan.' : plan.mensaje} Se muestra el Excel original.
          </p>
        )}
        {vista === 'staff' && urlEditable && (
          <div className="flex justify-end">
            <a className={accion} href={urlEditable} target="_blank" rel="noopener noreferrer">Editar en Excel ↗</a>
          </div>
        )}
        {urlRespaldo && <PlanFrame url={urlRespaldo} alto={alto} />}
      </div>
    );
  }

  return (
    <div className="space-y-4 p-4">
      <div className="flex flex-wrap items-center gap-2">
        <select
          value={numero}
          onChange={(e) => setNumero(Number(e.target.value))}
          aria-label="Meso"
          className="-ml-1 bg-transparent text-base font-bold"
        >
          {plan.mesos.map((m) => <option key={m.numero} value={m.numero}>Meso {m.numero}</option>)}
        </select>
        {plan.actualizadoEl && (
          <span className="text-xs text-gray-500">Actualizado a las {hora(plan.actualizadoEl)}</span>
        )}
        <span className="flex-1" />
        <button className={accion} disabled={cargando} onClick={() => leer(true)}>
          ↻ {cargando ? 'Leyendo…' : 'Actualizar'}
        </button>
        {vista === 'staff' && urlEditable && (
          <a className={accion} href={urlEditable} target="_blank" rel="noopener noreferrer">Editar en Excel ↗</a>
        )}
      </div>

      {vista === 'staff' && plan.errores.map((x, i) => (
        <p key={i} className="rounded-xl bg-amber-100 p-3 text-xs text-amber-900">{x.hoja}: {x.motivo}</p>
      ))}

      {vista === 'alumno' ? (
        <>
          <PlanAlumno key={meso.numero} meso={meso} />
          <Encabezado encabezado={meso.encabezado} />
        </>
      ) : <PlanStaff key={meso.numero} meso={meso} />}
    </div>
  );
};

const cargarMiPlan = (actualizar) => seguimientoService.getMiPlanLeido(actualizar);

export const MiPlan = ({ urlRespaldo }) => (
  <VistaPlan cargar={cargarMiPlan} vista="alumno" urlRespaldo={urlRespaldo} />
);

// Profe y admin: el plan de un alumno cualquiera. key = alumno para no arrastrar el estado de otro.
export const PlanDeAlumno = ({ usuarioId, urlRespaldo, urlEditable, alto }) => {
  const cargar = useCallback((actualizar) => seguimientoService.getPlanLeidoAlumno(usuarioId, actualizar), [usuarioId]);
  return (
    <VistaPlan key={usuarioId} cargar={cargar} vista="staff" urlRespaldo={urlRespaldo} urlEditable={urlEditable} alto={alto} />
  );
};
