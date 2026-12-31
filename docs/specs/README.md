# Especificaciones — GAME HUB

Cada funcionalidad tiene su propia carpeta `NNN-slug/` con `spec.md`, y después `plan.md`, `tasks.md` y, en nivel C, `context.md`. El proceso y los estados están en `docs/workflow.md`.

## Convenciones

- Identificador: `SPEC-NNN-slug` (p. ej. `SPEC-001-fundacion-arquitectonica`).
- Carpeta: `docs/specs/NNN-slug/`.
- Plantillas: `skills/spec-generator/spec-template.md` y `technical-plan-template.md`.
- Las especificaciones describen comportamiento, no implementación.

## Especificaciones previstas (MVP)

Lista derivada del prompt maestro (sección 13, paso 6), sin añadidos por decisión D5. Numeración provisional.

| ID | Carpeta | Contenido | Depende de | Estado |
|---|---|---|---|---|
| SPEC-001 | `001-fundacion-arquitectonica` | Arranque, ventana principal de navegación, configuración, registros locales, diagnósticos, instancia única y privacidad base | — | En implementación. Aprobada y plan aprobado (2026-12-26). T-001 a T-021 implementadas (2026-12-29) y correcciones de auditoría M-01 a M-08 aplicadas (2026-12-30); T-022/C-06 pendiente de verificación manual y de PQ-07, PQ-08 y PQ-09 |
| SPEC-002 | `002-base-de-datos` | Modelo de datos SQLite, migraciones, transacciones, índices, cifrado de credenciales | 001 | En implementación. Spec aprobada (2026-12-30, revisión Q-03 aprobada el 2026-12-31); plan aprobado (2026-12-31); T-001 a T-010 implementadas (2026-12-31); T-011 a T-037 pendientes |
| SPEC-003 | `003-biblioteca-universal` | Biblioteca, ediciones, copias, plataformas, instalaciones y estados personales | 002 | Pendiente |
| SPEC-004 | `004-importacion-deteccion` | Ubicaciones de escaneo y detección de bibliotecas locales | 003 | Pendiente |
| SPEC-005 | `005-identidad-deduplicacion` | Identidad de juegos, agrupación fiable y consultas al usuario | 003, 004 | Pendiente |
| SPEC-006 | `006-integraciones-plataformas` | Contrato común de plataformas, estados de capacidad, Steam, Epic y GOG (ver P-001) | 004, 005 | Pendiente |
| SPEC-007 | `007-lanzamiento-juegos` | Lanzamiento mediante mecanismos autorizados y clientes oficiales | 006 | Pendiente |
| SPEC-008 | `008-seguimiento-sesiones` | Supervisión de procesos y registro de sesiones | 007 | Pendiente |
| SPEC-009 | `009-descargas-instalaciones` | Motor de descargas, cola, verificación, instaladores | 003, 006 | Pendiente (depende de P-003) |
| SPEC-010 | `010-actualizaciones-reparacion` | Actualizaciones, reparación, desinstalación y mover instalaciones | 009 | Pendiente |
| SPEC-011 | `011-estadisticas-logros` | Estadísticas, progreso y logros, con procedencia | 008, 006 | Pendiente |
| SPEC-012 | `012-recomendaciones` | «Sugerencias para jugar» y aprendizaje local | 003, 011 | Pendiente (depende de P-004) |
| SPEC-013 | `013-partidas-guardadas` | Respaldos, restauración y límites de almacenamiento | 003, 008 | Pendiente |
| SPEC-014 | `014-integracion-windows` | Bandeja, inicio automático, cierre configurable y notificaciones | 001, 008, 009 | Pendiente |
| SPEC-015 | `015-distribucion-msix` | Empaquetado MSIX, firma y App Installer | Todas | Pendiente |

## Estados

Los estados vigentes son los de `docs/workflow.md`, sección 7.1. Cada spec registra su estado en la cabecera de `spec.md`.
