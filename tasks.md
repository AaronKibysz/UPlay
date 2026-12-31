# tasks.md — GAME HUB (seguimiento macro)

Seguimiento de hitos. El checklist técnico de cada especificación vive en su propio `tasks.md`, en `docs/specs/NNN-slug/`.

## Hitos

| ID | Hito | Estado |
|---|---|---|
| H0 | Base documental SDD y política de permisos | Creada y en uso; pendiente revisión final del usuario |
| H1 | Investigación técnica inicial (stack, SQLite/EF Core, MSIX, integraciones, descargas) | Informes preliminares creados. Pendiente: investigación de seguimiento de procesos y partidas guardadas |
| H2 | Especificaciones del MVP (001 a 015) | En curso: SPEC-001 aprobada y en implementación; SPEC-002 aprobada (2026-12-30, revisión Q-03 el 2026-12-31) y plan aprobado (2026-12-31), en implementación; SPEC-003 a SPEC-015 pendientes |
| H3 | Implementación por módulos | En curso: SPEC-001 T-001 a T-021 implementadas (núcleo sin interfaz y host WinUI 3, 2026-12-29) y correcciones de auditoría M-01 a M-08 aplicadas (2026-12-30); T-022/verificación manual pendiente. SPEC-002 T-001 a T-010 implementadas (2026-12-31) |
| H4 | Verificación del MVP y distribución MSIX | Pendiente |

## Tareas de la fase actual

| ID | Tarea | Estado |
|---|---|---|
| F-01 | Crear base documental (README, MEMORY, tasks, AGENTS, constitution, workflow, architecture, roadmap, product) | Hecha |
| F-02 | Crear índices de decisiones, specs y contexto de agentes | Hecha |
| F-03 | Crear skill `spec-generator` y sus plantillas | Hecha |
| F-04 | Configuración de OpenCode y de subagentes | Sustituida por la reestructuración 2026-12-31 (4 subagentes). Pendiente validar la carga en OpenCode |
| F-17 | Reestructuración de agentes y workflow (cinco roles, permisos por niveles, documentación lean) | Hecha (commit `f93ccda`). Correcciones de consistencia 2026-12-31 aplicadas; carga de configuración verificada con `opencode debug`; prueba de sesión real pendiente |
| F-05 | Investigación inicial: stack, SQLite/EF Core, MSIX | Informe creado (`2026-12-26-stack-dotnet-msix-sqlite.md`) |
| F-06 | Investigación inicial: integraciones y descargas | Informe creado (`2026-12-26-integraciones-descargas.md`). Epic y GOG pendientes de verificación |
| F-07 | Investigación de seguimiento de procesos y partidas guardadas | Pendiente |
| F-08 | Revisión por el usuario de toda la base documental | Pendiente |

| F-09 | Redactar `SPEC-001-fundacion-arquitectonica` | Hecha (spec aprobada el 2026-12-26, con revisión de RF-06 y CA-01 a CA-20) |
| F-10 | Revisión independiente de SPEC-001 (`spec-reviewer`) | Hecha (segunda revisión y correcciones; ver `MEMORY.md`) |
| F-11 | Aprobación de SPEC-001 por el usuario | Hecha (2026-12-26) |
| F-12 | Plan técnico de SPEC-001 | Hecho y aprobado (2026-12-26); `plan.md` y `tasks.md` |
| F-13 | Implementación de SPEC-001 | En curso: T-001 a T-021 implementadas (2026-12-29) y correcciones de auditoría M-01 a M-08 aplicadas (2026-12-30); build 0 errores/0 advertencias y 241 pruebas en verde (54 Application, 132 Infrastructure, 55 App). Host ejecutado y verificado parcialmente (H-01 a H-04, arranque/cierre, segunda instancia). Pendiente: T-022/C-06 (verificación manual y mediciones) y PQ-07, PQ-08, PQ-09 |
| F-14 | Redactar, revisar y aprobar SPEC-002 | Hecha: `docs/specs/002-base-de-datos/spec.md` revisada y aprobada por el usuario el 2026-12-30, con PQ-03 confirmada explícitamente; revisión Q-03 aprobada el 2026-12-31 |
| F-15 | Plan técnico y tareas de SPEC-002 | Hecho: `plan.md` y `tasks.md` redactados, revisados y aprobados por el usuario el 2026-12-31 (P-005, Q-03 y Q-04 incluidas) |
| F-16 | Implementación de SPEC-002 | En curso: T-001 a T-010 hechas (2026-12-31; 341 pruebas en verde); pendientes T-011 a T-037 según `docs/specs/002-base-de-datos/tasks.md`. `AppServices` usa un bootstrapper provisional hasta T-031 |

## Próximo hito

Continuar la implementación de SPEC-002 (Base de datos) desde T-011 (clasificador de apertura) según `docs/specs/002-base-de-datos/plan.md` y `tasks.md`. En paralelo cuando el usuario lo indique, cerrar T-022/C-06 de SPEC-001. Detalle en `docs/specs/002-base-de-datos/tasks.md` y `docs/specs/001-fundacion-arquitectonica/tasks.md`.
