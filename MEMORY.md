# MEMORY.md — GAME HUB

Contexto permanente entre sesiones. Contiene decisiones duraderas, estado general, preguntas abiertas y riesgos. No es un historial: el detalle de tareas, pruebas y verificaciones vive en `docs/specs/`, en `tasks.md` y en git. Se actualiza solo según `docs/workflow.md` §10. Lo marcado como **confirmado** solo cambia con aprobación explícita del usuario.

## Estado general

- **Fase:** 3, implementación de módulos. Fases 0, 1 y 2 completadas.
- **Especificaciones:** SPEC-001 y SPEC-002 aprobadas, con plan aprobado y en implementación. SPEC-003 a SPEC-015 pendientes (`docs/specs/README.md`).
- **Próximo paso principal:** continuar SPEC-002 desde T-011 según `docs/specs/002-base-de-datos/tasks.md`. Pendiente en SPEC-001: verificación manual y mediciones de C-06 (T-022).
- **Provisional en el host:** `AppServices` usa un bootstrapper y una sesión de marcador hasta T-031 de SPEC-002. Sustituirlos antes de cualquier prueba de arranque con datos.
- **Sistema de agentes:** orquestador (`build`) y cuatro subagentes (`researcher`, `implementer`, `quality-engineer`, `documentation`). Procedimiento en `docs/workflow.md`; reglas en `AGENTS.md` §5 y configuración en `opencode.jsonc`.

## Regla de delegación del usuario (2026-12-26)

- Para decisiones de diseño, el agente elige la opción recomendada, la registra en la spec o el plan y avanza.
- Esta regla no aprueba documentos: la aprobación debe nombrar el documento (`AGENTS.md` §3.3; constitución §22).

## Decisiones confirmadas

Detalle en `docs/product/product-definition.md` y `docs/decisions/README.md`.

**Proyecto**
- Nombre del producto: GAME HUB. Repositorio y namespace de código: `UPlay` (D1, D2).
- Solo Windows. Interfaz y documentación en español; código en inglés.
- Estados de especificación en español (D4). Sin specs separadas de interfaz ni de configuración (D5).

**Gobierno**
- Política de permisos propia de GAME HUB (D3), en `AGENTS.md` §3.2.
- Archivos protegidos: `AGENTS.md`, `opencode.jsonc`, `.opencode/**`, `docs/constitution.md`.
- Ninguna operación Git que modifique el repositorio sin autorización explícita.

**Producto y técnica**
- Monolito modular. Stack base: C#, .NET 10 LTS, WinUI 3, MVVM, SQLite y EF Core; MSIX con App Installer.
- MVP: nueve módulos construidos de forma progresiva; plataformas Steam, Epic y GOG.
- Motor de descargas solo con fuentes autorizadas. Sin elusión de DRM. Local-first y sin telemetría.

**SPEC-001**
- PQ-01: aplicación desempaquetada y dependiente del framework (`WindowsPackageType=None`); empaquetado MSIX para SPEC-015.
- PQ-02: al faltar la carpeta de datos se muestra la última ruta conocida, se abre la carpeta contenedora, se ofrece «Reintentar» e «Iniciar de cero» (carpeta vacía sin borrar nada).
- PQ-04: mínimo Windows 11 25H2 (build 26200); TFM `net10.0-windows10.0.26100.0`.
- PQ-06: fallo de escritura del registro no se escribe en disco; se conserva en memoria y se avisa en la barra superior.
- K-01: la constitución §2 punto 6 permite la rotación automática de registros técnicos de la aplicación.

**SPEC-002**
- PQ-03: el MVP no cifra el archivo completo de la base de datos; la protección son los permisos del perfil de usuario de Windows y Windows Credential Manager/DPAPI solo para secretos (confirmado explícitamente 2026-12-30).
- D-01 a D-08 aprobadas con la spec el 2026-12-30 (base única por usuario, copias previas, preservación, restauración con confirmación, espera de 5 s, fallo de integración, etc.).
- P-005: EF Core 10.0.16 con Microsoft.Data.Sqlite 10.0.16, System.Security.Cryptography.ProtectedData 10.0.16 y SQLitePCLRaw.bundle_e_sqlite3 2.1.14 transitivo (confirmado 2026-12-31).
- Q-03 (D-09): con carpeta no escribible y base de versión anterior que requiere migración, no se abre en solo lectura; se avisa y se ofrecen reintentar o cerrar (confirmado 2026-12-31).
- Q-04: equipo de referencia disponible para mediciones manuales (confirmado 2026-12-31).

## Preguntas abiertas

- **SPEC-001:** PQ-03 y PQ-05 (diferidas a SPEC-015), PQ-07 (estado oculto de CA-07), PQ-08 (equipo de referencia de CA-13) y PQ-09 (perfil real para CA-17). Recomendaciones en `docs/specs/001-fundacion-arquitectonica/context.md`.
- **SPEC-002:** P-006 (límite superior de biblioteca; mínimo confirmado 5.000 juegos; no bloquea).
- **Proyecto:** P-001 (lista de specs y agrupación de plataformas), P-002 (licencia), P-003 (validación legal de descargas) y P-004 (política de recomendaciones). Ver `docs/decisions/README.md`.
- **Proceso:** constitución §22 exige spec y plan aprobados antes de implementar; la aprobación única de nivel B necesita decisión del usuario (`docs/workflow.md` §3.1).

## Riesgos vigentes

- RNF-02 sin medición registrada; no se declara cumplida hasta medirla (C-06 de SPEC-001; CA-26 de SPEC-002).
- H-05/R-14: `File.Move(overwrite: true)` no garantiza contractualmente atomicidad en NTFS; si se exige mayor garantía, proponer `ReplaceFile`.
- H-02 no probada en modo empaquetado (fuera de alcance por PQ-01; queda para SPEC-015).
- Cualquier prueba que mueva o borre la carpeta de datos real requiere autorización explícita del usuario.
- Steam y Epic no tienen, según lo verificado, mecanismo público para que terceros descarguen sus juegos; capacidades de GOG para terceros sin verificar.
- Hipótesis de auditoría sin cerrar (2026-12-29), en `docs/archive/`: paso de argumentos en `ExplorerShellService`, espera bloqueante en `MutexInstanceCoordinator` y `LogWriter.Dispose`. Pendiente de revisión.

## Hitos

- **2026-12-25/26:** base documental, constitución, decisiones D1 a D6; SPEC-001 aprobada con plan.
- **2026-12-26 a 2026-12-29:** núcleo y host de SPEC-001 implementados.
- **2026-12-30:** SPEC-002 aprobada; correcciones de auditoría de SPEC-001.
- **2026-12-31:** plan de SPEC-002 aprobado; inicio de su implementación. Reestructuración del sistema de agentes y workflow.
