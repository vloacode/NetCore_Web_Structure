# Índice de requerimientos y trazabilidad

<!-- IA: índice, no detalle. El detalle de cada FR está en su módulo. Este archivo responde:
"¿qué página y qué test cubren cada requerimiento?" y "¿qué falta?". Lo actualiza docs-sync tras cada cambio. -->

## Convenciones
- Requerimiento funcional: `FR-<MOD>-001`, donde `<MOD>` es un código de 3 o 4 letras del módulo (ej. `FR-INV-001`).
- Estado: `Pendiente`, `En curso`, `Implementado`, `Probado`.
- Página con su ruta: `/{{Entities}}/Create`.
- Test con el nombre de la clase y el método: `{{Entities}}PagesTests.Create_WithDuplicateCode_ShowsConflict`.

## Trazabilidad

| FR | Descripción corta | BR | Módulo | Página(s) | Permiso | Test(s) | Estado |
|---|---|---|---|---|---|---|---|
| FR-{{MOD}}-001 | {{Crear ...}} | BR-001 | {{Modulo}} | `/{{Entities}}/Create` | `{{entities}}.write` | `{{Clase.Metodo}}` | {{Pendiente}} |

## Cobertura
| Módulo | FR totales | Implementados | Probados |
|---|---|---|---|
| {{Modulo}} | {{0}} | {{0}} | {{0}} |

## Requerimientos sin cubrir
<!-- IA: lista generada al revisar la tabla: FR sin página o sin test. -->
- {{Ninguno}}
