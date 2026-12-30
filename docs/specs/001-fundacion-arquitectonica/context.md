# Contexto — SPEC-001: Fundación de la aplicación

| Campo | Valor |
|---|---|
| Especificación | SPEC-001 (`spec.md`) |
| Nivel de trabajo | C |
| Plan técnico | `plan.md` (documento de referencia; aprobado el 2026-12-26 según su cabecera y `tasks.md`) |
| Tareas | `tasks.md` (T-016 es la tarea que crea este documento) |
| Fecha de este documento | 2026-12-26 |
| Última actualización | 2026-12-30 (correcciones de auditoría M-01 a M-08; agente principal) |
| Redactado por | `documenter` |

> Documento de contexto obligatorio de nivel C (`docs/workflow.md`, sección 2). Resume el contexto operativo de la spec y enlaza a `spec.md`, `plan.md`, `tasks.md` y a las fuentes; no los sustituye ni los resume íntegros. No aprueba nada ni cambia requisitos, decisiones ni estados. Los datos personales reales, rutas de usuario reales y credenciales se sustituyen por marcadores como `%LOCALAPPDATA%\GAME HUB`.

Referencias de proceso: `docs/workflow.md`, `docs/decisions/README.md`, `docs/constitution.md`.

---

## 1. Estado de implementación (actualizado el 2026-12-30)

- **T-001 a T-016: completadas** (2026-12-26 a 2026-12-29). Incluye la solución y el SDK, los contratos de `UPlay.Application`, el redactor de secretos, el registro técnico asíncrono con rotación, la carpeta de datos y la constancia de arranque, la configuración JSON con escritura atómica, la instancia única, el servicio de arranque, los textos centralizados, el manejo de excepciones no controladas, el paquete de diagnósticos, la exportación atómica con cancelación, las pruebas de arquitectura y este documento de contexto.
- **T-017 a T-021: implementadas** (2026-12-29) tras la confirmación del usuario del 2026-12-29: host WinUI 3 desempaquetado (`UPlay.App`) con siete secciones y navegación, verificación de ubicación (T-018), integración de arranque, instancia única y errores (T-019), diálogo de primer arranque (T-020) y página Configuración (T-021). Incluye los proyectos `UPlay.App` y `UPlay.App.Tests` en `UPlay.sln`, la página Configuración con exportación de diagnósticos y los ViewModels y servicios de host con pruebas.
- **Verificación automatizada (2026-12-30):** `dotnet build UPlay.sln` con 0 errores y 0 advertencias; `dotnet test --project tests/UPlay.Application.Tests` con 54/54; `dotnet test --project tests/UPlay.Infrastructure.Tests` con 132/132; `dotnet test --project tests/UPlay.App.Tests` con 55/55 (241 en total), tras aplicar las correcciones de auditoría M-01 a M-08. El 2026-12-29, antes de la auditoría, fueron 51 + 118 + 52 = 221 en verde. Detalle por tarea y por hallazgo en `tasks.md` y en la sección 6.2.
- **Verificación del host (2026-12-29):** el host se ejecutó de forma desempaquetada con `Microsoft.WindowsAppRuntime.2` 2.7.2.0 (ya instalado). T-018 quedó verificada (H-01, H-02 en modo desempaquetado y H-03): los datos se crearon en `%LOCALAPPDATA%\GAME HUB` y la constancia en `HKCU\Software\GAME HUB`, sin redirección. T-019 verificó `APP_START`, cierre ordenado con `APP_STOP`, segunda instancia con código 0, `SECOND_INSTANCE` en el registro de la instancia principal y restauración/enfoque de la ventana minimizada (H-04 y CA-07 parcial). Evidencia en `plan.md` §8.3 y en la sección 6.1.
- **Subagentes:** los intentos de usar `implementer` y `code-reviewer` fallaron por un error del proveedor («OpenCode Go is active. Switch to an OpenCode Go model to keep going.») tras tres intentos; la implementación y la revisión de las tareas pendientes las realizó el agente principal.
- **Pendiente:** T-022/C-06 (verificación manual y mediciones) y las Mh de interfaz de T-019, T-020 y T-021 (aviso visual de error, diálogo de carpeta ausente, página Configuración, siete secciones visibles, revisión de idioma, CA-10/CA-14 con red desactivada, CA-13, CA-17 y RNF-02). Depende de PQ-07, PQ-08 y PQ-09; PQ-01, PQ-02, PQ-04 y PQ-06 están resueltas.

---

## 2. Decisiones

### 2.1 Decisiones confirmadas del usuario (2026-12-26)

Preguntas del plan (`plan.md`, sección 12):

| ID | Pregunta | Decisión confirmada | Efecto principal |
|---|---|---|---|
| PQ-01 | Modo de ejecución y empaquetado en SPEC-001 | Resuelta: aplicación **desempaquetada**, dependiente del framework, con auto-inicialización del Bootstrapper (`WindowsPackageType=None`). El empaquetado MSIX queda para SPEC-015 | Evita la virtualización de AppData (H-02). Desbloquea C-01, C-02, C-03, C-05 y C-06 y la verificación de H-01 y H-02 |
| PQ-02 | Significado de «localizar la carpeta anterior» | Resuelta: mostrar la última ruta conocida (`LastKnownPath`), abrir la carpeta padre en el Explorador y ofrecer «Reintentar». No copiar ni mover datos automáticamente. «Iniciar de cero» crea la carpeta vacía en la ruta esperada sin borrar nada | Desbloquea C-04 y el cierre de extremo a extremo de CA-18 |
| PQ-04 | Versión mínima de Windows 11 (RNF-07) | Resuelta: **Windows 11 25H2 (build 26200)** o posterior | Desbloquea C-01 (`TargetPlatformMinVersion`, `app.manifest`) y C-03 |
| PQ-06 | Fallo de escritura del registro técnico (RF-06) | Resuelta: el evento **no se guarda en disco**; el fallo se comunica con un aviso en la barra superior. Se revisó RF-06 y se eliminó `LOG_WRITE_FAILURE` de los eventos obligatorios; quedan ocho códigos en `AppEventCode` | Ajusta T-004 (prueba de fallo de escritura sin evento en disco). Resuelve R-04 |

Confirmación del usuario (2026-12-29): inicio de la fase host, adición de `Microsoft.WindowsAppSDK` 2.7.2 y `CommunityToolkit.Mvvm` 8.4.2 al proyecto de host (ya previstos en el plan aprobado) y autorización para instalar el runtime de Windows App SDK si fuera necesario. El runtime 2.7.2 ya estaba instalado en el equipo y no se instaló nada.

Decisiones de la spec aprobadas el 2026-12-26 (`spec.md`, sección 14): K-01 (rotación de registros técnicos autorizada por la constitución), Q1 (límite 10 MB en 5 archivos de 2 MB), Q2 (equipo de referencia, RNF-01), Q3 (versión mínima de Windows fijada por el plan; concretada en PQ-04), Q4 (carpeta de datos no configurable), Q5 (carpeta movida con la app cerrada: aviso con localizar anterior o iniciar de cero), Q6 (permisos heredados del perfil), E-01 (desinstalar no elimina la carpeta de datos), E-02 (iniciar de cero no borra datos), E-04 (copias de configuración dañada no se eliminan automáticamente), B-03 (límite de registro fijo; solo cambia en pruebas por inyección) y A-02 (ningún ajuste editable en SPEC-001; `settings` reservado).

### 2.2 Preguntas pendientes

| ID | Pregunta | Estado | Bloqueo o efecto |
|---|---|---|---|
| PQ-03 | Confirmar que SPEC-015 incluirá la prueba de que la desinstalación no borra la carpeta de datos y que SPEC-001 no implementa desinstalación | Pendiente (recomendación: sí; CA-19 queda como trazabilidad en SPEC-015) | Trazabilidad completa de CA-19. No bloquea tareas |
| PQ-05 | Ediciones de Windows soportadas (Enterprise, Education, LTSC) | Pendiente (recomendación: declarar solo Home y Pro) | Redacción final de RNF-07 al cierre. No bloquea tareas |
| PQ-07 | CA-07 y el estado «oculto» de la primera instancia; el estado oculto depende de la bandeja (SPEC-014) | Pendiente (recomendación: verificar en SPEC-001 con la ventana minimizada y dejar el estado oculto para SPEC-014) | Solo el cierre completo de CA-07 |
| PQ-08 | Equipo de referencia y responsable para CA-13 (RNF-01) | Pendiente (recomendación: equipo de referencia de RNF-01, medición en el equipo del usuario registrada en el registro de verificación) | Cierre de CA-13 (C-06). No bloquea tareas |
| PQ-09 | Autorización para probar con un perfil real con acentos (CA-17), que exige crear una cuenta de Windows | Pendiente (recomendación: prueba con carpeta simulada en T-007; perfil real solo con autorización explícita, AGENTS §3.2) | Solo la verificación manual de CA-17 |

Otras preguntas que afectan al proyecto pero no a SPEC-001 están en `docs/decisions/README.md` (P-001 a P-006).

---

## 3. Hipótesis (sin verificar)

Ninguna se da por verificada en este documento. Estados según `plan.md` (secciones 5, 6 y 9) y `tasks.md`.

| ID | Hipótesis | Estado | Verificación prevista |
|---|---|---|---|
| H-01 | En una app desempaquetada, `LocalApplicationData` devuelve la ruta real y no hay redirección de escritura | **Verificada en T-018 (2026-12-29):** el host creó `config.json`, `logs\` y `tmp\` en `%LOCALAPPDATA%\GAME HUB`; no apareció ninguna ruta `Packages\...` de GAME HUB | C-02 (evidencia en `plan.md` §8.3 y §6.1 de este documento) |
| H-02 | En apps empaquetadas, las escrituras en `LocalApplicationData` se redirigen a `%LOCALAPPDATA%\Packages\<PackageFamilyName>\LocalCache\Local\`. La fuente oficial no lo detalla para WinUI 3; hay fuentes comunitarias que lo describen (Anexo A de `plan.md`, 21 a 23, no oficiales) | **No verificada en modo empaquetado; fuera de alcance de SPEC-001 por PQ-01 (modo desempaquetado).** En el host desempaquetado de T-018 no hubo redirección ni apareció ninguna carpeta `Packages\...` de GAME HUB. El comportamiento empaquetado queda para SPEC-015 | C-02 (parte desempaquetada, 2026-12-29); SPEC-015 para MSIX |
| H-03 | Las escrituras en `HKCU` de una app desempaquetada no se redirigen (constancia de arranque) | **Verificada en T-018 (2026-12-29):** el host escribió `FirstRunUtc` y `LastKnownPath` directamente en `HKCU\Software\GAME HUB` y se leyeron en esa clave | C-02 (evidencia en `plan.md` §8.3) |
| H-04 | La redirección de instancia de Windows App SDK (`AppInstance`) funciona en una app desempaquetada con Bootstrapper (necesaria para RF-10 y CA-07) | **Verificada en T-019 (2026-12-29):** con la ventana minimizada, una segunda instancia terminó con código 0, la ventana se restauró y pasó a primer plano, y el registro recibió `SECOND_INSTANCE`. Fuentes oficiales de AppLifecycle consultadas (Anexo A de `plan.md`, fuentes 24 y 25) | C-03 (evidencia en `plan.md` §8.3 y en la sección 6.1) |
| H-05 | El reemplazo con `File.Move` y `overwrite` es atómico en NTFS | **Verificada parcialmente en T-008 (2026-12-26):** la documentación oficial confirma que `File.Move(overwrite: true)` y `MoveFileEx` con `MOVEFILE_REPLACE_EXISTING` reemplazan el destino; la atomicidad del renombrado en NTFS no es una garantía contractual explícita de .NET y queda como riesgo residual R-14 | Registrada en `plan.md` §5.2 y §9 (R-14). Si se exige una garantía mayor, se propone al usuario `ReplaceFile` con respaldo, sin cambio de alcance |
| H-06 | Ámbito del mutex de instancia única (`Local\` por sesión frente a `Global\`) | **Verificada en T-010 (2026-12-26):** `Local\` limita el mutex a la sesión de Windows según Microsoft Learn, *Kernel object namespaces* (https://learn.microsoft.com/en-us/windows/win32/termserv/kernel-object-namespaces) | Se mantiene `Local\` en `plan.md` §7; R-09 (varias sesiones RDP) queda documentado |

Verificados en T-011 (2026-12-29): el acceso de lectura a `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion` (`DisplayVersion` y `CurrentBuild`) no requiere elevación; un usuario estándar tiene acceso de lectura a todas las claves del registro y la escritura solo se concede en HKCU (Microsoft Learn, *User Account Control for Game Developers*, https://learn.microsoft.com/en-us/windows/win32/dxtecharts/user-account-control-for-game-developers, actualizada 2025-07-24). Ver `plan.md` §5.4 y la fuente 20 del Anexo A.

Resueltos en T-017 (2026-12-29): TFM `net10.0-windows10.0.26100.0` y `TargetPlatformMinVersion` `10.0.26100.0` (el SDK de Windows de .NET SDK 10.0.405 no admitió `10.0.26200.0`; error `NETSDK1135`), con el mínimo build 26200 aplicado en tiempo de ejecución (`WindowsCompatibility.MinimumBuild`), `maxversiontested 10.0.26200.0` y documentación; compilación y ejecución con Windows App SDK 2.7.2 y .NET 10.0.405 verificadas localmente. Sigue sin leerse el texto de licencia de `Microsoft.WindowsAppSDK`. Los permisos de acceso al sistema de archivos sin paquete NuGet adicional quedaron cubiertos por las pruebas de T-007 y el host. Ver `plan.md`, secciones 6 y 8 y Anexo A.

---

## 4. Fuentes del Anexo A de `plan.md`

Consultadas el **2026-12-26**, salvo las fuentes 20 y 24 a 26 (2026-12-29). Se resume su aportación; el detalle está en `plan.md`, Anexo A, y en las secciones 6 y 7.

### 4.1 Fuentes oficiales

| # | Fuente | URL | Fecha de actualización indicada | Aporta |
|---|---|---|---|---|
| 1 | Microsoft Learn — *Latest Windows App SDK downloads* | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads | 2026-12-08 | Windows App SDK estable 2.7.2 (12/08/2026) |
| 2 | Microsoft Learn — *Build desktop Windows apps with the Windows App SDK* | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/ | 2026-09-10 | WinUI 3 incluido en Windows App SDK 2.7.2 |
| 3 | Microsoft Learn — *Windows App SDK and supported Windows releases* | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/support | 2026-09-24 | Compatibilidad Windows 10 1809+; Windows 11 25H2 (build 26200), fin de soporte GA 2027-10-12 |
| 4 | Microsoft Learn — *Windows 11 Home and Pro — Microsoft Lifecycle* | https://learn.microsoft.com/en-us/lifecycle/products/windows-11-home-and-pro | 2026-09-29 | Ciclos de soporte: 24H2 hasta 2026-10-14; 25H2 hasta 2027-10-13; 26H1/26H2 vigentes |
| 5 | Microsoft .NET — *Download .NET 10.0* | https://dotnet.microsoft.com/en-us/download/dotnet/10.0 | — | Runtime 10.0.16 y SDK 10.0.405 |
| 6 | Microsoft Learn — *Windows App SDK deployment guide for framework-dependent unpackaged apps* | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/deploy-unpackaged-apps | 2026-11-20 | Requisito de Visual C++ Redistributable; instalador y paquetes MSIX para apps desempaquetadas |
| 7 | Microsoft Learn — *Initialize the Windows App SDK Framework package dynamically* | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/use-windows-app-sdk-run-time | 2026-11-20 | `WindowsPackageType=None` activa la auto-inicialización |
| 8 | Microsoft Learn — *Windows App SDK deployment guide for self-contained apps* | https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/self-contained-deploy/deploy-self-contained-apps | 2026-11-20 | Propiedad `WindowsAppSDKSelfContained` (no usada) |
| 9 | Microsoft Learn — *Understanding how packaged desktop apps run on Windows* | https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-behind-the-scenes | 2026-10-12 | Virtualización de AppData en apps «virtualized»; no detalla WinUI 3 empaquetada (H-02 pendiente) |
| 10 | Microsoft Learn — *Build your first WinUI app* | https://learn.microsoft.com/en-us/windows/apps/get-started/start-here | 2026-12-16 | Requisito de .NET 10 SDK |
| 11 | NuGet — *Microsoft.WindowsAppSDK 2.7.2* | https://www.nuget.org/packages/Microsoft.WindowsAppSDK | 2026-12-08 | Versión 2.7.2 del paquete |
| 12 | NuGet — *CommunityToolkit.Mvvm 8.4.2* | https://www.nuget.org/packages/CommunityToolkit.Mvvm | 2026-03-25 | Versión 8.4.2, licencia MIT |
| 13 | NuGet — *xunit.v3 4.0.4* | https://www.nuget.org/packages/xunit.v3 | 2026-12-04 | Versión 4.0.4, licencia Apache-2.0 |
| 14 | NuGet — *Microsoft.NET.Test.Sdk 18.13.0* | https://www.nuget.org/packages/Microsoft.NET.Test.Sdk | 2026-12-08 | Versión 18.13.0, licencia MIT; prueba de humo con Microsoft.Testing.Platform |
| 15 | NuGet — *Microsoft.EntityFrameworkCore.Sqlite 10.0.16 y 11.0.1* | https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite/10.0.16 y /11.0.1 | 2026-12-08 | Solo referencia para SPEC-002 (no se usa en SPEC-001) |
| 16 | Microsoft Learn — *SQLite Database Provider — EF Core* | https://learn.microsoft.com/en-us/ef/core/providers/sqlite/ | 2026-12-15 | Referencia para SPEC-002 (no se usa en SPEC-001) |
| 17 | Microsoft Learn — *File.Move Method (System.IO)*, .NET 10 | https://learn.microsoft.com/en-us/dotnet/api/system.io.file.move?view=net-10.0 | 2026-10-16 (consultada 2026-12-26) | `File.Move(overwrite: true)` reemplaza el destino (T-008, H-05) |
| 18 | Microsoft Learn — *MoveFileExW function* | https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw | 2025-07-01 (consultada 2026-12-26) | `MOVEFILE_REPLACE_EXISTING` (T-008, H-05) |
| 19 | Microsoft Learn — *Moving and Replacing Files* | https://learn.microsoft.com/en-us/windows/win32/fileio/moving-and-replacing-files | 2025-03-12 (consultada 2026-12-26) | `ReplaceFile` y `MoveFileEx` (T-008, H-05) |
| 20 | Microsoft Learn — *User Account Control for Game Developers* | https://learn.microsoft.com/en-us/windows/win32/dxtecharts/user-account-control-for-game-developers | 2025-07-24 (consultada 2026-12-29) | Lectura de todas las claves del registro por un usuario estándar; escritura solo en HKCU (T-011) |
| 24 | Microsoft Learn — *App instancing with the Windows App SDK* | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/applifecycle/applifecycle-instancing | Consultada 2026-12-29 | Instancia única y objeto `AppInstance` (T-019, H-04) |
| 25 | Microsoft Learn — *Single-instancing in a WinUI app* | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/applifecycle/applifecycle-single-instance | Consultada 2026-12-29 | Patrón oficial de `FindOrRegisterForKey`, evento `Activated`, redirección y espera con `CoWaitForMultipleObjects` (T-019, H-04) |
| 26 | Microsoft Learn — *FolderPicker class (Microsoft.Windows.Storage.Pickers)* | https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.windows.storage.pickers.folderpicker?view=windows-app-sdk-2.0 | Consultada 2026-12-29 | Selector de carpeta de Windows App SDK 2.x para la exportación de diagnósticos (T-021) |

Guía de pruebas consultada además en `plan.md`, sección 6.2: Microsoft Learn — *Unit testing with dotnet test*, https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test (consultada 2026-12-26), para ejecutar con `dotnet test --project <proyecto>` y `test.runner = Microsoft.Testing.Platform`.

### 4.2 Fuentes comunitarias (solo apoyan H-02; no son oficiales)

| # | Fuente | Contenido que apoya | Fecha indicada |
|---|---|---|---|
| 21 | Stack Overflow, pregunta 74634728 | Redirección de escrituras de AppData en apps WinUI 3 empaquetadas a `%LOCALAPPDATA%\Packages\<…>\LocalCache\…` | 2022-11-30 (editada 2023-07-07) |
| 22 | GitHub, microsoft/WindowsAppSDK, Discussion #4195 | Cambio de `LocalState` a `LocalCache` tras migrar de UWP | 2024-02-13 |
| 23 | GitHub, microsoft/WindowsAppSDK, Discussion #4018 | Desactivar `FileSystemWriteVirtualization` y capacidad `unvirtualizedResources` | 2023-12-05 |

### 4.3 No verificado en la sesión del plan (según Anexo A)

- Texto de la licencia de `Microsoft.WindowsAppSDK` («License Info»).
- ~~Compatibilidad del TFM de WinUI 3 y .NET 10 en la plantilla oficial.~~ Comprobada localmente en T-017 (2026-12-29): compilación y ejecución con `net10.0-windows10.0.26100.0`, .NET SDK 10.0.405 y Windows App SDK 2.7.2; no se consultó la matriz oficial completa.
- ~~Ámbito del mutex por sesión o por cuenta (H-06).~~ Verificado en T-010 (2026-12-26).
- ~~Comportamiento atómico de `File.Move(overwrite: true)` (H-05).~~ Verificado parcialmente en T-008 (2026-12-26); queda R-14.
- ~~Permisos de lectura de `HKLM\...\CurrentVersion` sin elevación.~~ Verificado en T-011 (2026-12-29), fuente 20.
- ~~H-01, H-03 y H-04.~~ Verificadas en T-018 y T-019 (2026-12-29), fuentes 24 y 25 para H-04. H-02 no se probó en modo empaquetado (fuera de alcance por PQ-01).
- Política oficial de soporte de .NET 10 (la investigación previa la cita de fuente secundaria).

---

## 5. Riesgos vigentes (`plan.md`, sección 9)

| ID | Riesgo | Probabilidad | Impacto | Mitigación o estado |
|---|---|---|---|---|
| R-01 | El empaquetado MSIX virtualiza AppData y la carpeta de datos queda en `Packages\…\LocalCache` (H-02) | Baja mientras SPEC-001 use modo desempaquetado | Alto: incumpliría la regla de ubicación y RF-08 | PQ-01: modo desempaquetado. T-018 verificó que en el host desempaquetado no hay redirección (2026-12-29). Si SPEC-015 empaqueta, debe verificar H-02; cualquier cambio de ruta exige volver a Borrador |
| R-02 | La constancia en `HKCU` se pierde o se borra y el sistema lo trata como primer arranque | Baja | Medio: se crea una carpeta vacía sin aviso | Se documenta; no borra datos; si la carpeta existe, no se crea nada |
| R-03 | `HKCU` no es legible y se pide decisión de usuario sin motivo | Baja | Bajo | Tratado como constancia existente (plan §5.1); aviso de CA-18 |
| R-04 | El evento `LOG_WRITE_FAILURE` no puede escribirse si el disco falla | **Resuelto** | Medio | PQ-06: el fallo no se escribe en disco; se avisa en la barra superior; RF-06 revisado |
| R-05 | El arranque en 5 s (RNF-01) no se cumple en el equipo de referencia o no se puede medir de forma repetible | Media | Medio | Medición real en C-06; no se declara cumplido sin registro |
| R-06 | La redacción por patrones deja pasar secretos con formato no previsto o marca falsos positivos | Media | Alto | Patrones revisados en cada spec con credenciales; pruebas con valores ficticios; la protección principal es no escribir secretos |
| R-07 | Cambios de versión de Windows App SDK 2.7.x o .NET 10.0.x rompen la compilación | Media | Medio | CPM con versiones fijas; `global.json` con `latestPatch`; actualizaciones solo con confirmación |
| R-08 | La versión mínima Windows 11 25H2 queda sin soporte en octubre de 2027 | Cierta | Medio | Revisar la versión mínima en la siguiente spec de distribución (SPEC-015) |
| R-09 | El mutex no cubre varias sesiones de la misma cuenta (RDP) | Baja | Bajo | H-06 verificada en T-010 (2026-12-26): `Local\` se limita a la sesión; se acepta que una sesión RDP tenga su propia instancia |
| R-10 | La prueba de dos procesos es inestable en CI | Media | Bajo | Timeout explícito; repetición; se separa como prueba de integración lenta |
| R-11 | La app desempaquetada requiere runtime de Windows App SDK y Visual C++ Redistributable instalados | Alta en equipos nuevos | Medio | Requisito documentado (plan §6.3); en el equipo de desarrollo `Microsoft.WindowsAppRuntime.2` 2.7.2.0 ya estaba instalado (2026-12-29) y el host arrancó; instalación encadenada en SPEC-015 |
| R-12 | Las pruebas de ruta con acentos usan una carpeta simulada y no el perfil real | Media | Bajo | Perfil real solo con consentimiento (PQ-09) |
| R-13 | CA-07 exige la primera instancia «oculta» y ese estado depende de SPEC-014 | Alta | Bajo | PQ-07 |
| R-14 | La documentación de .NET no garantiza explícitamente que `File.Move(overwrite: true)` sea atómico en NTFS (H-05) | Baja | Medio | Archivo temporal en la misma carpeta y volumen; la atomicidad del renombrado NTFS es una propiedad del sistema de archivos. Si se exige garantía contractual, proponer `ReplaceFile` con aprobación |

---

## 6. Registro de verificación pendiente

Las comprobaciones manuales siguientes están **pendientes** a la fecha de este documento y **no se declaran cumplidas**. La verificación de host de T-017 a T-021 que sí se ejecutó consta en la sección 6.1 y en `plan.md` §8.3. Las pruebas automatizadas de T-001 a T-021 están en verde el 2026-12-30: 54 en `UPlay.Application.Tests`, 132 en `UPlay.Infrastructure.Tests` y 55 en `UPlay.App.Tests` (241 en total), incluidas las correcciones de auditoría.

| Criterio / requisito | Verificación | Tarea o vía | Estado |
|---|---|---|---|
| CA-01 (host) / CA-16 (host) | Carpeta de datos en la ruta real `%LOCALAPPDATA%\GAME HUB`, sin redirección; constancia en HKCU | T-018 (verificación de host) | **Verificada el 2026-12-29** (sección 6.1) |
| CA-09 | Siete secciones de navegación en la ventana | T-017 (U del ViewModel, 7 pruebas en verde) y C-06 (Mh visual) | U en verde; Mh visual pendiente |
| CA-10 | Captura de conexiones del proceso durante arranque, navegación y reposo | T-015 (A en verde: ausencia de `System.Net.*`) y C-06 (M) | Captura manual pendiente |
| CA-11 (host) | Versión visible en Configuración igual a `AppInfo.Version` | T-002/T-017/T-021 (U en verde) y C-06 (Mh) | U en verde; Mh visual pendiente |
| CA-12 (manual) | Revisión del idioma español | T-013/T-017 (escaneo XAML/C# y catálogo en verde) y C-06 (M) | Escaneo en verde; revisión manual pendiente |
| CA-13 | Tiempo hasta el primer fotograma en frío (5 repeticiones) | C-06 (M) y PQ-08 | Pendiente; umbral RNF-01: 5 s |
| CA-14 (red desactivada) | Arranque, siete secciones, guardado de configuración y exportación sin red | T-015 (A en verde) y C-06 (M) | Verificación manual pendiente |
| CA-17 (perfil real) | Prueba con perfil real con acentos | C-06 (M), solo con PQ-09 autorizado | Pendiente de PQ-09; la prueba con carpeta simulada está en verde (T-007) |
| CA-07 (manual) | Restaurar y enfocar la primera instancia minimizada; estado «oculto» | T-019 (Mh) y PQ-07 | **Minimizada verificada el 2026-12-29** (sección 6.1); estado oculto pendiente de PQ-07 |
| CA-08 (visual) | Aviso visual de error no controlado con dos opciones | T-014 (U en verde) y T-019 (Mh) | Lógica en verde; Mh visual pendiente |
| CA-18 (diálogo) | Diálogo de carpeta ausente y flujos «Localizar» / «Iniciar de cero» | T-006/T-009 (U/I en verde), T-020 (Mh) | Lógica y diálogo implementados; Mh pendiente (requiere mover o borrar la carpeta de datos real, con autorización) |
| CA-20 (flujo con selector) | Selector de carpeta, rechazo de la carpeta de datos y exportación desde Configuración | T-012/T-021 (U/I en verde) y Mh | U/I en verde; flujo visual con selector pendiente |
| RF-14 | Abrir carpetas de datos y registros con `explorer.exe` sin crearlas si faltan | T-021 (U en verde) y Mh | U en verde; Mh pendiente |
| RNF-02 | Escritura de configuración, registros y exportación no bloquean el hilo de interfaz más de 100 ms | T-004 (U de encolado) y C-06 (M en el host) | Sin medición registrada |

### 6.1 Verificación de host ejecutada (2026-12-29)

Entorno: Windows 11 26H2 (build 26300.10251 x64), .NET SDK 10.0.405, `Microsoft.WindowsAppRuntime.2` 2.7.2.0 x64/x86 ya instalado. No se incluyen rutas reales de usuario.

| Comprobación | Resultado | Evidencia |
|---|---|---|
| Compilación y pruebas | `UPlay.sln` compila con 0 errores y 0 advertencias; 221 pruebas en verde (51 + 118 + 52) | Ejecuciones del 2026-12-29 |
| T-017/T-018: primer arranque del host | `UPlay.App.exe` creó `config.json`, `logs\gamehub-000001.log` y `tmp\` en `%LOCALAPPDATA%\GAME HUB`; `HKCU\Software\GAME HUB` contiene `FirstRunUtc` y `LastKnownPath`; ninguna carpeta `Packages\...` de GAME HUB | Inspección del sistema de archivos y del registro; `plan.md` §8.3 |
| T-019: registro de arranque y cierre | `APP_START` con «GAME HUB 0.1.0 iniciado» y `APP_STOP` tras cerrar la ventana | `logs\gamehub-000001.log` |
| T-019 / CA-07 (minimizada) / H-04 | Segunda ejecución terminó con código 0; `SECOND_INSTANCE` se añadió al registro de la instancia principal; con la ventana minimizada, la primera ventana se restauró y pasó a primer plano | Inspección con `IsIconic` y `GetForegroundWindow`; registro del host |
| Pendiente | Aviso visual de error (CA-08), diálogo de carpeta ausente (CA-18/T-020), página Configuración (CA-11/CA-20/T-021), siete secciones visibles (CA-09), idioma (CA-12), CA-10/CA-14/C-13/CA-17/RNF-02 | C-06 (T-022) y Mh de T-019/T-020/T-021 |

### 6.2 Correcciones de auditoría (2026-12-30)

Auditoría independiente con el perfil `auditor` (solo lectura): 0 hallazgos críticos, 0 altos, 8 medios (M-01 a M-08) y 18 bajos (B-01 a B-18). Se aplicaron los 8 medios y el tiempo máximo del hilo propietario del mutex (B-01); el resto de bajas queda como observación admitida. Detalle completo en `tasks.md` (notas de cierre, 2026-12-30) y en `plan.md` (§4, §5.2, §5.3, §5.4, §7).

| ID | Corrección | Evidencia |
|---|---|---|
| M-01 | Volcado acotado de la cola de registro en rutas terminales (`LogWriter.TryFlush`, `App.OnAppDomainUnhandledException`, `TryShowMinimalStartupFailure`) y liberación de servicios antes de salir | `LogWriterTests.TryFlush_WritesQueuedEntryBeforeReturning` |
| M-02 | Límite de 64 KB por entrada de registro con truncado UTF-8 y marcador `[TRUNCADO]` | `RotacionTests` (entrada sobredimensionada y límite por archivo) |
| M-03 | E/S de configuración, arranque, paquete, exportación y composición del host fuera del hilo de interfaz (`Task.Run`) | Pruebas existentes en verde; RNF-02 sigue pendiente de medición en C-06 |
| M-04 | Ninguna ruta de escritura recrea la carpeta de datos o `logs\`; el exportador rechaza si falta la carpeta de datos (CA-18) | `LogWriterTests`, `JsonConfigStoreTests`, `DiagnosticsPackageBuilderTests`, `ExportacionAtomicaTests` |
| M-05 | `IConfigStore.ReadSchemaVersionAsync` de solo lectura; `config.json` no se crea, copia, restaura ni modifica al exportar; versión desconocida se muestra como `desconocida` | `JsonConfigStoreTests`, `DiagnosticsPackageBuilderTests`, `PaqueteDiagnosticosTests`, `ExportacionAtomicaTests` |
| M-06 | La segunda instancia no inspecciona ni registra datos; `FallbackInstanceGuard` cubre el fallo de la API de instancia de Windows App SDK antes de crear servicios/ventana | `StartupServiceTests`, `StartupServiceIntegracionTests`, `FallbackInstanceGuardTests` |
| M-07 | `CoWaitForMultipleObjects` con `uint`; redirección acotada a 5 s; handle del evento solo se cierra si la redirección terminó; espera máxima de 10 s en el hilo del mutex (B-01) | Revisión de `SingleInstance`, `NativeMethods` y `MutexInstanceCoordinator`; compilación en verde |
| M-08 | Motivos de solo lectura del arranque salen solo de `UiText` (`DataFolderUnavailable`, `DataFolderUnreadable`, `DataFolderNotWritable`); nunca se expone `FailureReason` ni el tipo de excepción | `StartupServiceTests`, `UiTextTests` |

Verificación tras las correcciones (2026-12-30): `dotnet build UPlay.sln` con 0 errores y 0 advertencias; 54/54 en `UPlay.Application.Tests`, 132/132 en `UPlay.Infrastructure.Tests` y 55/55 en `UPlay.App.Tests` (241 en total). No se volvió a ejecutar el host ni se hicieron mediciones manuales; siguen pendientes C-06 y las Mh de interfaz, y no se movió ni borró la carpeta de datos real.

---

## 7. Seguridad y privacidad en el contexto

- La carpeta de datos es `%LOCALAPPDATA%\GAME HUB\`; la ruta real puede contener el nombre de la cuenta de Windows y no se copia en documentación ni en ejemplos.
- El paquete de diagnósticos sustituye las rutas por marcadores como `%LOCALAPPDATA%\GAME HUB` y no incluye `config.json` ni el nombre de la cuenta (`plan.md`, §7 y §5.4; `spec.md`, RF-08).
- No se escriben credenciales, claves, tokens ni contraseñas reales en el repositorio. Los ejemplos usan valores ficticios (`<STEAM_API_KEY>`, `0123456789ABCDEF0123456789ABCDEF`, `Bearer ficticio-token-123`).
- SPEC-001 no guarda credenciales y no usa red ni telemetría.
