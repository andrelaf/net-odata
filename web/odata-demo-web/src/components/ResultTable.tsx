interface Props {
  rows: Record<string, unknown>[]
}

// Tabela com colunas dinâmicas (achata objetos/arrays de $expand para exibição).
export function ResultTable({ rows }: Props) {
  if (!rows.length) return <p className="muted">Nenhum resultado.</p>

  const columns = Array.from(
    rows.reduce((set, r) => {
      Object.keys(r).forEach((k) => !k.startsWith('@') && set.add(k))
      return set
    }, new Set<string>()),
  )

  return (
    <div className="table-wrap">
      <table className="data">
        <thead>
          <tr>
            {columns.map((c) => (
              <th key={c}>{c}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((r, i) => (
            <tr key={i}>
              {columns.map((c) => (
                <td key={c}>{render(r[c])}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function render(v: unknown): string {
  if (v == null) return '—'
  if (Array.isArray(v)) return `[${v.length} itens]`
  if (typeof v === 'object') {
    const o = v as Record<string, unknown>
    return o.Name?.toString() ?? JSON.stringify(v).slice(0, 60)
  }
  return String(v)
}
