export const COLORES = {
  amarillo: { nombre: 'amarillo', fondo: 'bg-[#fdf0a8] text-[#5c4a00]', punto: 'bg-[#e0b000]', borde: 'border-[#e0b000]' },
  naranja: { nombre: 'naranja', fondo: 'bg-[#fbd5b5] text-[#8a3d0a]', punto: 'bg-[#ea7a1c]', borde: 'border-[#ea7a1c]' },
  azul: { nombre: 'azul', fondo: 'bg-sky-100 text-sky-900', punto: 'bg-sky-500', borde: 'border-sky-400' },
  violeta: { nombre: 'violeta', fondo: 'bg-violet-100 text-violet-900', punto: 'bg-violet-500', borde: 'border-violet-400' },
  rojo: { nombre: 'rojo', fondo: 'bg-red-100 text-red-900', punto: 'bg-red-500', borde: 'border-red-400' },
  otro: { nombre: 'especial', fondo: 'bg-stone-200 text-stone-900', punto: 'bg-stone-500', borde: 'border-stone-400' },
}

/** "-" es como la planilla marca "sin valor". */
export const limpio = (v) => (v && v !== '-' ? v : null)

export const textoReps = (v) => (v === '1' ? '1 rep' : /^\d+(\/\/\d+)?$/.test(v) ? `${v} reps` : v)

const comun = (valores) => (valores.every((v) => v === valores[0]) ? valores[0] : null)

/** Series del bloque en una semana; null si no tiene o si cambian entre ejercicios. */
export function seriesDelBloque(bloque, s) {
  const valores = bloque.ejercicios.map((e) => e.semanas[s]?.series).filter(Boolean)
  return valores.length ? comun(valores) : null
}

/** Color que comparten los ejercicios que tienen series en esa semana. */
export function colorDelBloque(bloque, s) {
  const conSeries = bloque.ejercicios.filter((e) => e.semanas[s]?.series)
  return conSeries.length ? comun(conSeries.map((e) => e.semanas[s].color ?? null)) : null
}

/** Primera semana cargada sin fecha de entrenado; si todas tienen, la última cargada. */
export function semanaActual(meso, indiceDia) {
  const cargadas = [0, 1, 2, 3].filter((s) => meso.semanasCargadas[indiceDia][s])
  return cargadas.find((s) => !meso.dias[indiceDia].fechasEntrenado[s]) ?? cargadas.at(-1) ?? 0
}

/** Hay algo para mostrar en esa semana, aunque sean solo las series. */
export const semanaConDatos = (dia, s) => dia.bloques.some((b) => b.ejercicios.some((e) => {
  const dato = e.semanas[s]
  return !!(dato?.series || limpio(dato?.repeticiones) || limpio(dato?.peso))
}))

export function tituloDia(dia) {
  if (!dia.titulo) return null
  const t = dia.titulo.toLocaleLowerCase('es-AR')
  return t[0].toLocaleUpperCase('es-AR') + t.slice(1)
}

export const cantidadEjercicios = (bloques) => bloques.reduce((n, b) => n + b.ejercicios.length, 0)
