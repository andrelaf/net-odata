# net-odata — Demo avançada de OData

Projeto de demonstração, **didático e completo**, de como usar **OData** em .NET. O front-end
mostra, ao aplicar cada filtro, **a URL OData exata que foi montada**, como o servidor a
interpretou e até o **SQL traduzido pelo EF Core** — fechando o ciclo `UI → OData → SQL`.

## Quando usar OData?

OData não é "sempre melhor" que uma REST API tradicional — ele resolve um problema específico:
**dar ao cliente o poder de consultar os dados (filtrar, ordenar, projetar, paginar, expandir
relacionamentos e agregar) sem precisar criar um endpoint novo para cada combinação.**

**✅ Bons casos de uso**
- **Telas com grids/relatórios ricos** (filtros dinâmicos, ordenação por coluna, paginação,
  busca) onde a combinação de parâmetros é grande demais para virar endpoints fixos.
- **Backends para BI / Excel / Power BI**, que consomem OData nativamente.
- **APIs de dados/consulta** sobre um modelo relacional, em que o cliente decide o *shape* do
  retorno (`$select`/`$expand`) e reduz over/under-fetching.
- **Padronização entre muitos recursos**: um contrato de query uniforme (`$filter`, `$orderby`,
  `$top`…) em todas as entidades, autodescrito pelo `$metadata`.
- **Microsoft stack** (Dynamics, Graph, Business Central) onde OData já é o padrão.

**❌ Quando evitar (prefira REST/GraphQL/endpoint dedicado)**
- **APIs públicas voltadas a parceiros** onde você quer um contrato rígido e previsível — expor
  `$filter` livre aumenta a superfície de ataque e dificulta versionamento.
- **Casos de uso simples / CRUD básico**: a complexidade do OData não se paga.
- **Lógica de negócio pesada por trás de cada leitura** (não é só "consultar uma tabela").
- **Agregações/relatórios muito específicos** que ficam mais claros como um endpoint próprio.
- **Frontend único e fortemente acoplado**: GraphQL pode encaixar melhor para *shaping* de dados.
- **Fontes não relacionais / sem `IQueryable`** — sem tradução para a fonte, você perde o
  principal ganho (a query roda como SQL no banco, não em memória).

> **Regra prática:** se você se vê criando endpoints como `GetProductsByCategoryAndPriceSorted…`
> repetidamente, OData provavelmente vale a pena. Se um `GET /products` simples já resolve, não.
>
> ⚠️ **Sempre limite a superfície** com `MaxTop`, `MaxExpansionDepth`, `AllowedQueryOptions` e
> `PageSize` (como feito neste projeto) — `$filter`/`$expand` irrestritos podem gerar queries
> caras. A validação que retorna `400` quando os limites são excedidos é parte essencial.

## Stack

| Camada    | Tecnologia |
|-----------|------------|
| Backend   | .NET 10 · ASP.NET Core · `Microsoft.AspNetCore.OData` 9 |
| ORM       | EF Core 10 |
| Banco     | **SQLite** (offline/portátil — criado e populado no 1º start) |
| Front     | React + TypeScript + Vite |

## Estrutura

```
net-odata/
├─ src/OData.Demo.Api/      # API OData (.NET 10)
│  ├─ Domain/               # Entidades (Category, Product, Customer, Order, OrderLine)
│  ├─ Data/                 # AppDbContext, DbSeeder, SqlCaptureInterceptor
│  ├─ Edm/                  # EdmModelBuilder (entity sets, functions, actions)
│  ├─ OData/                # StringSearchBinder ($search customizado)
│  └─ Controllers/          # 1 controller por entity set + Operations + Diagnostics
└─ web/odata-demo-web/      # Front React (playground OData)
```

## Como rodar

Pré-requisitos: **.NET 10 SDK** e **Node 20+**.

```bash
# 1) Backend (cria/seed o ecommerce.db automaticamente)
cd src/OData.Demo.Api
dotnet run                 # http://localhost:5259

# 2) Frontend (em outro terminal)
cd web/odata-demo-web
npm install
npm run dev                # http://localhost:5173  (proxy /odata e /api -> :5259)
```

Abra **http://localhost:5173**, clique nos exemplos da barra lateral ou monte sua própria query
e clique em **▶ Aplicar filtro** para ver a rota gerada, a decomposição e o SQL.

## Recursos OData demonstrados

| Conceito | Exemplo de URL |
|----------|----------------|
| `$filter` (operadores, funções, navegação, enum) | `/odata/Products?$filter=Price gt 100 and contains(Name,'Widget')` |
| `$select` (projeção) | `/odata/Products?$select=Name,Price` |
| `$expand` (aninhado) | `/odata/Orders?$expand=Lines($expand=Product($select=Name)),Customer` |
| `$orderby` | `/odata/Products?$orderby=Price desc` |
| `$top` / `$skip` / `$count` | `/odata/Products?$top=50&$skip=50&$count=true` |
| `$compute` (coluna calculada) | `/odata/Products?$compute=Price mul Stock as InventoryValue` |
| `$search` (binder customizado) | `/odata/Products?$search="Ultra" OR "Pro"` |
| `$apply` (agregação) | `/odata/Products?$apply=groupby((CategoryId),aggregate(Price with average as avgPrice))` |
| Paginação server-driven | `@odata.nextLink` (PageSize=50 em Products) |
| Bound function (entidade) | `/odata/Products(1)/CalculateDiscount(percentage=10)` |
| Bound function (coleção) | `/odata/Products/MostExpensive()` |
| Function com param opcional | `/odata/Products/Search(query='widget',maxResults=5)` |
| Unbound function | `/odata/GetTotalRevenue(year=2024)` |
| Bound action | `POST /odata/Customers(1)/UpgradeTier` body `{"newTier":"Gold"}` |
| Unbound action | `POST /odata/ReseedDatabase` |
| `$batch` | `POST /odata/$batch` (multipart/mixed) |
| Metadados | `/odata/$metadata` (CSDL) · service doc `/odata/` |
| Validação de query | `MaxTop=100`, `MaxExpansionDepth=3` → `400` quando excedido |
| Mapa de rotas (dev) | `/$odata` (UseODataRouteDebug) |

## Detalhes de arquitetura

- **Chave composta**: `OrderLine` usa `(OrderId, ProductId)` — configurada no EF e no EDM.
- **`X-OData-SQL`**: um `DbCommandInterceptor` (`SqlCaptureInterceptor`) captura o SQL gerado e
  um middleware o devolve nesse header de resposta, exibido no *Route Inspector*.
- **`$search`**: `StringSearchBinder` aplica `contains` em todas as propriedades string da entidade,
  suportando `AND`/`OR`/`NOT`.
- **Diagnóstico**: `GET /api/route-info?target=...&$filter=...` parseia a query com o
  `ODataUriParser` e devolve a decomposição (ou o erro de parse) sem executar a consulta.

### Nota sobre SQLite

O SQLite **não suporta o operador SQL `APPLY`**, exigido para paginar coleções aninhadas em
`$expand`. Por isso `Orders`/`Customers` não usam `PageSize` (a paginação server-driven é
demonstrada em `Products`). Comparações de `DateTimeOffset` também não são traduzidas, então
`GetTotalRevenue` filtra o ano em memória.

## Referências

### Documentação oficial

| Recurso | Link | O que cobre |
|---|---|---|
| ASP.NET Core OData (docs Microsoft) | https://learn.microsoft.com/odata/ | Guia oficial da lib usada (`Microsoft.AspNetCore.OData`): EDM, routing, `[EnableQuery]`, functions/actions, batch |
| Repositório + samples oficiais | https://github.com/OData/AspNetCoreOData | Exemplos prontos (alternate keys, dynamic model, batch, etc.) |
| Protocolo OData v4 (odata.org) | https://www.odata.org/documentation/ | Visão geral do protocolo e convenções |
| Especificação — URL Conventions | https://docs.oasis-open.org/odata/odata/v4.01/odata-v4.01-part2-url-conventions.html | Sintaxe completa de `$filter`, `$expand`, `$compute`, etc. |
| Especificação — Data Aggregation (`$apply`) | https://docs.oasis-open.org/odata/odata-data-aggregation-ext/v4.0/ | A extensão de agregação (`groupby`/`aggregate`) |
| OpenAPI a partir de OData | https://github.com/microsoft/OpenAPI.NET.OData | Gera documento OpenAPI/Swagger a partir do EDM/`$metadata` |

### Documentação autogerada pela própria API

O OData é autodescritivo — estes endpoints descrevem o serviço para qualquer cliente:

- `GET /odata/$metadata` — modelo completo em CSDL (entidades, propriedades, navegações, functions, actions)
- `GET /odata/` — service document (lista de entity sets)
- `GET /$odata` — mapa de todas as rotas (apenas em Development, via `UseODataRouteDebug`)
