# Contexto para agentes — GAME HUB

Define cómo un agente obtiene el contexto necesario para una tarea sin releer el repositorio completo. El proceso de desarrollo está en `docs/workflow.md`; las reglas operativas, en `AGENTS.md`.

## Principio

Contexto mínimo → contexto de tarea → contexto de área → contexto adicional bajo demanda.

## Niveles

### Nivel 0 — Base (siempre)
- `AGENTS.md`
- `MEMORY.md`

### Nivel 1 — Mapa
- `docs/agent-context/project-map.md`: índice de documentos y áreas. Sin contenido duplicado.

### Nivel 2 — Tarea
Según el nivel de trabajo (`docs/workflow.md`, sección 2):

- **Nivel A:** brief de la tarea en la conversación y los archivos que identifique el agente.
- **Nivel B:** `spec.md`, `plan.md` y `tasks.md` de la especificación.
- **Nivel C:** lo anterior más `context.md` de la especificación.

`context.md` apunta a las fuentes de verdad y no copia la spec.

### Nivel 3 — Área
Contextos por área en `docs/agent-context/areas/`. **No existen todavía.** Se crearán cuando un área tenga código o documentación suficiente para describirla con precisión. El código actual de SPEC-001 se enmarca en `docs/specs/001-fundacion-arquitectonica/context.md`.

### Nivel 4 — Bajo demanda
Arquitectura, constitución, ADR, otras specs, código de otros módulos, pruebas, configuración y contratos.

Ampliar solo cuando:
- La tarea depende de una decisión arquitectónica.
- Hay dependencia entre módulos.
- Puede cambiar comportamiento compartido.
- Afecta a seguridad, persistencia, migraciones, descargas, procesos de Windows, privacidad o credenciales.
- Hay una inconsistencia que impide decidir.

Al ampliar, el informe indica qué se leyó y por qué.

## Orden de trabajo

1. Leer `AGENTS.md` y `MEMORY.md`.
2. Identificar la tarea y su nivel.
3. Consultar `project-map.md`.
4. Leer los artefactos de la tarea.
5. Localizar archivos con búsqueda antes de leer archivos completos.
6. Leer solo lo pertinente.
7. Presentar un resumen breve: alcance, estado, archivos previstos, riesgos y siguiente paso.
8. Implementar, verificar y reportar (solo si la spec y el plan están aprobados).

## Documentos de continuidad

| Documento | Cuándo se usa | Dónde vive |
|---|---|---|
| Brief de tarea | Nivel A | Conversación |
| Brief de sesión | Cierre, interrupción o delegación | Conversación; si la spec tiene `context.md`, se refleja allí |
| `context.md` | Nivel C o trabajo en varias sesiones | `docs/specs/NNN-slug/context.md` |

No se crean archivos de sesión persistentes. El estado duradero vive en la spec, el plan, `tasks.md` y `context.md`.

## Delegación

Usar `docs/agent-context/subagent-brief.md` para cada encargo. Un subagente no recibe instrucciones genéricas como «revisa el proyecto».

## Investigación

Los informes de investigación viven en `docs/agent-context/research/`, con nombre `AAAA-MM-DD-tema.md`. Cada afirmación incluye fuente, URL, fecha de consulta, conclusión, limitaciones y grado de certeza.

Investigar solo cuando el usuario lo haya autorizado (`docs/workflow.md`, sección 1 y decisión D-011).

## Reglas de mantenimiento

- Cada dato vive en una sola fuente. Los demás documentos enlazan.
- No crear áreas, mapas ni contextos para código que no existe.
- Si un documento contradice `docs/workflow.md` o `AGENTS.md`, prevalecen estos y el documento se corrige.
