import { useState } from 'react'
import { Movilidad } from './comunes'
import { COLORES, cantidadEjercicios, limpio, semanaConDatos, seriesDelBloque, textoReps, tituloDia } from './planes'

const boton = (activo) =>
  `min-w-11 rounded-xl px-4 py-2 text-sm font-medium disabled:opacity-40 ${activo ? 'bg-mm-purple text-white' : 'bg-gray-100 text-gray-600'}`

function Bloque({ bloque, semana }) {
  const series = seriesDelBloque(bloque, semana)
  const colores = [...new Set(bloque.ejercicios.map((e) => e.semanas[semana].color).filter(Boolean))]
  const principal = COLORES[colores[0]]

  return (
    <section className={`rounded-2xl border p-4 ${principal ? principal.borde : 'border-gray-200'}`}>
      <header className="flex items-center justify-between gap-2 text-xs text-gray-500">
        <span>{bloque.nombre}</span>
        {principal ? (
          <span className={`rounded-lg px-2.5 py-1 font-bold ${principal.fondo}`}>
            {[series && `${series} series`, ...colores.map((c) => COLORES[c].nombre)].filter(Boolean).join(' · ')}
          </span>
        ) : series && <span>{series} series</span>}
      </header>

      {bloque.ejercicios.map((e, i) => {
        const s = e.semanas[semana]
        const reps = limpio(s.repeticiones)
        const peso = limpio(s.peso)
        return (
          <div key={i} className="mt-3 flex items-start justify-between gap-3">
            <p className="flex items-center gap-2 text-sm">
              {s.color && <span className={`h-2 w-2 shrink-0 rounded-full ${COLORES[s.color].punto}`} />}
              {e.nombre}
            </p>
            <div className="max-w-[45%] shrink-0 text-right">
              <p className="text-sm font-bold">{reps ? textoReps(reps) : peso ? '' : '–'}</p>
              {peso && <p className="text-xs text-gray-500">{peso}</p>}
              {!series && s.series && <p className="text-xs text-gray-500">{s.series} series</p>}
            </div>
          </div>
        )
      })}
    </section>
  )
}

export default function PlanAlumno({ meso }) {
  const [numero, setNumero] = useState(meso.apertura.dia)
  const [semana, setSemana] = useState(meso.apertura.semana - 1)
  const indice = Math.max(0, meso.dias.findIndex((d) => d.numero === numero))
  const dia = meso.dias[indice]
  const fecha = dia.fechasEntrenado[semana]

  return (
    <div className="space-y-3">
      <div className="flex gap-2">
        {[0, 1, 2, 3].map((s) => (
          <button key={s} className={boton(s === semana)} onClick={() => setSemana(s)}
            aria-label={`Semana ${s + 1}`} disabled={!meso.dias.some((d) => semanaConDatos(d, s))}>
            {s === semana ? `Semana ${s + 1}` : s + 1}
          </button>
        ))}
      </div>
      <div className="flex flex-wrap gap-2">
        {meso.dias.map((d) => (
          <button key={d.numero} className={boton(d === dia)} onClick={() => setNumero(d.numero)}>Día {d.numero}</button>
        ))}
      </div>
      <p className="text-xs text-gray-500">
        {[tituloDia(dia), fecha ? `entrenado el ${fecha}` : 'sin entrenar todavía'].filter(Boolean).join(' · ')}
      </p>

      {dia.movilidad.length > 0 && (
        <Movilidad bloques={dia.movilidad} className="rounded-2xl border border-gray-200 px-4 py-3 text-xs text-gray-500"
          texto="Movilidad y entrada en calor" derecha={<span>{cantidadEjercicios(dia.movilidad)}</span>} />
      )}

      {semanaConDatos(dia, semana) ? (
        <>
          {!meso.semanasCargadas[indice][semana] && (
            <p className="text-xs text-gray-500">Todavía faltan las repeticiones y el peso de esta semana.</p>
          )}
          {dia.bloques.map((b, i) => <Bloque key={i} bloque={b} semana={semana} />)}
        </>
      ) : <p className="text-sm text-gray-500">Esta semana todavía no está cargada.</p>}
    </div>
  )
}
