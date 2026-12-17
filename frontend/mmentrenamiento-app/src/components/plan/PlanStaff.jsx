import { useState } from 'react'
import { Movilidad, Pastilla } from './comunes'
import {
  COLORES, cantidadEjercicios, colorDelBloque, limpio, semanaActual, seriesDelBloque, textoReps, tituloDia,
} from './planes'

const SEMANAS = [0, 1, 2, 3]

function Celda({ dato, colorYaMarcado }) {
  const reps = limpio(dato?.repeticiones)
  const peso = limpio(dato?.peso)
  const color = colorYaMarcado ? null : dato?.color

  if (!reps && !peso) {
    return color ? <Pastilla color={color}>{dato.series ?? ''} series</Pastilla> : <span className="text-gray-500">–</span>
  }
  const contenido = (
    <span className="flex flex-col items-center leading-tight">
      {reps && <span>{textoReps(reps)}</span>}
      {peso && <span className="text-[13px] text-gray-500">{peso}</span>}
    </span>
  )
  return color ? <Pastilla color={color}>{contenido}</Pastilla> : contenido
}

function Bloque({ bloque, actual }) {
  const porSemana = SEMANAS.map((s) => ({ series: seriesDelBloque(bloque, s), color: colorDelBloque(bloque, s) }))

  return (
    <>
      <tr className="border-b border-gray-200 font-bold text-mm-purple">
        <th className="px-2 pt-4 pb-2 text-left">{bloque.nombre}</th>
        {porSemana.map(({ series, color }, s) => (
          <td key={s} className={`px-1 pt-4 pb-2 text-center ${s === actual ? 'bg-mm-purple/10' : ''}`}>
            {series && (color ? <Pastilla color={color}>{series} series</Pastilla> : `${series} series`)}
          </td>
        ))}
      </tr>
      {bloque.ejercicios.map((e, i) => (
        <tr key={i} className="border-b border-gray-200">
          <td className="px-2 py-3">{e.nombre}</td>
          {SEMANAS.map((s) => {
            const { series, color } = porSemana[s]
            const propias = !series && e.semanas[s]?.series
            return (
              <td key={s} className={`px-1 py-2 text-center ${s === actual ? 'bg-mm-purple/10' : ''}`}>
                <Celda dato={e.semanas[s]} colorYaMarcado={!!color} />
                {propias && <span className="block text-xs font-semibold text-mm-purple">{propias} series</span>}
              </td>
            )
          })}
        </tr>
      ))}
    </>
  )
}

export default function PlanStaff({ meso }) {
  const [numero, setNumero] = useState(meso.apertura.dia)
  const indice = Math.max(0, meso.dias.findIndex((d) => d.numero === numero))
  const dia = meso.dias[indice]
  const actual = semanaActual(meso, indice)

  return (
    <div className="space-y-4 text-sm">
      <div className="flex flex-wrap gap-2">
        {meso.dias.map((d) => (
          <button key={d.numero} onClick={() => setNumero(d.numero)}
            className={`rounded-xl px-4 py-2.5 font-medium ${d === dia ? 'bg-mm-purple text-white' : 'bg-gray-100 text-gray-600'}`}>
            Día {d.numero}{d === dia && tituloDia(d) ? ` · ${tituloDia(d)}` : ''}
          </button>
        ))}
      </div>

      {dia.movilidad.length > 0 && (
        <Movilidad bloques={dia.movilidad} className="rounded-xl bg-gray-100 px-4 py-2.5 text-gray-600"
          texto={`Movilidad y entrada en calor (${cantidadEjercicios(dia.movilidad)} ejercicios)`} />
      )}

      <div className="overflow-x-auto">
        <table className="w-full min-w-[560px] table-fixed border-collapse">
          <colgroup>
            <col className="w-[34%]" />
            {SEMANAS.map((s) => <col key={s} />)}
          </colgroup>
          <thead>
            <tr className="border-b-2 border-gray-200 text-gray-500">
              <th className="px-2 text-left font-semibold">Ejercicio</th>
              {SEMANAS.map((s) => {
                // Fecha en amarillo en el Excel: el profe dio ese día por entrenado, tenga o no escrita la fecha.
                const pintada = dia.entrenadoMarcado?.[s];
                return (
                <th key={s} className={`py-3 font-semibold ${pintada ? COLORES.amarillo.fondo : ''} ${s === actual ? (pintada ? 'border-b-4 border-mm-purple' : 'bg-mm-purple/10') : ''}`}
                  >
                  Semana {s + 1}
                  {dia.fechasEntrenado[s] && <span className="block font-medium">{dia.fechasEntrenado[s]}</span>}
                </th>
                );
              })}
            </tr>
          </thead>
          <tbody>
            {dia.bloques.map((b, i) => <Bloque key={i} bloque={b} actual={actual} />)}
          </tbody>
        </table>
      </div>
    </div>
  )
}
