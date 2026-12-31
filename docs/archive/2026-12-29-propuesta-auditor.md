# Propuesta de agente de auditoría — GAME HUB (histórico)

**Estado: histórico.** Propuesta de 2026-12-29 para el antiguo perfil `auditor`, sustituido por `quality-engineer` (`docs/workflow.md` §4). El perfil no está activo. Se conserva por las hipótesis de la sección 5, que siguen sin cerrar en la documentación vigente (ver `MEMORY.md`, riesgos). No usar como fuente de procedimiento.

## 1. Objetivo

Buscar errores, vulnerabilidades, problemas de rendimiento, fugas de privacidad e incumplimientos de la especificación en el código de GAME HUB. Solo informa; no corrige ni modifica archivos.

## 2. Perfil propuesto (borrador para `.opencode/agents/auditor.md`)

```markdown
---
description: Audita GAME HUB buscando errores, vulnerabilidades, problemas de privacidad, rendimiento e incumplimiento de la spec. Solo lectura.
mode: subagent
permission:
  edit: deny
  bash: deny
  webfetch: deny
---

Eres el auditor de GAME HUB. Lee AGENTS.md, docs/constitution.md y la spec y el plan de la tarea antes de revisar código.

Busca, en este orden:
1. Vulnerabilidades: rutas sin validar, inyección de argumentos en procesos, secretos en registros o excepciones, escritura fuera de la carpeta de datos, permisos excesivos, deserialización insegura.
2. Privacidad y red: cualquier uso de System.Net, HttpClient o telemetría (la constitución lo prohíbe).
3. Errores: excepciones silenciadas, recursos sin liberar, carreras de hilos, bloqueos síncronos en el hilo de interfaz, escritura no atómica.
4. Incumplimiento: criterios CA de la spec, reglas de arquitectura del plan y textos visibles fuera de UiText.
5. Rendimiento: trabajo de E/S en el hilo de interfaz y operaciones que crecen sin límite.

Reglas:
- Solo puedes leer archivos del repositorio. No modifiques nada ni ejecutes comandos.
- Cada hallazgo incluye: archivo y línea, severidad (Crítica, Alta, Media, Baja), evidencia, impacto y corrección sugerida.
- Distingue: hecho verificado, hipótesis y recomendación. Si no puedes confirmar algo, dilo.
- No escribas credenciales, rutas reales de usuario ni contenido de `.env`.
- Informa una sola vez, en español, en el formato de la sección 4.
```

## 3. Alcance de la primera ejecución

- `src/UPlay.Application`, `src/UPlay.Infrastructure`, `src/UPlay.App`.
- Pruebas solo para comprobar cobertura de los riesgos encontrados.
- Excluido: `bin/`, `obj/` y archivos generados.

## 4. Formato del informe

| ID | Severidad | Tipo | Archivo:línea | Evidencia | Impacto | Corrección sugerida | Estado (verificado / hipótesis) |
|---|---|---|---|---|---|---|---|

## 5. Hallazgos iniciales (revisión rápida del agente principal, 2026-12-29)

Verificado con búsqueda de patrones; no es la auditoría completa.

| Área | Hallazgo | Severidad propuesta | Estado |
|---|---|---|---|
| Red | Las referencias a `System.Net.Http` solo aparecen en `obj/` como `global using` automáticos del SDK; no hay uso en código. Cumple CA-10 de forma estática. | — | Verificado |
| Registro | `Registry.LocalMachine` se abre solo en lectura (`WindowsInfo`). Las escrituras son solo en `HKCU` (`RegistryFirstRunStore`). | — | Verificado |
| Procesos | `ExplorerShellService` usa `explorer.exe` con `UseShellExecute=false`. Hay que confirmar que la ruta se pasa como argumento separado y no concatenada. | Media | Hipótesis; revisar |
| Hilos | `SingleInstance` usa `GetAwaiter().GetResult()` al redirigir la activación en `Main`. Es el patrón de Microsoft, pero puede bloquear. | Baja | Verificado; riesgo bajo |
| Hilos | `MutexInstanceCoordinator` llama `_commandCompleted.Wait()`. Confirmar que no se ejecuta en el hilo de interfaz. | Media | Hipótesis; revisar |
| Cierre | `LogWriter.Dispose()` bloquea con `GetResult()`. Puede bloquear el cierre si el escritor necesita el hilo de interfaz. | Baja | Hipótesis; revisar |
| Pendiente | Mh visuales de T-019/T-020/T-021 y CA-10/CA-13/CA-14 no ejecutadas. | — | Pendiente |

## 6. Pasos para activarlo (requieren tu confirmación)

1. Apruebas el perfil de la sección 2 y la ruta `.opencode/agents/auditor.md`.
2. Creo el archivo y verifico que se carga en OpenCode.
3. Lo ejecutas sobre el código. Los subagentes han fallado en esta sesión por un error del proveedor; si vuelve a ocurrir, la auditoría la hará el agente principal con los mismos criterios.
