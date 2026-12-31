# Contexto para agentes — GAME HUB

Cómo obtiene un agente el contexto necesario sin releer el repositorio. El proceso está en `docs/workflow.md`; las reglas, en `AGENTS.md`.

## Carga incremental

| Nivel | Qué se carga | Cuándo |
|---|---|---|
| 0 — Base | `AGENTS.md`, `MEMORY.md`, `docs/agent-context/project-map.md` | Siempre, al inicio de sesión. |
| 1 — Tarea | Estado y bloque de la tarea: `tasks.md` de la spec activa, o el brief de la conversación (nivel A) | Al recibir una tarea. |
| 2 — Especificación | `spec.md`, `plan.md`; `context.md` solo en nivel C | Nivel B y C, o si la tarea depende de un requisito. |
| 3 — Área | Código y archivos concretos que el bloque identifica con búsqueda | Al implementar. Se leen solo las secciones necesarias. |
| 4 — Bajo demanda | Constitución, arquitectura, ADR, otras specs, informes de investigación | Solo si hay una dependencia real. Se indica qué se leyó y por qué. |

No se cargan todas las specs ni todo el código. Las specs de otras funcionalidades se consultan solo cuando una dependencia lo requiere (ver `docs/specs/README.md`).

## Contexto de un encargo

Un subagente recibe un encargo autocontenido con la plantilla de `subagent-brief.md`: objetivo, archivos que puede leer y modificar, restricciones, dependencias y criterio de finalización. No recibe el historial de la conversación ni documentos completos cuando basta un fragmento.

## Informes

Concisos (formatos en `subagent-brief.md`). Un informe no aprueba ni decide el siguiente paso general. El Orquestador verifica el informe antes de integrarlo en `docs/`.

## Investigación

Los informes viven en `docs/agent-context/research/AAAA-MM-DD-tema.md`. Cada afirmación incluye fuente oficial, URL, fecha de consulta, conclusión, limitaciones y grado de certeza. Antes de investigar, se busca un informe vigente; si existe, se reutiliza tras comprobar versiones y fecha. Solo se investiga ante una pregunta concreta.

## Contextos por área

No existen todavía. Se crean en `docs/agent-context/areas/` cuando un área tenga código suficiente para describirla con precisión. El contexto de SPEC-001 está en `docs/specs/001-fundacion-arquitectonica/context.md`.

## Reglas de mantenimiento

- Cada dato vive en una sola fuente; los demás documentos enlazan.
- No crear mapas ni contextos para código que no existe.
- Si un documento contradice `docs/workflow.md` o `AGENTS.md`, prevalecen estos y el documento se corrige.
- No se crean archivos de sesión persistentes. El estado duradero vive en la spec, el plan, `tasks.md` y `context.md`.
