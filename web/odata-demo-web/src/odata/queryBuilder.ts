// Query builder OData minimalista e tipado.
// É a ÚNICA fonte da URL: o que aparece no Route Inspector é exatamente o que é enviado à API.

export interface ODataQuery {
  select?: string[]
  filter?: string
  expand?: string
  orderby?: string
  top?: number
  skip?: number
  count?: boolean
  compute?: string
  search?: string
  apply?: string
}

const ORDER = [
  'apply',
  'compute',
  'search',
  'filter',
  'select',
  'expand',
  'orderby',
  'count',
  'top',
  'skip',
] as const

export function buildQueryString(q: ODataQuery): string {
  const parts: string[] = []
  const push = (k: string, v: string | undefined | null) => {
    if (v !== undefined && v !== null && v !== '') parts.push(`$${k}=${v}`)
  }

  for (const key of ORDER) {
    switch (key) {
      case 'select':
        if (q.select?.length) push('select', q.select.join(','))
        break
      case 'count':
        if (q.count) push('count', 'true')
        break
      case 'top':
        if (q.top != null) push('top', String(q.top))
        break
      case 'skip':
        if (q.skip != null && q.skip > 0) push('skip', String(q.skip))
        break
      default:
        push(key, q[key] as string | undefined)
    }
  }
  return parts.join('&')
}

export function buildUrl(entitySet: string, q: ODataQuery): string {
  const qs = buildQueryString(q)
  return qs ? `/odata/${entitySet}?${qs}` : `/odata/${entitySet}`
}

// URL "legível" com os $ decodificados (para exibição). encodeURI mantém legível mas seguro.
export function displayUrl(entitySet: string, q: ODataQuery): string {
  return buildUrl(entitySet, q)
}
