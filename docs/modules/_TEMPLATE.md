# Módulo: {{NombreModulo}}

<!-- IA: copiar como docs/modules/<modulo-en-minusculas>.md con el flujo new-module.
Es la FUENTE DE VERDAD de los requerimientos funcionales del módulo. Código (MOD) de 3-4 letras para los ids FR-MOD-xxx.
Lo mantienen new-module, new-entity, razor-page y docs-sync. Menos de 250 líneas; si crece, dividir el módulo. -->

| Campo | Valor |
|---|---|
| Código | `{{MOD}}` |
| Estado | {{Planificado / En curso / Terminado}} |
| Requerimientos de negocio | {{BR-001, BR-004}} |
| Dueño de negocio | {{Persona o área}} |

## Propósito y alcance
{{Qué resuelve este módulo, en 2 o 3 líneas.}}

**Incluye:** {{...}}
**No incluye:** {{...}}

## Requerimientos funcionales
| Id | Como… | Quiero… | Para… | Prioridad | Estado |
|---|---|---|---|---|---|
| FR-{{MOD}}-001 | {{rol}} | {{acción}} | {{beneficio}} | {{Must}} | {{Pendiente}} |

### FR-{{MOD}}-001 — {{Título}}
**Criterios de aceptación:**
- Dado {{contexto}}, cuando {{acción}}, entonces {{resultado}}.
- Dado {{contexto}}, cuando {{acción inválida}}, entonces {{error `{{Entity}}.Motivo`}}.

## Entidades
<!-- IA: el detalle de propiedades está en 05-domain-model.md; aquí solo cuáles pertenecen al módulo. -->
| Entidad | Rol en el módulo |
|---|---|
| {{Entity}} | {{Principal / catálogo / detalle}} |

## Reglas de negocio
| Id | Regla | Dónde se valida |
|---|---|---|
| RN-{{MOD}}-01 | {{El código es único entre registros activos}} | {{Service (BD) / Validator (forma) / índice único}} |

## Páginas
| Página | Qué hace | Permiso `[SEC]` | Formulario / datos | FR |
|---|---|---|---|---|
| `/{{Entities}}` | Listado paginado con búsqueda y filtros | `{{entities}}.read` | `{{Entity}}Filter` (GET) → `PagedResult<{{Entity}}Dto>` | FR-{{MOD}}-002 |
| `/{{Entities}}/Details/{id}` | Detalle | `{{entities}}.read` | `{{Entity}}Dto` | FR-{{MOD}}-002 |
| `/{{Entities}}/Create` | Crear | `{{entities}}.write` | `Create{{Entity}}Request` → redirige a Details | FR-{{MOD}}-001 |
| `/{{Entities}}/Edit/{id}` | Actualizar (con concurrencia) | `{{entities}}.write` | `Update{{Entity}}Request` → redirige a Details | FR-{{MOD}}-003 |
| `/{{Entities}}/Delete/{id}` | Eliminar (soft delete) con confirmación | `{{entities}}.delete` | — → redirige al listado | FR-{{MOD}}-004 |

## Filtros y orden del listado
| Parámetro | Tipo | Efecto |
|---|---|---|
| `Filter.Search` | texto | {{Busca en nombre y código}} |
| `Filter.SortBy` | `name` · `createdAt` | Orden (desempate por Id) |

## Errores
| Código | Tipo | Cuándo ocurre |
|---|---|---|
| `{{Entity}}.NotFound` | NotFound (404) | El id no existe o está eliminado |
| `{{Entity}}.CodeAlreadyExists` | Conflict (mensaje) | Ya existe otro registro activo con ese código |

## Eventos, notificaciones y jobs
{{"Ninguno" o lista con referencia a 08-integrations-events-jobs.md.}}

## Pruebas
| Escenario | Test | Estado |
|---|---|---|
| {{Crear duplicado muestra el conflicto}} | `{{Entities}}PagesTests.Create_WithDuplicateCode_ShowsConflict` | {{Pendiente}} |

## Notas y decisiones
- {{Decisiones propias del módulo; si contradicen un standard, enlazar el ADR.}}
