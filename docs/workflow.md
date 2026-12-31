# Workflow de desarrollo — GAME HUB

Única fuente de verdad del proceso. `AGENTS.md`, la skill `spec-generator` y los índices remiten aquí y no redefinen el flujo.

## 1. Roles

| Rol | Responsabilidad | Escribe |
|---|---|---|
| Orquestador (agente principal `build`) | Define el objetivo, decide el nivel, planifica, reparte bloques, integra, verifica y cierra | Specs, planes, tareas, `MEMORY.md`, `tasks.md` (con aprobación) |
| `researcher` | Responde preguntas técnicas concretas con fuentes oficiales | `docs/agent-context/research/` |
| `implementer` | Implementa un bloque con sus pruebas | `src/**`, `tests/**` (archivos del encargo) |
| `quality-engineer` | Ejecuta pruebas, revisa según riesgo, revisa specs y planes | `tests/**` y registros de verificación; no aprueba |
| `documentation` | Mantiene documentación al cerrar etapas | `docs/**` no protegido |

El Usuario aprueba specs, planes, cambios de alcance, arquitectura, stack, requisitos y cambios de nivel (AGENTS §3). Ningún agente aprueba.

## 2. Niveles de trabajo

Determinar el nivel antes de empezar. Ante la duda, usar el superior. Un cambio de nivel requiere aprobación del usuario.

| Nivel | Criterio | Proceso | Documentación |
|---|---|---|---|
| **A — Simple** | Corrección localizada, ajuste de interfaz pequeño, cambio puntual o refactor acotado. No cambia comportamiento aprobado, datos, persistencia, descargas, integraciones ni privacidad. | El Orquestador define el cambio, lo implementa (directamente o con `implementer`), ejecuta las pruebas relevantes y cierra. | Ninguna por defecto; informe de cierre en la conversación. |
| **B — Intermedio** | Funcionalidad o servicio dentro de un módulo, cambios en varios archivos relacionados, componentes nuevos, integraciones internas. | Plan breve → implementación por bloques → validación proporcional → documentación si corresponde. | Spec (secciones aplicables) y plan breve. |
| **C — Complejo o crítico** | Arquitectura, persistencia y migraciones, plataformas externas, descargas, seguimiento de procesos, partidas guardadas, privacidad, seguridad, contratos entre módulos o varias áreas. | Análisis → investigación si hace falta → spec y plan detallados → aprobación → bloques → validación reforzada → documentación → cierre. | Spec formal, plan detallado, `tasks.md` y `context.md`. |

Si una tarea de nivel A revela impacto de nivel B o C, se detiene, se explica y se propone elevar el nivel.

## 3. Etapas

1. **Definición.** El Orquestador fija el objetivo, el nivel, el módulo afectado, el resultado esperado y los criterios de terminado.
2. **Investigación.** Solo si hay una necesidad real de información externa o validación técnica (`researcher`). No se investiga por costumbre. Un informe vigente se reutiliza tras comprobar versión y fecha.
3. **Planificación.** Plan proporcional: objetivo, archivos o módulos, dependencias, riesgos, criterios de aceptación y estrategia de pruebas. Nivel B: plan breve. Nivel C: plan detallado con aprobación previa de la spec.
4. **Implementación.** `implementer` desarrolla un bloque funcional completo. El Orquestador divide en bloques independientes solo cuando el paralelismo no genera conflictos (§5). Cada bloque tiene un resultado verificable.
5. **Validación.** `quality-engineer` según el riesgo (§4).
6. **Cierre.** `documentation` actualiza solo lo necesario. El Orquestador verifica implementación, pruebas, integración, documentación y estado antes de marcar la tarea como terminada. **Escribir código no basta para terminar una tarea.**

### 3.1 Aprobaciones por nivel

| Nivel | Aprobaciones del usuario | Qué se aprueba |
|---|---|---|
| **A** | Ninguna si está dentro del alcance autorizado y no cambia comportamiento, arquitectura ni riesgo. | — |
| **B** | **Una** antes de implementar. | Un documento único de alcance y plan breve: objetivo, alcance, comportamiento esperado, archivos o módulos, dependencias, riesgos, criterios de aceptación y estrategia de pruebas. |
| **C** | **Dos**: 1) requisitos (spec); 2) diseño técnico y plan. | Spec, luego plan con tareas. |

Reglas comunes:

- Tras la aprobación de nivel B, `implementer` desarrolla el bloque sin pedir otra aprobación del mismo plan.
- Si durante la implementación aparece un cambio importante de alcance, una decisión funcional nueva o un riesgo no contemplado, se detiene esa parte y se solicita autorización.
- Un cambio de comportamiento sobre una spec ya aprobada vuelve a Borrador (§7.1).
- Una aprobación nombra la acción y su objetivo (`AGENTS.md` §3.3).

**Pendiente de decisión del usuario.** La constitución §22 exige «especificación aprobada y plan técnico aprobado» antes de implementar. La aprobación única de nivel B cumple esa exigencia solo si el usuario la acepta como aprobación de ambos. Hasta que el usuario decida (aceptar esa interpretación o modificar §22, acción que solo puede hacer él), el orquestador presenta el documento de nivel B como «especificación breve y plan breve» en una sola aprobación.

## 4. Validación proporcional al riesgo

| Riesgo | Validación |
|---|---|
| Bajo (localizado, sin datos) | Pruebas del proyecto afectado; revisión del diff por el Orquestador. |
| Medio (varios archivos, contrato entre módulos) | Suite del proyecto afectado; `quality-engineer` revisa cumplimiento de la spec y el plan. |
| Alto (persistencia, migraciones, archivos, descargas, integraciones, privacidad, credenciales, procesos de Windows) | Suite completa; `quality-engineer` revisa seguridad, privacidad e integridad; verificación manual si el criterio la exige. |

Cada criterio de aceptación queda cubierto por una prueba o por una verificación manual registrada. No se afirma que una prueba pasó si no se ejecutó. Las pruebas que mueven o borran la carpeta de datos real requieren autorización explícita.

Hallazgos de `quality-engineer`: **crítico**, **importante**, **menor**, **mejora recomendada** u **observación**. Cada uno con archivo, ubicación, problema y corrección propuesta.

### 4.1 Revisión de specs y planes

El revisor no modifica la spec ni el plan, y no los aprueba. Agrupa los hallazgos en ambigüedades, contradicciones, casos límite no cubiertos y conflictos con la constitución. Cada hallazgo: ubicación, texto original, problema, propuesta y justificación. Distingue conflicto funcional de cuestión de implementación.

| Veredicto | Estado resultante |
|---|---|
| Aprobada | En revisión, a la espera del usuario |
| Aprobada con observaciones menores | En revisión, con observaciones listadas |
| Requiere correcciones | Borrador |
| Bloqueada por decisiones pendientes | Bloqueada (registrar en `docs/decisions/README.md`) |

## 5. Paralelismo

Reglas de delegación y paralelismo: `AGENTS.md` §5.1. Nunca dos `dotnet test` a la vez en el mismo repositorio.

## 6. Agrupación de tareas

Las tareas de una spec (`T-NNN`) se agrupan en bloques funcionales coherentes que pueden implementarse y verificarse juntos. Se mantiene el ID de cada tarea para la trazabilidad. Un bloque no mezcla dependencias incompatibles ni divide artificialmente lo que debe desarrollarse junto.

## 7. Estados

### 7.1 Especificación

| Estado | Significado | Quién lo asigna |
|---|---|---|
| Borrador | En redacción. No revisada. | Orquestador |
| En revisión | Enviada al usuario. Sin aprobación. | Orquestador |
| Aprobada | Comportamiento aceptado por el usuario. Se puede planificar. | Usuario confirma; Orquestador registra |
| Plan en revisión | Plan técnico enviado para revisión. | Orquestador |
| Plan aprobado | Plan aceptado por el usuario. Puede generar tareas. | Usuario confirma; Orquestador registra |
| En implementación | Bloques en curso. | Orquestador |
| En validación | Implementación completa; pruebas y revisión en curso. | Orquestador |
| Verificada | Criterios cumplidos con evidencia. Pendiente de cierre. | Orquestador, con confirmación del usuario |
| Cerrada | Completada y registrada. | Orquestador |
| Rechazada | No se implementará. Motivo registrado. | Usuario |
| Obsoleta | Reemplazada por otra spec. Referencia registrada. | Usuario |

Transiciones permitidas:

```
Borrador → En revisión → Aprobada → Plan en revisión → Plan aprobado
→ En implementación → En validación → Verificada → Cerrada

En revisión → Borrador                    (el usuario pide cambios)
Plan en revisión → Aprobada               (el plan exige cambios de alcance o comportamiento)
Plan aprobado → Plan en revisión          (el plan debe modificarse)
En validación → En implementación         (fallos detectados)
Cualquiera → Rechazada                    (decisión del usuario)
Aprobada / Cerrada → Obsoleta             (reemplazo por nueva spec)
```

En nivel B, el documento único de §3.1 pasa de En revisión a **Aprobada** y **Plan aprobado** con la misma aprobación. Un cambio de comportamiento sobre una spec Aprobada o posterior exige volver a Borrador. Nunca se edita en silencio. Prohibido pasar a Aprobada sin aprobación explícita, a En implementación sin plan aprobado, o a Verificada sin evidencia de pruebas.

### 7.2 Tarea y bloque

| Estado | Significado |
|---|---|
| Pendiente | Sin empezar. |
| En investigación | Esperando un informe de `researcher`. |
| Planificado | Plan y criterios definidos. |
| En implementación | `implementer` trabajando. |
| Implementado | Código y pruebas escritos; sin validar. |
| En validación | Pruebas y revisión en curso. |
| Verificado | Criterios cumplidos con evidencia registrada. |
| Bloqueado | Espera decisión o dependencia; motivo registrado. |

Un bloque se marca **Verificado** solo con evidencia de ejecución. Tener archivos creados o tareas marcadas no basta.

## 8. Identificadores

- Especificaciones: `SPEC-NNN-slug`. Carpeta `docs/specs/NNN-slug/` con `spec.md`, `plan.md`, `tasks.md` y, en nivel C, `context.md`.
- Decisiones: `ADR-NNN-slug` en `docs/decisions/` (solo decisiones de arquitectura o stack aprobadas).
- Tareas: `T-NNN` dentro del `tasks.md` de cada spec. Los bloques se nombran `B-NNN` en el mismo archivo.
- Preguntas y decisiones pendientes: `P-NNN` en `docs/decisions/README.md`.

## 9. Documentación

- Una sola fuente por dato. Los demás documentos enlazan.
- Las specs describen comportamiento; los detalles de implementación van en el plan.
- `MEMORY.md` se actualiza solo en los casos de §10. No es un historial.
- `docs/agent-context/` guarda mapas, plantillas e informes vigentes, no copias de specs.
- Documentación sin finalidad se elimina o se consolida, previa propuesta al usuario si el archivo es histórico.

## 10. Cuándo actualizar MEMORY.md

Solo cuando ocurra alguno de estos hechos: decisión técnica o arquitectónica nueva; cambio de tecnología o versión; cambio de restricción global; cambio de fase; hito completado; cambio de este workflow; bloqueo que afecta al proyecto entero; cambio del próximo paso principal. No se actualiza por tarea menor ni por sesión.

## 11. Informe de cierre

Conciso. Para nivel A basta con el resumen en la conversación.

- Qué se hizo y en qué bloque o tarea.
- Archivos creados y modificados.
- Pruebas ejecutadas y resultado; pruebas no ejecutadas y motivo.
- Riesgos o limitaciones pendientes.
- Estado final de la spec, el plan, el bloque o la tarea.
- Próximo paso.

## 12. Operaciones Git

Ningún agente ejecuta operaciones que modifiquen el repositorio. Pueden usarse `status`, `diff`, `log` y `show`. Al cerrar una tarea se presentan los cambios y el usuario decide cualquier operación Git. Prohibiciones completas en `AGENTS.md` §3.2.

## 13. Medición de productividad

Registro sencillo, en la sección de tarea de la spec o en `tasks.md`, sin datos inventados:

- Bloques verificados y funcionalidades verificadas.
- Tiempo por bloque (fechas de inicio y fin).
- Invocaciones de subagentes por bloque.
- Tokens consumidos solo si el entorno los expone de forma fiable; si no, se indica «no medido».
- Trabajo de documentación y coordinación (estimado en horas o en número de ediciones documentales).
- Errores detectados en validación, por severidad.

Métrica principal: **trabajo funcional verificado en relación con los recursos consumidos**.
