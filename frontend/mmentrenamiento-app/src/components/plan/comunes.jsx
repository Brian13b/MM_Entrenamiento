import { COLORES, limpio, textoReps } from './planes'

export function Pastilla({ color, children }) {
  const c = COLORES[color]
  return (
    <span className={`inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1 font-semibold ${c.fondo}`}>
      <span className={`h-2 w-2 rounded-full ${c.punto}`} />
      {children}
    </span>
  )
}

export function Movilidad({ bloques, texto, derecha, className }) {
  return (
    <details className={`group ${className}`}>
      <summary className="flex cursor-pointer list-none items-center gap-2">
        <span className="transition-transform group-open:rotate-90">›</span>
        <span className="flex-1">{texto}</span>
        {derecha}
      </summary>
      <ul className="mt-2 space-y-1 text-mm-dark">
        {bloques.flatMap((b, i) => b.ejercicios.map((e, j) => {
          const s = e.semanas[0]
          const reps = limpio(s.repeticiones)
          return (
            <li key={`${i}-${j}`} className="flex justify-between gap-3">
              <span>{e.nombre}</span>
              <span className="shrink-0 text-right text-gray-500">
                {[s.series && `${s.series} ×`, reps && textoReps(reps), limpio(s.peso)].filter(Boolean).join(' ')}
              </span>
            </li>
          )
        }))}
      </ul>
    </details>
  )
}
