# Plantilla de encargo a subagentes — GAME HUB

Usar esta plantilla para cada delegación. Un encargo sin todos los campos no se lanza.

```
Agente: [docs-researcher | task-researcher | spec-reviewer | planner | implementer | tester | code-reviewer | documenter]

Objetivo: [una frase concreta]
Nivel de trabajo: [A | B | C]
Responsabilidad: [qué decide y qué no decide]

Archivos que puede leer:
- [ruta]

Archivos que puede modificar:
- [ruta] (o «ninguno» para agentes de solo lectura)

Contexto necesario:
- [referencias a spec, plan, tasks, context o informes concretos]

Restricciones:
- No modificar archivos protegidos (AGENTS.md, opencode.jsonc, .opencode/**, docs/constitution.md).
- No modificar MEMORY.md ni decisiones aprobadas salvo que sea parte explícita del encargo.
- No ejecutar operaciones Git que modifiquen el repositorio.
- No incluir datos del usuario, credenciales ni datos del proyecto en búsquedas web o URLs.
- [restricciones específicas]

Dependencias conocidas:
- [...]

Pruebas o verificaciones a ejecutar:
- [comando o revisión concreta; «no aplica» si es documental]

Criterio de finalización:
- [condición verificable]

Formato de entrega (una sola vez):
- Qué se investigó o revisó, con fuentes y fechas si aplica.
- Qué se modificó, con rutas.
- Decisiones tomadas dentro del encargo.
- Pruebas ejecutadas y resultado.
- Problemas, bloqueos y dependencias detectadas.
- No proponer el siguiente paso general.
```
