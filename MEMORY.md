# MEMORY.md — GAME HUB

Memoria persistente del proyecto. Solo contiene información que debe sobrevivir entre sesiones. Lo marcado como **Confirmado** solo cambia con aprobación explícita del usuario.

## Estado actual

- **Fase:** 3 (implementación de SPEC-001). Fases 0, 1 y 2 completadas.
- **Especificaciones:** `SPEC-001-fundacion-arquitectonica` **En implementación** (aprobada el 2026-12-26; plan aprobado el 2026-12-26). Resto de SPEC-002 a SPEC-015 pendientes.
- **Código:** `src/UPlay.Application`, `src/UPlay.Infrastructure` y el host WinUI 3 `src/UPlay.App` implementados y probados. Tareas T-001 a T-021 de SPEC-001 **implementadas** (2026-12-29) y **correcciones de auditoría M-01 a M-08 aplicadas** (2026-12-30); T-022/C-06 pendiente de verificación manual y mediciones. Build 0 errores/0 advertencias; 54/54 pruebas en `UPlay.Application.Tests`, 132/132 en `UPlay.Infrastructure.Tests` y 55/55 en `UPlay.App.Tests` (241 en total, 2026-12-30).
- **Host ejecutado (2026-12-29):** `Microsoft.WindowsAppSDK` 2.7.2 y `CommunityToolkit.Mvvm` 8.4.2 añadidos al host con confirmación del usuario; `Microsoft.WindowsAppRuntime.2` 2.7.2.0 ya estaba instalado (no se instaló nada). El host desempaquetado arrancó y se cerró correctamente: T-018 verificada (datos en `%LOCALAPPDATA%\GAME HUB`, constancia en `HKCU\Software\GAME HUB`, sin redirección), `APP_START`/`APP_STOP` en el registro, segunda instancia con código 0 y `SECOND_INSTANCE` registrado por la instancia principal, restauración y enfoque de la ventana minimizada verificados (H-04, CA-07 parcial). Evidencia en `plan.md` §8.3 y `context.md` §6.1.
- **Bloqueos globales:** los subagentes fallan por un error del proveedor («OpenCode Go is active. Switch to an OpenCode Go model to keep going.»); el agente principal implementa y revisa directamente.
- **Próximo paso principal:** T-022/C-06 (verificación manual y mediciones): Mh visuales de T-019 (aviso de error), T-020 (diálogo de carpeta ausente), T-021 (Configuración), siete secciones visibles (CA-09), idioma (CA-12), CA-10/CA-14 con red desactivada, CA-13, CA-17 (sujeta a PQ-09) y RNF-02. Depende de PQ-07, PQ-08 y PQ-09.
- **Decisiones de SPEC-001 tomadas por delegación del usuario (sesión 7):** Q1 a Q6 y K-01 (ver sección 14 de la spec), ya incorporadas a la spec aprobada.
- **Preguntas abiertas de SPEC-001:** PQ-03, PQ-05, PQ-07, PQ-08 y PQ-09 (ver `docs/specs/001-fundacion-arquitectonica/context.md`). Recomendaciones del agente registradas; PQ-03 y PQ-05 no bloquean tareas.

## Regla de delegación del usuario (sesión 8, 2026-12-26)

- Para decisiones de diseño, el agente elige la opción recomendada, la registra en la spec o el plan y avanza.
- Esta regla **no** aprueba documentos. La aprobación de una spec o de un plan debe nombrar el documento (AGENTS §3.3, constitución §22).

## Decisiones confirmadas

Detalle en `docs/product/product-definition.md` y `docs/decisions/README.md`.

**Proyecto**
- Nombre del producto: GAME HUB. Carpeta y namespace de código: `UPlay` (D1, D2).
- Windows exclusivamente. Idioma de interfaz: español. Documentación: español. Código: inglés.
- Estados de especificación en español (D4).
- No se añaden specs separadas de interfaz ni de configuración (D5). Configuración, privacidad y seguridad se cubren en las specs existentes.

**Gobierno**
- Política de permisos propia de GAME HUB, sin heredar autorizaciones de otros proyectos (D3). Ver `AGENTS.md` §3.2.
- Autorizada la creación de la base documental y la investigación inicial (D6).
- Archivos protegidos: `AGENTS.md`, `opencode.jsonc`, `.opencode/**`, `docs/constitution.md`.
- Ningún agente ejecuta operaciones Git que modifiquen el repositorio sin autorización explícita.

**Producto y técnica** (resumen; detalle en `docs/product/product-definition.md`)
- Monolito modular. Sin microservicios.
- Stack base: C#, .NET 10 LTS, WinUI 3, MVVM, SQLite y EF Core, MSIX con App Installer.
- MVP: nueve módulos, construidos de forma progresiva.
- Plataformas del MVP: Steam, Epic y GOG.
- Motor de descargas solo con fuentes autorizadas. Sin elusión de DRM.
- Local-first. Sin telemetría.

## Decisiones pendientes

Lista completa en `docs/decisions/README.md` (P-001 y siguientes). Resumen:

- P-001: confirmar la lista de 15 specs del prompt, con Steam, Epic y GOG como una sola spec o divididas (se decide al redactar la spec 006).
- P-002: licencia del repositorio.
- P-003: validación legal de descargas de instaladores de terceros y 7Z.
- P-004: validación de la política de «Sugerencias para jugar» (decisiones de datos).

## Riesgos vigentes

- Steam y Epic no tienen, según lo verificado hasta ahora, un mecanismo público para que terceros descarguen sus juegos. El motor propio no puede cubrirlos.
- Las capacidades de biblioteca de GOG para terceros no están verificadas.
- La compatibilidad exacta entre versiones de .NET, Windows App SDK, WinUI 3, EF Core y MSIX no está verificada con la matriz oficial completa.
- **SPEC-001, H-05 / R-14:** la documentación oficial de .NET confirma que `File.Move(overwrite: true)` reemplaza el destino, pero no garantiza contractualmente la atomicidad del reemplazo en NTFS; el archivo temporal está en la misma carpeta y volumen. Si se exige garantía mayor, proponer `ReplaceFile` al usuario.
- **SPEC-001, H-06:** verificada en T-010 (2026-12-26): `Local\` limita el mutex a la sesión de Windows; una sesión RDP podría tener su propia instancia (R-09, bajo).
- **SPEC-001, registro HKLM (T-011):** verificado el 2026-12-29 que un usuario estándar tiene acceso de lectura a todas las claves del registro; `WindowsInfo` lee `DisplayVersion` y `CurrentBuild` sin elevación (fuente 20 de `plan.md`).
- **SPEC-001, host:** TFM `net10.0-windows10.0.26100.0` con `TargetPlatformMinVersion` `10.0.26100.0`; el mínimo build 26200 de PQ-04 se aplica en ejecución (`WindowsCompatibility.MinimumBuild`) y en el manifiesto (`maxversiontested 10.0.26200.0`). H-01, H-03 y H-04 verificadas en el host desempaquetado (2026-12-29); H-02 no se probó en modo empaquetado (fuera de alcance por PQ-01; queda para SPEC-015). R-01 rebajado mientras SPEC-001 use modo desempaquetado. No se leyó el texto de licencia de `Microsoft.WindowsAppSDK`.
- **SPEC-001, verificación pendiente:** T-022/C-06 y Mh de T-019/T-020/T-021; cualquier cambio en la carpeta de datos real (para probar CA-18) requiere autorización explícita del usuario.

## Registro de sesiones

- **Sesión 12 (2026-12-30):** auditoría independiente con el perfil `auditor` (solo lectura): 0 críticos, 0 altos, 8 medios (M-01 a M-08) y 18 bajos (B-01 a B-18). Aplicadas las 8 correcciones medias y el tiempo máximo del hilo propietario del mutex (B-01); el resto de bajas queda como observación admitida. M-01: `LogWriter.TryFlush` y volcado acotado en rutas terminales del host. M-02: límite de 64 KB por entrada de log con truncado UTF-8 y marcador `[TRUNCADO]`. M-03: E/S de configuración, arranque, paquete, exportación y composición del host fuera del hilo de interfaz. M-04: ninguna ruta de escritura recrea la carpeta de datos o `logs\`; el exportador rechaza si falta la carpeta de datos. M-05: `IConfigStore.ReadSchemaVersionAsync` de solo lectura para diagnósticos; el resumen muestra `desconocida` si falta o está dañada la configuración y `config.json` no se modifica. M-06: la segunda instancia no inspecciona ni registra datos; `FallbackInstanceGuard` (mutex + evento por SID) si falla la API de instancia de Windows App SDK. M-07: `CoWaitForMultipleObjects` con `uint`, redirección acotada a 5 s y handle del evento solo se cierra si la tarea terminó. M-08: motivos de solo lectura del arranque salen solo de `UiText` y nunca exponen `FailureReason`. Documentación actualizada en `plan.md` (§4, §5.2, §5.3, §5.4, §7, §8.3, §11), `tasks.md` de SPEC-001, `context.md` (§6.2), `tasks.md` raíz y `MEMORY.md`. Verificación: `dotnet build UPlay.sln` 0 errores/0 advertencias; 54 + 132 + 55 = 241 pruebas en verde. No se ejecutó de nuevo el host, no se hicieron mediciones manuales y no se movió ni borró la carpeta de datos real. Cambios locales sin push.
- **Sesión 11 (2026-12-29):** confirmación del usuario («confirmo») para iniciar la fase host, añadir `Microsoft.WindowsAppSDK` 2.7.2 y `CommunityToolkit.Mvvm` 8.4.2 e instalar el runtime de Windows App SDK si hiciera falta. Implementadas T-017 a T-021 (host WinUI 3 desempaquetado, navegación, integración de arranque/instancia única/errores, diálogo de primer arranque, página Configuración); proyectos `UPlay.App` y `UPlay.App.Tests` añadidos a `UPlay.sln`. `SECOND_INSTANCE` pasa a registrarlo la instancia principal al recibir la activación redirigida (`SecondInstanceLogGate`), no la secundaria. Verificación: build 0 errores/0 advertencias; 51 + 118 + 52 = 221 pruebas en verde. Host ejecutado y cerrado: T-018 verificada (H-01/H-03, sin redirección), `APP_START`/`APP_STOP`, segunda instancia con código 0, `SECOND_INSTANCE` una vez por activación, ventana minimizada restaurada y enfocada (H-04, CA-07 parcial). Datos reales creados en `%LOCALAPPDATA%\GAME HUB` y `HKCU\Software\GAME HUB` (no se borraron). Pendientes: Mh de interfaz de T-019/T-020/T-021 y T-022/C-06, además de PQ-03, PQ-05, PQ-07, PQ-08 y PQ-09.
- **Sesión 10 (2026-12-26 a 2026-12-29):** implementación de SPEC-001 con el plan aprobado. Completadas T-003 a T-016 (núcleo sin interfaz): redactor de secretos, registro asíncrono con rotación, carpeta de datos y constancia de arranque, configuración JSON atómica, instancia única, servicio de arranque, textos centralizados en `UiText`, manejo de excepciones no controladas, paquete de diagnósticos + `WindowsInfo`, exportación atómica con cancelación y pruebas de arquitectura/sin red. Verificación final (2026-12-29): `dotnet build UPlay.sln` 0 errores/0 advertencias; 51/51 en `UPlay.Application.Tests`; 118/118 en `UPlay.Infrastructure.Tests`. Resolución `DIAG_EXPORT`: lo registra `DiagnosticsExporter` una sola vez tras completar el renombrado final (documentado en `plan.md` §5.4 y `tasks.md`). H-05 verificada parcialmente (R-14); H-06 verificada; lectura de HKLM sin elevación verificada (fuente 20). Subagentes (`implementer`, `code-reviewer`) bloqueados por error de proveedor tras tres intentos; el agente principal implementó y revisó. C-01 a C-06 no emitidas: pendiente confirmación del usuario para la fase host.
- **Sesión 1 (2026-12-25):** inspección inicial del repositorio (vacío, sin commits). Revisión de las referencias TDL y MakeUrImages. Propuesta de fase 1. Decisiones D1 a D6 recibidas.
- **Sesión 2 (2026-12-26):** autorizada la base documental (D6). Creación de la base documental, la investigación inicial y la skill `spec-generator`. Sin código. Sin operaciones Git. Configuración de OpenCode propuesta pero no aplicada.
- **Sesión 9 (2026-12-26):** implementación de SPEC-001 iniciada. T-001 completada (SDK .NET 10.0.405 instalado con autorización; `global.json` con `test.runner = Microsoft.Testing.Platform` para .NET 10, `Directory.Build.props`, `Directory.Packages.props`, `UPlay.sln`). T-002 completada: `UPlay.Application` (contratos, AppConfig, AppInfo, 8 eventos sin `LOG_WRITE_FAILURE` tras PQ-06) y pruebas; `dotnet build` 0 errores/0 advertencias y 6 pruebas en verde con `dotnet test --project tests/UPlay.Application.Tests`. Subagente `implementer` bloqueado por permisos de `.csproj`/`.sln`/shell: el agente principal crea proyectos y ejecuta compilación/pruebas. Proyectos `UPlay.Infrastructure` y `UPlay.Infrastructure.Tests` creados. En curso: T-003, T-006, T-010, T-013 (implementer) y T-016 (documenter). Plan y tasks actualizados con PQ-01, PQ-02, PQ-04 y PQ-06 resueltas; registradas P-007 a P-015 en `docs/decisions/README.md`.
- **Sesión 8f (2026-12-26):** aprobadas la spec revisada de SPEC-001 y el plan (PQ-01 desempaquetada, PQ-02 última ruta conocida, PQ-04 Windows 11 25H2, PQ-06 aviso sin escritura). Bloqueo: el equipo solo tiene .NET SDK 8.0.101. El plan exige SDK 10.0.405. Pendiente: permiso explícito para instalarlo en el sistema.
- **Sesión 8e (2026-12-26):** el usuario aprobó el plan de SPEC-001 con las recomendaciones (PQ-01 desempaquetada, PQ-02 última ruta conocida, PQ-04 Windows 11 25H2, PQ-06 fallo de registro sin escritura en disco). PQ-06 cambia RF-06: SPEC-001 vuelve a **Borrador** según workflow §3. Pendiente: revisión y aprobación explícita de SPEC-001 revisada. Después, el plan vuelve a aprobación.
- **Sesión 8d (2026-12-26):** el usuario aprobó explícitamente SPEC-001-fundacion-arquitectonica. Estado: Aprobada. Siguiente: plan técnico con `planner`, que requiere aprobación posterior.
- **Sesión 8c (2026-12-26):** el usuario aceptó todas las recomendaciones de la sección 14 de SPEC-001 (E-01, E-02, E-04, B-03, A-02 y Q1 a Q6). Esto no aprueba la spec como documento: falta aprobación explícita que nombre SPEC-001.
- **Sesión 8b (2026-12-26):** segunda revisión de SPEC-001: requiere correcciones. Spec reescrita con las opciones recomendadas (límite fijo, sin ajustes editables, registro sin escritura, carpeta de datos no configurable, desinstalación sin borrado, CA-14 a CA-20). Pendiente: tercera revisión y aprobación explícita que nombre SPEC-001.
- **Sesión 7 (2026-12-26):** el usuario delegó Q1 a Q6. El agente decidió: 10 MB y 5 archivos de 2 MB; equipo de referencia provisional; Windows 11 como mínimo (Windows 10 con fin de soporte el 14/10/2025, según Microsoft Learn consultado el 2026-12-26); carpeta de datos no configurable; aviso si falta; permisos heredados del perfil. Spec corregida. Pendiente: nueva revisión y aprobación explícita.
- **Sesión 6 (2026-12-26):** el usuario aprobó K-01 con la opción de modificar la constitución. Enmendada la constitución §2 punto 6: excepción para la rotación automática de registros técnicos de la aplicación. Pendientes: Q1 a Q6 y aprobación explícita de SPEC-001.
- **Sesión 5 (2026-12-26):** el usuario dijo «apruebo todo». No se tomó como aprobación de SPEC-001 (AGENTS §3.3: la aprobación debe nombrar el documento). `spec-reviewer` revisó SPEC-001: veredicto **bloqueada por decisiones pendientes** (20 ambigüedades, 9 contradicciones, 13 casos límite, 5 conflictos con la constitución). Aplicadas correcciones de texto (C-01, C-09). Pendientes: K-01 y Q1 a Q6.
- **Sesión 4 (2026-12-26):** configuración de OpenCode aplicada por instrucción del usuario. Creados `opencode.jsonc` (permisos, políticas de Git y archivos protegidos) y ocho subagentes en `.opencode/agents/`. Formato verificado en la documentación oficial de OpenCode V2. Pendiente: comprobar la carga real y los permisos en uso.
- **Sesión 3 (2026-12-26):** el usuario pidió desarrollar «todo» la base. Se aclaró que el código requiere spec y plan aprobados (constitución §22). Redactada `SPEC-001-fundacion-arquitectonica` en Borrador, con seis preguntas abiertas (SPEC-001-Q1 a Q6). Sin código ni plan técnico.
