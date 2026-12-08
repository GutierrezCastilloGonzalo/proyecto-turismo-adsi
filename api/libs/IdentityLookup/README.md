# IdentityLookup

Librería horizontal para consultar identidad fiscal/civil (DNI y RUC), con cache en PostgreSQL. **No referencia Setup ni módulos de Tourism Hub.**

## Contratos

| Superficie | Uso |
| :--- | :--- |
| `IIdentityLookup` | Puerto de la lib (`FindPersonByDniAsync` / `FindCompanyByRucAsync`) |
| `ISupplierIdentityLookup` | Puerto de Suppliers; el adaptador traduce excepciones al kernel Setup |
| Queries MediatR | Listados/cache internos; el negocio no debe usarlas |

## Proyectos

| Proyecto | Rol |
| :--- | :--- |
| `IdentityLookup.Domain` | Entidades de cache, ubigeo, excepciones propias |
| `IdentityLookup.Application` | `IIdentityLookup`, queries de cache |
| `IdentityLookup.Infrastructure` | EF, HttpClients, `NullUbigeoCatalog`, UoW propio |
| `IdentityLookup.Presentation` | `GET /api/identity-lookup/by-dni/{dni}`, `by-ruc/{ruc}` |

Esquema PostgreSQL: `identity_lookup`.
