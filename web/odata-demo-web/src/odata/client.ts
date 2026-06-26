import { buildUrl, type ODataQuery } from './queryBuilder'

export interface ODataResult<T> {
  url: string
  status: number
  durationMs: number
  count?: number
  nextLink?: string
  value: T[]
  raw: unknown
  sql?: string
}

export async function runQuery<T = Record<string, unknown>>(
  entitySet: string,
  q: ODataQuery,
): Promise<ODataResult<T>> {
  const url = buildUrl(entitySet, q)
  const started = performance.now()
  const res = await fetch(url, { headers: { Accept: 'application/json' } })
  const durationMs = Math.round(performance.now() - started)
  const sql = res.headers.get('X-OData-SQL') ?? undefined
  const body = await res.json()

  if (!res.ok) {
    const message =
      body?.error?.message ?? body?.message ?? `HTTP ${res.status}`
    throw new ODataError(message, url, res.status, body, sql)
  }

  return {
    url,
    status: res.status,
    durationMs,
    count: body['@odata.count'],
    nextLink: body['@odata.nextLink'],
    value: body.value ?? (Array.isArray(body) ? body : [body]),
    raw: body,
    sql,
  }
}

export class ODataError extends Error {
  url: string
  status: number
  body: unknown
  sql?: string
  constructor(message: string, url: string, status: number, body: unknown, sql?: string) {
    super(message)
    this.url = url
    this.status = status
    this.body = body
    this.sql = sql
  }
}

export interface RouteInfo {
  target: string
  odataUrl: string
  queryOptions: Record<string, string>
  valid: boolean
  parseError: string | null
  parsed?: Record<string, string | null>
}

export async function fetchRouteInfo(
  entitySet: string,
  q: ODataQuery,
): Promise<RouteInfo> {
  const url = buildUrl(entitySet, q)
  const qs = url.split('?')[1] ?? ''
  const res = await fetch(`/api/route-info?target=${entitySet}&${qs}`)
  return res.json()
}

// Executa um conjunto de requisições num único $batch (multipart/mixed).
export async function runBatch(requests: string[]): Promise<string> {
  const boundary = 'batch_demo'
  const body =
    requests
      .map(
        (r) =>
          `--${boundary}\r\nContent-Type: application/http\r\nContent-Transfer-Encoding: binary\r\n\r\nGET ${r} HTTP/1.1\r\n\r\n`,
      )
      .join('') + `--${boundary}--\r\n`

  const res = await fetch('/odata/$batch', {
    method: 'POST',
    headers: { 'Content-Type': `multipart/mixed; boundary=${boundary}` },
    body,
  })
  return res.text()
}
