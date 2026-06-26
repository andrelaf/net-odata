import { useState } from 'react'
import type { ODataResult, RouteInfo } from '../odata/client'

interface Props {
  url: string
  result?: ODataResult<unknown> | null
  routeInfo?: RouteInfo | null
  error?: string | null
}

export function RouteInspector({ url, result, routeInfo, error }: Props) {
  const [copied, setCopied] = useState(false)

  const copy = async () => {
    await navigator.clipboard.writeText(url)
    setCopied(true)
    setTimeout(() => setCopied(false), 1200)
  }

  return (
    <div className="inspector">
      <div className="inspector-head">
        <h3>🛣️ Rota OData montada</h3>
        <button onClick={copy}>{copied ? 'Copiado!' : 'Copiar URL'}</button>
      </div>

      <code className="url">{highlight(url)}</code>

      {routeInfo && (
        <div className="parsed">
          <span className={routeInfo.valid ? 'tag ok' : 'tag err'}>
            {routeInfo.valid ? 'Query válida' : 'Query inválida'}
          </span>
          {routeInfo.parseError && (
            <span className="parse-error">{routeInfo.parseError}</span>
          )}
          {routeInfo.parsed && (
            <table>
              <tbody>
                {Object.entries(routeInfo.parsed)
                  .filter(([, v]) => v)
                  .map(([k, v]) => (
                    <tr key={k}>
                      <td className="opt">${k}</td>
                      <td>{v}</td>
                    </tr>
                  ))}
              </tbody>
            </table>
          )}
        </div>
      )}

      {error && <div className="error-box">⚠️ {error}</div>}

      {result && (
        <div className="meta">
          <span>HTTP {result.status}</span>
          <span>{result.durationMs} ms</span>
          {result.count != null && <span>@odata.count: {result.count}</span>}
          <span>{result.value.length} itens</span>
          {result.nextLink && <span className="next">nextLink ↩</span>}
        </div>
      )}

      {result?.sql && (
        <details className="sql" open>
          <summary>SQL traduzido pelo EF Core</summary>
          <pre>{result.sql.replace(/ \\n /g, '\n').replace(/---/g, '\n---\n')}</pre>
        </details>
      )}
    </div>
  )
}

// Destaque simples por query option.
function highlight(url: string) {
  const [base, qs] = url.split('?')
  if (!qs) return <span className="u-base">{base}</span>
  const params = qs.split('&').map((p, i) => {
    const [k, ...rest] = p.split('=')
    return (
      <span key={i}>
        {i > 0 && <span className="u-amp">&</span>}
        <span className="u-key">{k}</span>
        <span className="u-eq">=</span>
        <span className="u-val">{decodeURIComponent(rest.join('='))}</span>
      </span>
    )
  })
  return (
    <>
      <span className="u-base">{base}</span>
      <span className="u-q">?</span>
      {params}
    </>
  )
}
