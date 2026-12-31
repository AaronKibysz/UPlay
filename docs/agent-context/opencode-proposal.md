# Configuración de OpenCode — GAME HUB

**Estado: aplicada** por instrucción explícita del usuario (sesión 4, 2026-12-26). Archivos: `opencode.jsonc` y `.opencode/agents/*.md` (9 subagentes; `auditor` añadido después). Formato verificado en la documentación oficial de OpenCode V2 (agents, permissions, config). Los cambios de configuración se recargan al guardarse; no requirió reinicio según la documentación.

Pendiente: validar la carga real de la configuración en OpenCode y el comportamiento de cada permiso. Hasta entonces, la configuración está verificada solo a nivel de formato.

## 1. Agentes propuestos

| Agente | Modo | Permisos propuestos | Responsabilidad |
|---|---|---|---|
| `build` (principal) | Principal | Editar documentos no protegidos y código dentro del repositorio; ejecutar pruebas; sin Git que modifique; preguntar antes de acciones de §3.2 | Coordinación global, integración y documentación |
| `docs-researcher` | Subagente | Solo lectura del repositorio; escritura únicamente en `docs/agent-context/research/`; acceso web | Investigación con fuentes oficiales |
| `task-researcher` | Subagente | Solo lectura; sin escritura | Casos límite y dependencias para una spec |
| `spec-reviewer` | Subagente | Solo lectura | Revisión de specs y planes; no aprueba |
| `planner` | Subagente | Escritura solo en `plan.md` y `tasks.md` de la spec asignada | Plan técnico y tareas |
| `implementer` | Subagente | Escritura solo en archivos del encargo | Implementación de una tarea |
| `tester` | Subagente | Escritura solo en pruebas; ejecución de pruebas | Pruebas; no modifica código de producción |
| `code-reviewer` | Subagente | Solo lectura | Revisión de código |
| `documenter` | Subagente | Escritura solo en documentación no protegida | Manuales y documentación de contratos |
| `auditor` | Subagente | Solo lectura | Auditoría de seguridad, privacidad y cumplimiento |

## 2. Permisos base propuestos

- **Denegado:** `git push`, `git pull`, `git fetch` con integración, `git merge`, `git rebase`, `git reset`, `git clean`, `git revert`, `git stash` con modificaciones, `git checkout`/`switch` que cambien de rama, operaciones remotas.
- **Denegado:** lectura y escritura de `*.env`, claves, tokens y credenciales.
- **Denegado:** escritura en `AGENTS.md`, `opencode.jsonc`, `.opencode/**` y `docs/constitution.md`.
- **Pregunta:** instalación de paquetes no incluidos en un plan aprobado, escritura fuera de `UPlay/`, cambios de configuración global.
- **Permitido:** lectura del repositorio, `git status`, `git diff`, `git log`, `git show`, compilación y pruebas dentro del repositorio, búsqueda web para investigación.

## 3. Decisiones pendientes de aplicar

1. Confirmar si la configuración se aplica con la lista de agentes anterior o una versión reducida (recomendación: empezar solo con `build`, `docs-researcher` y `spec-reviewer`, y añadir el resto cuando se necesiten).
2. Confirmar si los permisos de §2 son aceptables.
3. Verificar en la documentación oficial de OpenCode el formato exacto de `opencode.jsonc` y de los perfiles de agentes antes de crearlos.

## 4. Skills

- `skills/spec-generator/` se crea en esta fase, sin configuración especial.
- No se incorporan skills externas sin justificación y autorización.
