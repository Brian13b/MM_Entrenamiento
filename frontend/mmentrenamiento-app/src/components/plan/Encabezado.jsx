function Lista({ titulo, items }) {
  if (!items.length) return null
  return (
    <div>
      <h3 className="font-semibold">{titulo}</h3>
      <ul className="list-disc pl-5">{items.map((t, i) => <li key={i}>{t}</li>)}</ul>
    </div>
  )
}

export default function Encabezado({ encabezado }) {
  const { objetivosGenerales, objetivosEspecificos, cargasMaximas } = encabezado
  if (!objetivosGenerales.length && !objetivosEspecificos.length && !cargasMaximas.length) return null

  return (
    <details className="rounded-2xl border border-gray-200 p-3 text-sm">
      <summary className="cursor-pointer font-semibold">Objetivos y cargas máximas</summary>
      <div className="mt-3 grid gap-3">
        <Lista titulo="Objetivos generales" items={objetivosGenerales} />
        <Lista titulo="Objetivos específicos" items={objetivosEspecificos} />
        <Lista titulo="Test de cargas máximas" items={cargasMaximas.map((c) => `${c.ejercicio}: ${c.peso} × ${c.repeticiones}`)} />
      </div>
    </details>
  )
}
