import { useMemo, useState } from 'react'
import './App.css'
import {
  fetchRouteInfo,
  runBatch,
  runQuery,
  type ODataResult,
  type RouteInfo,
} from './odata/client'
import { buildUrl, type ODataQuery } from './odata/queryBuilder'
import { RouteInspector } from './components/RouteInspector'
import { ResultTable } from './components/ResultTable'

const ENTITY_SETS = ['Products', 'Categories', 'Customers', 'Orders', 'OrderLines']

interface Preset {
  label: string
  concept: string
  entitySet: string
  query: ODataQuery
}

const PRESETS: Preset[] = [
  {
    label: 'Filtro + ordenação + count',
    concept: '$filter, $orderby, $top, $count',
    entitySet: 'Products',
    query: { filter: "Price gt 100 and contains(Name,'Widget')", orderby: 'Price desc', top: 10, count: true, select: ['Name', 'Price', 'Stock'] },
  },
  {
    label: 'Filtro por navegação + enum',
    concept: '$filter em propriedade de navegação e enum',
    entitySet: 'Orders',
    query: { filter: "Status eq 'Shipped' and Customer/Country eq 'BR'", expand: 'Customer($select=Name,Country)', top: 10 },
  },
  {
    label: 'Expand aninhado',
    concept: '$expand com $expand e $select internos',
    entitySet: 'Orders',
    query: { expand: 'Lines($expand=Product($select=Name,Price)),Customer($select=Name)', top: 5 },
  },
  {
    label: 'Projeção + $compute',
    concept: '$compute cria coluna calculada',
    entitySet: 'Products',
    query: { compute: 'Price mul Stock as InventoryValue', select: ['Name', 'Price', 'Stock', 'InventoryValue'], orderby: 'InventoryValue desc', top: 10 },
  },
  {
    label: 'Paginação server-driven',
    concept: '@odata.nextLink (PageSize=50) — clique "Próxima página"',
    entitySet: 'Products',
    query: { count: true, select: ['Name', 'Price'] },
  },
  {
    label: '$search (texto livre)',
    concept: '$search com ISearchBinder customizado',
    entitySet: 'Products',
    query: { search: '"Ultra" OR "Pro"', top: 10, select: ['Name', 'Sku'] },
  },
  {
    label: 'Agregação $apply',
    concept: '$apply groupby + aggregate',
    entitySet: 'Products',
    query: { apply: 'groupby((CategoryId),aggregate(Price with average as avgPrice, Id with countdistinct as total))' },
  },
]

type Mode = 'query' | 'functions' | 'batch'

function App() {
  const [mode, setMode] = useState<Mode>('query')
  const [entitySet, setEntitySet] = useState('Products')
  const [query, setQuery] = useState<ODataQuery>(PRESETS[0].query)

  const [result, setResult] = useState<ODataResult<Record<string, unknown>> | null>(null)
  const [routeInfo, setRouteInfo] = useState<RouteInfo | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  const currentUrl = useMemo(() => buildUrl(entitySet, query), [entitySet, query])

  const apply = async () => {
    setLoading(true)
    setError(null)
    try {
      const [r, info] = await Promise.all([
        runQuery<Record<string, unknown>>(entitySet, query),
        fetchRouteInfo(entitySet, query).catch(() => null),
      ])
      setResult(r)
      setRouteInfo(info)
    } catch (e) {
      const err = e as { message?: string }
      setError(err.message ?? 'Erro')
      setResult(null)
      const info = await fetchRouteInfo(entitySet, query).catch(() => null)
      setRouteInfo(info)
    } finally {
      setLoading(false)
    }
  }

  const loadPreset = (p: Preset) => {
    setMode('query')
    setEntitySet(p.entitySet)
    setQuery(p.query)
    setResult(null)
    setRouteInfo(null)
    setError(null)
  }

  const upd = (patch: Partial<ODataQuery>) => setQuery((q) => ({ ...q, ...patch }))

  return (
    <div className="layout">
      <aside className="sidebar">
        <h1>OData Playground</h1>
        <p className="sub">.NET 10 · EF Core · SQLite · React</p>

        <nav className="tabs">
          <button className={mode === 'query' ? 'on' : ''} onClick={() => setMode('query')}>Query options</button>
          <button className={mode === 'functions' ? 'on' : ''} onClick={() => setMode('functions')}>Functions / Actions</button>
          <button className={mode === 'batch' ? 'on' : ''} onClick={() => setMode('batch')}>$batch</button>
        </nav>

        <h2>Exemplos</h2>
        <ul className="presets">
          {PRESETS.map((p) => (
            <li key={p.label}>
              <button onClick={() => loadPreset(p)}>
                <strong>{p.label}</strong>
                <span>{p.concept}</span>
              </button>
            </li>
          ))}
        </ul>
        <a className="metalink" href="/odata/$metadata" target="_blank" rel="noreferrer">Ver $metadata (CSDL)</a>
        <a className="metalink" href="/$odata" target="_blank" rel="noreferrer">Ver mapa de rotas ($odata)</a>
      </aside>

      <main className="content">
        {mode === 'query' && (
          <>
            <section className="controls">
              <div className="row">
                <label>Entity set
                  <select value={entitySet} onChange={(e) => setEntitySet(e.target.value)}>
                    {ENTITY_SETS.map((s) => <option key={s}>{s}</option>)}
                  </select>
                </label>
                <label className="grow">$filter
                  <input value={query.filter ?? ''} onChange={(e) => upd({ filter: e.target.value })} placeholder="Price gt 100" />
                </label>
              </div>
              <div className="row">
                <label className="grow">$select
                  <input value={query.select?.join(',') ?? ''} onChange={(e) => upd({ select: e.target.value ? e.target.value.split(',').map((s) => s.trim()) : undefined })} placeholder="Name,Price" />
                </label>
                <label className="grow">$expand
                  <input value={query.expand ?? ''} onChange={(e) => upd({ expand: e.target.value })} placeholder="Category" />
                </label>
              </div>
              <div className="row">
                <label className="grow">$orderby
                  <input value={query.orderby ?? ''} onChange={(e) => upd({ orderby: e.target.value })} placeholder="Price desc" />
                </label>
                <label className="grow">$compute
                  <input value={query.compute ?? ''} onChange={(e) => upd({ compute: e.target.value })} placeholder="Price mul Stock as InventoryValue" />
                </label>
              </div>
              <div className="row">
                <label className="grow">$search
                  <input value={query.search ?? ''} onChange={(e) => upd({ search: e.target.value })} placeholder='"Ultra"' />
                </label>
                <label className="grow">$apply
                  <input value={query.apply ?? ''} onChange={(e) => upd({ apply: e.target.value })} placeholder="groupby(...)" />
                </label>
              </div>
              <div className="row small">
                <label>$top <input type="number" value={query.top ?? ''} onChange={(e) => upd({ top: e.target.value ? +e.target.value : undefined })} /></label>
                <label>$skip <input type="number" value={query.skip ?? ''} onChange={(e) => upd({ skip: e.target.value ? +e.target.value : undefined })} /></label>
                <label className="chk"><input type="checkbox" checked={!!query.count} onChange={(e) => upd({ count: e.target.checked })} /> $count</label>
                <button className="apply" onClick={apply} disabled={loading}>{loading ? 'Executando…' : '▶ Aplicar filtro'}</button>
                {result?.nextLink && (
                  <button className="next-btn" onClick={() => upd({ skip: (query.skip ?? 0) + (query.top ?? 50) })}>Próxima página →</button>
                )}
              </div>
            </section>

            <RouteInspector url={currentUrl} result={result} routeInfo={routeInfo} error={error} />
            {result && <ResultTable rows={result.value} />}
          </>
        )}

        {mode === 'functions' && <FunctionsPanel />}
        {mode === 'batch' && <BatchPanel />}
      </main>
    </div>
  )
}

function FunctionsPanel() {
  const [out, setOut] = useState<{ url: string; method: string; body: string }>({ url: '', method: '', body: '' })
  const call = async (method: string, url: string, body?: unknown) => {
    const res = await fetch(url, {
      method,
      headers: body ? { 'Content-Type': 'application/json' } : {},
      body: body ? JSON.stringify(body) : undefined,
    })
    const text = await res.text()
    setOut({ url, method, body: text })
  }

  const ops = [
    { label: 'Bound function (entidade)', url: '/odata/Products(1)/CalculateDiscount(percentage=10)', method: 'GET' as const },
    { label: 'Bound function (coleção)', url: '/odata/Products/MostExpensive()?$select=Name,Price', method: 'GET' as const },
    { label: 'Bound function com param opcional', url: "/odata/Products/Search(query='widget',maxResults=5)?$select=Name", method: 'GET' as const },
    { label: 'Unbound function', url: '/odata/GetTotalRevenue(year=2024)', method: 'GET' as const },
    { label: 'Bound action (POST)', url: '/odata/Customers(1)/UpgradeTier', method: 'POST' as const, body: { newTier: 'Gold' } },
    { label: 'Unbound action (POST)', url: '/odata/ReseedDatabase', method: 'POST' as const },
  ]

  return (
    <div>
      <h2>Functions &amp; Actions</h2>
      <p className="muted">Operações OData além do CRUD: funções (GET, sem efeito colateral) e actions (POST, com efeito).</p>
      <ul className="ops">
        {ops.map((o) => (
          <li key={o.label}>
            <div>
              <strong>{o.label}</strong>
              <code>{o.method} {o.url}</code>
            </div>
            <button onClick={() => call(o.method, o.url, 'body' in o ? o.body : undefined)}>Executar</button>
          </li>
        ))}
      </ul>
      {out.url && (
        <div className="inspector">
          <code className="url"><span className="u-key">{out.method}</span> <span className="u-val">{out.url}</span></code>
          <pre>{tryFormat(out.body)}</pre>
        </div>
      )}
    </div>
  )
}

function BatchPanel() {
  const [requests, setRequests] = useState<string[]>([
    '/odata/Products?$top=2&$select=Name,Price',
    '/odata/Categories?$count=true',
    "/odata/Customers?$top=1&$filter=Tier eq 'Gold'",
  ])
  const [out, setOut] = useState('')

  const send = async () => setOut(await runBatch(requests))

  return (
    <div>
      <h2>$batch</h2>
      <p className="muted">Várias requisições GET num único POST para <code>/odata/$batch</code> (multipart/mixed).</p>
      <textarea value={requests.join('\n')} onChange={(e) => setRequests(e.target.value.split('\n').filter(Boolean))} rows={5} />
      <button className="apply" onClick={send}>▶ Enviar batch</button>
      {out && (
        <div className="inspector"><pre className="batch-out">{out}</pre></div>
      )}
    </div>
  )
}

function tryFormat(s: string) {
  try {
    return JSON.stringify(JSON.parse(s), null, 2)
  } catch {
    return s
  }
}

export default App
