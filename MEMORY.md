# MEMORY.md — GAME HUB

Memoria persistente del proyecto. Contiene solo información que debe sobrevivir entre sesiones y que no tiene otra fuente en `docs/`. Lo marcado como **Confirmado** solo cambia con aprobación explícita del usuario. Se actualiza según `docs/workflow.md` §7, no en cada tarea menor.

## Estado actual (2026-12-31)

- **Fase:** 3 (implementación de módulos). Fases 0, 1 y 2 completadas.
- **Especificaciones:** `SPEC-001-fundacion-arquitectonica` aprobada con plan aprobado (2026-12-26), en implementación. `SPEC-002-base-de-datos` aprobada (2026-12-30; revisión Q-03 aprobada el 2026-12-31) con plan aprobado (2026-12-31), en implementación (T-001 a T-037). SPEC-003 a SPEC-015 pendientes.
- **Código:** núcleo (`UPlay.Application`, `UPlay.Infrastructure`) y host WinUI 3 (`UPlay.App`) implementados (T-001 a T-021, 2026-12-29). Correcciones de auditoría M-01 a M-08 aplicadas (2026-12-30). T-022/C-06 pendiente de verificación manual y mediciones.
- **SPEC-002 implementación parcial (2026-12-31):** T-001 a T-010 completadas (contexto, paquetes EF Core 10.0.16/SQLite, pruebas de plataforma, contratos, `StartupService` ampliado, textos, códigos de evento, constantes/fábrica/operaciones de archivo/traductor, modelo v1 vacío y convenciones). Pendientes T-011 a T-037. Cambios sin confirmar en el árbol de trabajo.
- **Verificación (2026-12-31):** build sin errores ni advertencias; 99 pruebas en `UPlay.Application.Tests`, 187 en `UPlay.Infrastructure.Tests` y 55 en `UPlay.App.Tests` (341 en total).
- **Provisional en host:** `AppServices` usa un `PendingDatabaseBootstrapper` y una sesión de marcador (`WritesAllowed=false`) hasta T-031. No es la base de datos real; sustituir en T-031 antes de cualquier prueba de arranque con datos.
- **Host ejecutado (2026-12-29):** desempaquetado; datos en `%LOCALAPPDATA%\GAME HUB` y constancia en `HKCU\Software\GAME HUB`, sin redirección; arranque/cierre, segunda instancia y restauración de ventana minimizada verificados (H-01, H-03, H-04, CA-07 parcial). Evidencia en `docs/specs/001-fundacion-arquitectonica/plan.md` §8.3 y `context.md` §6.1.
- **Próximo paso principal:** continuar SPEC-002 desde T-011 (clasificador de apertura) según `docs/specs/002-base-de-datos/tasks.md`. T-022/C-06 de SPEC-001 sigue pendiente de verificación manual y de PQ-07, PQ-08 y PQ-09.
- **Git local:** rama `main` con commits `7bd5ab9` (SPEC-001), `5349578` (.gitignore) y `ba815dc` (correcciones de auditoría); sin push. Cambios de SPEC-002 y de documentación pendientes de commit por el usuario (2026-12-31).

## Sistema de agentes y workflow (2026-12-31)

- Roles: orquestador (`build`), `researcher`, `implementer`, `quality-engineer` y `documentation`. Sustituyen a los nueve perfiles anteriores. Detalle en `docs/workflow.md` §1.
- Niveles A, B y C y seis etapas en `docs/workflow.md`. Las aprobaciones de `AGENTS.md` §3 no cambian.
- Permisos por niveles en `opencode.jsonc`: código y pruebas; configuración técnica con confirmación (`.csproj`, `.sln`, `Directory.*.props`); archivos protegidos con confirmación. `global.json` y `nuget.config` denegados a subagentes.

## Regla de delegación del usuario (2026-12-26)

- Para decisiones de diseño, el agente elige la opción recomendada, la registra en la spec o el plan y avanza.
- Esta regla no aprueba documentos: la aprobación debe nombrar el documento (AGENTS §3.3, constitución §22).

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
- PQ-04: mínimo Windows 11 25H2 (build 26200); TFM `net10.0-windows10.0.26100.0` y build mínimo aplicado en ejecución y en el manifiesto.
- PQ-06: fallo de escritura del registro no se escribe en disco; se conserva en memoria y se avisa en la barra superior.
- K-01: la constitución §2 punto 6 permite la rotación automática de registros técnicos de la aplicación.

**SPEC-002**
- PQ-03: el MVP no cifra el archivo completo de la base de datos; la protección son los permisos del perfil de usuario de Windows y Windows Credential Manager/DPAPI solo para secretos (confirmado explícitamente 2026-12-30).
- Decisiones D-01 a D-08 de SPEC-002 aprobadas con la especificación el 2026-12-30 (base única por usuario, copias previas, preservación, restauración con confirmación, espera de 5 s, fallo de integración, etc.).
- P-005: EF Core 10.0.16 con Microsoft.Data.Sqlite 10.0.16, System.Security.Cryptography.ProtectedData 10.0.16 y SQLitePCLRaw.bundle_e_sqlite3 2.1.14 transitivo (confirmado 2026-12-31).
- Q-03 (D-09): con carpeta no escribible y base de versión anterior que requiere migración, no se abre en solo lectura; se avisa y se ofrecen reintentar o cerrar (confirmado 2026-12-31; RF-01 y CA-18 revisados).
- Q-04: equipo de referencia disponible para mediciones manuales (confirmado 2026-12-31).

## Preguntas abiertas

- **SPEC-001:** PQ-03 y PQ-05 (diferidas a SPEC-015), PQ-07 (estado oculto de CA-07), PQ-08 (equipo de referencia de CA-13) y PQ-09 (perfil real para CA-17). Recomendaciones en `docs/specs/001-fundacion-arquitectonica/context.md`.
- **SPEC-002:** solo P-006 (límite superior de biblioteca; mínimo confirmado: 5.000 juegos; no bloquea). Spec y plan aprobados en `docs/specs/002-base-de-datos/`.
- **Proyecto:** P-001 (lista de specs y agrupación de plataformas), P-002 (licencia), P-003 (validación legal de descargas) y P-004 (política de recomendaciones). Ver `docs/decisions/README.md`.

## Riesgos vigentes

- RNF-02 sin medición registrada; no se declara cumplida hasta medirla en C-06.
- H-05/R-14: `File.Move(overwrite: true)` no garantiza contractualmente atomicidad en NTFS; si se exige mayor garantía, proponer `ReplaceFile`.
- H-02 no probada en modo empaquetado (fuera de alcance por PQ-01; queda para SPEC-015).
- Cualquier prueba que mueva o borre la carpeta de datos real requiere autorización explícita del usuario.
- Steam y Epic no tienen, según lo verificado, mecanismo público para que terceros descarguen sus juegos; capacidades de GOG para terceros sin verificar.

## Hitos

- **2026-12-25/26:** base documental, constitución, decisiones D1 a D6, SPEC-001 redactada, revisada y aprobada con plan; configuración de OpenCode aplicada.
- **2026-12-26 a 2026-12-29:** núcleo de SPEC-001 (T-003 a T-016).
- **2026-12-29:** fase host con confirmación del usuario (WinAppSDK 2.7.2 y CommunityToolkit.Mvvm 8.4.2; T-017 a T-021); host ejecutado y verificado parcialmente.
- **2026-12-30:** auditoría independiente (0 críticos, 0 altos, 8 medios, 18 bajos); aplicadas M-01 a M-08 y B-01; commit local `ba815dc`. SPEC-002 redactada, revisada y aprobada; PQ-03 confirmada explícitamente.
- **2026-12-31:** SPEC-002 revisada (Q-03) y reaprobada; plan aprobado con P-005 (EF Core 10.0.16), Q-03 opción A y Q-04; inicio de implementación. T-001 a T-010 implementadas y verificadas (341 pruebas en verde). Tareas T-002 a T-010 ejecutadas por el agente principal porque el subagente `implementer` no tenía permisos de escritura en esa sesión.
