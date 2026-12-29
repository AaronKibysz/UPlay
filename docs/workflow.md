# Workflow de desarrollo — GAME HUB

Única fuente de verdad del proceso de desarrollo. `AGENTS.md`, la skill `spec-generator` y los índices deben remitir aquí y no redefinir el flujo.

## 1. Proceso

```
Discovery → Especificación → Revisión → Aprobación de la spec → Plan técnico
→ Revisión → Aprobación del plan → Tareas → Implementación → Pruebas
→ Revisión de código → Verificación → Cierre
```

No se salta ninguna etapa ni se avanza automáticamente sin el paso de aprobación correspondiente.

| Etapa | Entrada | Salida | Responsable |
|---|---|---|---|
| Discovery | Necesidad o cambio | Notas de contexto, preguntas abiertas | Agente principal y usuario |
| Especificación | Discovery aprobado | `docs/specs/NNN-slug/spec.md` | Agente principal (skill `spec-generator`) |
| Revisión de spec | Spec en borrador | Hallazgos y veredicto | Subagente `spec-reviewer` |
| Aprobación de spec | Spec revisada | Spec **Aprobada** | **Usuario** |
| Plan técnico | Spec aprobada | `docs/specs/NNN-slug/plan.md` | Agente `planner` bajo supervisión del agente principal |
| Revisión de plan | Plan completo | Hallazgos y veredicto | Subagente `spec-reviewer` |
| Aprobación de plan | Plan revisado | Plan **Plan aprobado** | **Usuario** |
| Tareas | Plan aprobado | `docs/specs/NNN-slug/tasks.md` | Agente principal |
| Implementación | Tareas definidas | Código y pruebas | Agentes `implementer` |
| Pruebas | Implementación completa | Resultados | Subagente `tester` |
| Revisión de código | Pruebas ejecutadas | Hallazgos | Subagente `code-reviewer` (solo lectura) |
| Verificación | Revisión aceptada | Criterios verificados | Agente principal, con confirmación del usuario |
| Cierre | Verificación aceptada | Estado **Cerrada** | Agente principal |

## 2. Niveles de trabajo

Determinar el nivel antes de empezar. Ante la duda, usar el superior.

| Nivel | Criterio | Documentación mínima |
|---|---|---|
| **A — Cambio pequeño** | Afecta a un único componente o función. No cambia comportamiento aprobado, modelo de datos, persistencia, descargas, integraciones ni privacidad. | Brief breve en la conversación. |
| **B — Funcionalidad intermedia** | Añade o modifica un flujo dentro de un área existente, sin tocar áreas de nivel C. | Spec (puede omitir secciones no aplicables) y plan breve. |
| **C — Funcionalidad compleja** | Afecta a persistencia, migraciones, integraciones de plataformas, descargas, seguimiento de procesos, partidas guardadas, privacidad, seguridad, arquitectura o varias áreas. | Spec formal, plan detallado, `tasks.md` y `context.md`. |

Si una tarea de nivel A revela impacto de nivel B o C, se detiene, se explica y se propone elevar el nivel. Un cambio de nivel requiere aprobación del usuario.

## 3. Estados de una especificación

| Estado | Significado | Quién lo asigna |
|---|---|---|
| Borrador | En redacción. No revisada. | Agente |
| En revisión | Enviada al usuario. Sin aprobación. | Agente |
| Aprobada | Comportamiento aceptado por el usuario. Se puede planificar. | Usuario confirma; agente registra |
| Plan en revisión | Plan técnico enviado para revisión. | Agente |
| Plan aprobado | Plan aceptado por el usuario. Puede generar tareas. | Usuario confirma; agente registra |
| En implementación | Tareas en curso. | Agente |
| En testing | Implementación completa, pruebas en curso. | Agente |
| En revisión de código | Revisión técnica en curso. | Agente |
| Verificada | Criterios de aceptación cumplidos con evidencia. Pendiente de cierre. | Agente, con confirmación del usuario |
| Cerrada | Completada y registrada. | Agente |
| Rechazada | No se implementará. Motivo registrado. | Usuario |
| Obsoleta | Reemplazada por otra especificación. Referencia registrada. | Usuario |

### Transiciones permitidas

```
Borrador → En revisión → Aprobada → Plan en revisión → Plan aprobado
→ En implementación → En testing → En revisión de código → Verificada → Cerrada

En revisión → Borrador                       (el usuario pide cambios)
Plan en revisión → Aprobada                  (el plan exige cambios de alcance o comportamiento)
Plan aprobado → Plan en revisión             (el plan debe modificarse)
En testing / En revisión de código → En implementación   (fallos detectados)
Cualquiera → Rechazada                       (decisión del usuario)
Aprobada / Cerrada → Obsoleta                (reemplazo por nueva especificación)
```

Un cambio de comportamiento sobre una especificación Aprobada o posterior exige volver a Borrador. Nunca se edita en silencio.

Prohibido: pasar a Aprobada sin revisión y aprobación explícita; pasar a En implementación sin Plan aprobado; pasar a Verificada sin evidencia de pruebas.

## 4. Identificadores

- Especificaciones: `SPEC-NNN-slug`. Carpeta: `docs/specs/NNN-slug/` con `spec.md`, `plan.md`, `tasks.md` y, en nivel C, `context.md`.
- Decisiones: `ADR-NNN-slug` en `docs/decisions/`.
- Tareas: `T-NNN` dentro del `tasks.md` de cada especificación.
- Preguntas y decisiones pendientes: `P-NNN` en `docs/decisions/README.md`.

## 5. Revisión y veredictos

El revisor no modifica la spec ni el plan, y no los aprueba.

Veredictos:

| Veredicto | Estado resultante |
|---|---|
| Aprobada | En revisión, a la espera del usuario |
| Aprobada con observaciones menores | En revisión, con observaciones listadas |
| Requiere correcciones | Borrador |
| Bloqueada por decisiones pendientes | Bloqueada (ver `MEMORY.md`) |

Cada hallazgo indica: ubicación, texto original, problema (ambigüedad, contradicción, caso límite, exceso de alcance, criterio no verificable o conflicto con la constitución), propuesta y justificación. Se agrupan en cuatro bloques: ambigüedades, contradicciones, casos límite no cubiertos y conflictos con la constitución.

## 6. Pruebas y verificación

Después de implementar una tarea o conjunto coherente de tareas:

1. Ejecutar las pruebas automatizadas.
2. Lanzar `tester`.
3. Lanzar `code-reviewer`.
4. Analizar resultados y corregir.
5. Repetir la verificación cuando corresponda.

No se marca una tarea como terminada si sus verificaciones obligatorias han fallado. Cada criterio de aceptación queda cubierto por una prueba o por una verificación manual documentada. Las pruebas de integridad de datos, migraciones, descargas, recuperación, procesos de Windows, privacidad y seguridad tienen prioridad.

No se afirma que una prueba pasó si no se ejecutó.

## 7. Cuándo actualizar MEMORY.md

Solo cuando ocurra alguno de estos hechos:

- Se toma o cambia una decisión arquitectónica o técnica.
- Se aprueba o cambia una tecnología o versión de paquete.
- Cambia una restricción global.
- Cambia la fase del proyecto.
- Se completa un hito.
- Se establece o cambia un workflow.
- Se identifica un bloqueo que afecta al proyecto completo.
- Cambia el próximo paso principal.

No actualizar por cada tarea menor ni por cada sesión.

## 8. Informe de cierre

Toda tarea termina con:

- Qué se hizo.
- Archivos creados y modificados.
- Pruebas ejecutadas y resultado.
- Pruebas no ejecutadas y motivo.
- Riesgos o limitaciones pendientes.
- Estado final de la spec, el plan o la tarea.
- Próximo paso.

## 9. Operaciones Git

El agente no ejecuta operaciones que modifiquen el repositorio. Puede usar `status`, `diff`, `log` y `show`. Al cerrar una tarea presenta los cambios y el usuario decide cualquier operación Git.
