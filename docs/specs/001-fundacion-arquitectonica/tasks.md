# Tareas — SPEC-001: Fundación de la aplicación

| Campo | Valor |
|---|---|
| Estado del plan | Plan aprobado (`plan.md`) el 2026-12-26 |
| Nivel de trabajo | C |
| Spec aprobada | 2026-12-26 |
| Plan aprobado por el usuario | Sí, 2026-12-26 |

> Documento preparado por `planner`. No aprueba nada. Las tareas de la sección 2 no dependen de preguntas abiertas. Las de la sección 4 **no tienen ID** porque dependen de PQ-01, PQ-02 o PQ-04 (`plan.md`, sección 12), y no se crean hasta que el usuario decida.

## 1. Convenciones

- **Agente responsable:** `implementer` para código y pruebas de cada tarea. `documenter` para documentación. `tester` ejecuta la batería de cada bloque y registra resultados. `code-reviewer` revisa al cierre de bloque. Desde 2026-12-31, equivalen a `documentation` y `quality-engineer` (`docs/workflow.md` §1 y §4); las menciones de esta spec que citan perfiles antiguos son históricas.
- **Límite de implementadores:** dos implementadores no modifican los mismos archivos a la vez. Las tareas de la fase 2 tienen archivos disjuntos.
- **Pruebas:** toda prueba se ejecuta y se registra. No se declara una prueba como superada si no se ha ejecutado (`docs/workflow.md`, sección 6).
- **Cada tarea** termina con el informe de cierre de `docs/workflow.md`, sección 8.

## 2. Tareas emitidas

Estado (2026-12-30): **T-001 a T-016 completadas** y **T-017 a T-021 implementadas** (ver notas de cierre). Build 0 errores/0 advertencias; 54 pruebas en `UPlay.Application.Tests`, 132 en `UPlay.Infrastructure.Tests` y 55 en `UPlay.App.Tests` en verde (241 en total), tras aplicar las correcciones de auditoría M-01 a M-08 (2026-12-30). El host se ejecutó de forma desempaquetada y se completó la verificación de T-018 (H-01, H-02 en modo desempaquetado y H-03); T-019 verificó arranque, cierre, segunda instancia y restauración/enfoque con la ventana minimizada (H-04 y CA-07 parcial). Implementación y revisión realizadas por el agente principal: los subagentes fallaron por un error del proveedor («OpenCode Go is active. Switch to an OpenCode Go model to keep going.») tras tres intentos. H-05 verificada parcialmente (ver `plan.md` §5.2 y riesgo R-14); H-06 verificada en T-010; lectura de HKLM sin elevación verificada en T-011 (`plan.md` §5.4, fuente 20). **T-017 a T-021 se emitieron el 2026-12-29 con confirmación del usuario** (equivalen a C-01 a C-05); la fase host añadió `Microsoft.WindowsAppSDK` 2.7.2 y `CommunityToolkit.Mvvm` 8.4.2 a `Directory.Packages.props` (previstos en `plan.md` §6.2); `Microsoft.WindowsAppRuntime.2` 2.7.2.0 ya estaba instalado y no fue necesaria una instalación (`plan.md` §6.3). **C-06 (T-022) sigue pendiente** de las verificaciones manuales y mediciones, y de PQ-07, PQ-08 y PQ-09. **Pendientes de Mh:** aviso visual de error (T-019), diálogo de carpeta ausente (T-020), página Configuración en la interfaz (T-021) y las comprobaciones visuales de CA-09/CA-11/CA-12.

| ID | Título | Dependencias | Agente | Pruebas (CA) |
|---|---|---|---|---|
| T-001 | Solución, SDK y gestión central de paquetes | Aprobación del plan | implementer | Build vacío (prueba de humo) |
| T-002 | Núcleo de aplicación: contratos, configuración y versión | T-001 | implementer | CA-11 (parte), CA-02 (modelo) |
| T-003 | Redactor de secretos | T-002 | implementer | CA-15 (parte), CA-06 (parte) |
| T-004 | Registro técnico: escritor asíncrono | T-002, T-003 | implementer | CA-04, CA-15 |
| T-005 | Registro técnico: rotación y límite total | T-004 | implementer | CA-05 |
| T-006 | Carpeta de datos: ruta, constancia y decisión de primer arranque | T-002 | implementer | CA-01 (parte), CA-18 (parte) |
| T-007 | Carpeta de datos: creación, permisos, sonda y ruta no ASCII | T-006 | implementer | CA-01, CA-16, CA-17 |
| T-008 | Configuración JSON: lectura, escritura atómica y copias | T-002, T-007 | implementer | CA-02, CA-03 |
| T-009 | Servicio de arranque sin interfaz | T-004, T-006, T-008, T-010 | implementer | CA-01, CA-03, CA-04, CA-18 (parte) |
| T-010 | Instancia única | T-002 | implementer | CA-07 (parte automatizada) |
| T-011 | Contenido del paquete de diagnósticos | T-003, T-004, T-006, T-007, T-008 | implementer | CA-06, CA-04 (`DIAG_EXPORT`) |
| T-012 | Exportación atómica con cancelación | T-011 | implementer | CA-20, CA-04 (`DIAG_EXPORT`, éxito) |
| T-013 | Textos centralizados en español | T-002 | implementer | CA-12 (parte automatizada) |
| T-014 | Manejo de excepciones no controladas (lógica) | T-003, T-004 | implementer | CA-08, CA-15, CA-04 (`UNHANDLED_EXCEPTION`) |
| T-015 | Pruebas de arquitectura y de ausencia de red | T-009, T-012 | implementer | CA-10 (parte), CA-14 (parte) |
| T-016 | Documento de contexto de nivel C (`context.md`) | Aprobación del plan | documenter | Revisión documental |
| T-017 | Host WinUI 3 (C-01) | T-001 a T-016, confirmación del usuario | implementer | CA-09 (U del ViewModel), CA-12 (escaneo XAML), CA-13 (base de medición) |
| T-018 | Verificación de la regla de ubicación en el host (C-02) | T-017 | implementer | H-01, H-02, H-03; cierre de CA-01 y CA-16 en el host |
| T-019 | Integración de arranque en el host (C-03) | T-017 | implementer | CA-07 (manual de enfoque), CA-08 (aviso visual), RF-10, RF-11 |
| T-020 | Diálogo de primer arranque con carpeta ausente (C-04) | T-019 | implementer | CA-18 (Mh) |
| T-021 | Página Configuración (C-05) | T-017 | implementer | CA-11 (Mh), CA-20 (flujo con selector), RF-14 |

**Notas de cierre (2026-12-29):**

- **T-009:** `StartupService` y `StartupOutcome` en `UPlay.Application/Arranque`; puerto `IDataFolderInitializer` con `Initialize()` e `Inspect()` (la consulta no crea nada). `LogFileSet.Initialize()` no crea `logs\`, y ninguna ruta de escritura crea la carpeta de datos ni la de registros: si faltan, el fallo se conserva en memoria (CA-18, M-04). La segunda instancia devuelve `StartupSecondInstance` sin inspeccionar, crear ni registrar nada; `SECOND_INSTANCE` lo registra la instancia principal al recibir la activación (M-06). Pruebas: 13 unitarias con dobles y 5 de integración (primer arranque, configuración dañada, carpeta eliminada, segunda instancia con y sin carpeta de datos).
- **T-011:** `DiagnosticsPackageBuilder` (sin dependencia de `IAppLog`) y `WindowsInfo` (solo lectura de HKLM). Los textos del paquete y de los mensajes de registro de arranque/exportación viven en `UiText`, por RF-13. La versión de esquema se lee con `IConfigStore.ReadSchemaVersionAsync` (solo lectura, M-05). Pruebas: 10 unitarias (incluidas versión desconocida y carpeta ausente) y pruebas de integración de CA-06 y de configuración corrupta intacta; `WindowsInfoTests` lee los valores reales sin elevar.
- **T-012:** `DiagnosticsExporter` con staging en `tmp\export-<guid>`, `.partial` y renombrado final; `DIAG_EXPORT` se registra una sola vez, solo tras completar el renombrado, con el nombre de la carpeta final y sin ruta absoluta. Rechaza la exportación si falta la carpeta de datos sin recrearla (M-04). Pruebas: 11 de integración (éxito, cancelación a mitad de copia, `IOException`, destino igual o dentro de la carpeta de datos, destino inexistente, destino sin permiso, colisión de nombre, token ya cancelado, constructores, carpeta de datos ausente y `config.json` corrupto sin modificar).
- **T-015:** `SinRedTests` (referencias `System.Net.*`/`System.Net.Http` ausentes en `UPlay.Application` y `UPlay.Infrastructure`) y `ReglasDependenciaTests` (dependencias entre proyectos y ausencia de WinUI/Windows App SDK en los proyectos de producción). Las referencias de ensamblado se comprueban con metadatos en tiempo de ejecución.
- **Resolución `DIAG_EXPORT`:** el constructor del paquete (T-011) no registra el evento; el exportador (T-012) lo registra una sola vez tras la exportación completa. Registrado en `plan.md` §5.4.
- **Revisión de código de la fase 3 y 4 (agente principal, 2026-12-29):** revisados `LogWriter`, `LogFileSet`, `JsonConfigStore`, `DataFolderInitializer`, `RegexSecretRedactor`, `UnhandledErrorHandler`, `StartupService`, `DiagnosticsPackageBuilder`, `DiagnosticsExporter`, `WindowsInfo` y sus pruebas. Sin hallazgos bloqueantes. Se corrigieron durante la revisión: textos visibles de arranque, paquete y exportación movidos a `UiText` (RF-13/CA-12), `StartupService` sin literales visibles fuera de `UiText`, pruebas de `DiagnosticsPackageBuilder`/`DiagnosticsExporter` ajustadas para no abrir el log en uso y para cumplir los analizadores de xUnit, y numeración de fuentes del Anexo A. Observaciones menores admitidas y documentadas: la validación del destino de exportación es léxica (no resuelve uniones o enlaces simbólicos). La observación sobre `DiagnosticsPackageBuilder` usando `IConfigStore.LoadAsync` quedó **resuelta** con la corrección de auditoría M-05 (2026-12-30): ahora usa `IConfigStore.ReadSchemaVersionAsync`, de solo lectura, sin crear ni restaurar configuración. El revisor independiente `code-reviewer` no pudo ejecutarse por el error del proveedor.
- **T-017 (2026-12-29):** creado `src/UPlay.App` con TFM `net10.0-windows10.0.26100.0`, `TargetPlatformMinVersion` `10.0.26100.0`, `WindowsPackageType=None`, `WindowsAppSDKSelfContained=false`, auto-inicialización del Bootstrapper y manifiesto con `maxversiontested 10.0.26200.0`; el mínimo build 26200 se comprueba en ejecución (`WindowsCompatibility.MinimumBuild`). Proyectos `UPlay.App` y `UPlay.App.Tests` añadidos a `UPlay.sln`. Ventana con `NavigationView` de siete secciones, ViewModel de navegación con `CommunityToolkit.Mvvm`, marcadores en seis secciones y página Configuración. Escaneo de textos XAML/C# contra `UiText` en verde. CA-09 y CA-12 tienen la parte automatizada en verde; Mh visual pendiente.
- **T-018 (2026-12-29, verificada):** al ejecutar el host se crearon `config.json`, `logs\gamehub-000001.log` y `tmp\` en `%LOCALAPPDATA%\GAME HUB`; la ruta devuelta por `Environment.GetFolderPath(LocalApplicationData)` fue la ruta real y no hubo redirección a `Packages\...` (H-01/H-02 en modo desempaquetado). `HKCU\Software\GAME HUB` recibió `FirstRunUtc` y `LastKnownPath` y se leyó en esa clave (H-03). Evidencia en `plan.md` §8.3 y `context.md` §6.1.
- **T-019 (2026-12-29, implementada; Mh del aviso de error pendiente):** composición manual en `Hosting/AppServices.cs`; `StartupService.RunAsync` en el host; instancia única con `AppInstance` y redirección de activación (respaldo con `FallbackInstanceGuard` documentado en las correcciones de auditoría M-06); `SECOND_INSTANCE` lo registra la instancia principal al recibir la activación redirigida (evita compartir el archivo de registro abierto); manejadores de `Application.UnhandledException`, `AppDomain.UnhandledException` y `TaskScheduler.UnobservedTaskException`; `ContentDialog` de error con dos opciones y exportación de diagnósticos; aviso mínimo con `MessageBox` si falla antes de crear la ventana; cierre controlado con `APP_STOP`. Verificación de host: `APP_START` y `APP_STOP` presentes; segunda instancia con código 0; con la ventana minimizada se restauró y pasó a primer plano; H-04 y CA-07 (minimizada) verificadas. El estado oculto sigue pendiente de PQ-07 y el aviso visual de error no se ha verificado manualmente.
- **T-020 (2026-12-29, implementada; Mh pendiente):** diálogo de primer arranque con `StartupNeedsUserDecision`: «Localizar la carpeta anterior» muestra `LastKnownPath`, abre la carpeta padre con `explorer.exe` y `ArgumentList` y ofrece «Reintentar» e «Iniciar de cero»; «Iniciar de cero» crea la carpeta esperada sin borrar nada. `StartupService` no crea datos antes de la decisión (cubierto por T-006/T-009). No se ejecutó el Mh del diálogo para no mover ni borrar la carpeta de datos real; pendiente de autorización del usuario.
- **T-021 (2026-12-29, implementada; Mh pendiente):** página `Vistas/SettingsPage` y `SettingsViewModel`: nombre y versión (`AppInfo.Version`), apertura de carpetas de datos y registros con `explorer.exe`/`ArgumentList` sin crear carpetas ausentes, y «Exportar diagnósticos» con selector `Microsoft.Windows.Storage.Pickers.FolderPicker`, rechazo de la carpeta de datos y llamada a `DiagnosticsExporter`. Pruebas unitarias de ViewModel, guardia de destino y textos en verde; comprobación visual y flujo real con selector pendientes de Mh.
- **Revisión de código de la fase host (agente principal, 2026-12-29):** revisados `App.xaml.cs`, `Program.cs`, `Hosting/*`, `ViewModels/*`, `Vistas/*`, `MainWindow.*` y sus pruebas; sin hallazgos bloqueantes. Se corrigió el registro de `SECOND_INSTANCE` para que lo haga la instancia principal y no una segunda instancia que colisionaría con el archivo de registro abierto; se aisló la decisión en `SecondInstanceLogGate` con pruebas. Textos visibles nuevos en `UiText`; `EscaneoTextosTests` ampliado solo con literales técnicos (nombres de DLL, puntos de entrada Win32 y clave de instancia).
- **Correcciones de auditoría M-01 a M-08 (2026-12-30):** auditoría independiente (`auditor`) con 0 críticos, 0 altos, 8 medios y 18 bajos. Se aplicaron los 8 medios y se acotó el tiempo de espera del hilo propietario del mutex (B-01); las demás bajas quedan como observaciones admitidas. Detalle por hallazgo:
  - **M-01 (registro en ruta terminal):** `LogWriter.TryFlush(TimeSpan)` con espera acotada; `App.OnAppDomainUnhandledException` y `TryShowMinimalStartupFailure` vacían la cola (500 ms) y liberan servicios antes de salir. No se escribe `UNHANDLED_EXCEPTION` a un archivo si el registro falla (PQ-06). Prueba: `TryFlush_WritesQueuedEntryBeforeReturning`.
  - **M-02 (entradas de registro ilimitadas):** `LogLimits.MaxEntryBytes` (64 KB por entrada en producción, constante) y truncado UTF-8 con marcador `[TRUNCADO]`; pruebas de entrada sobredimensionada y de límite por archivo en `RotacionTests`.
  - **M-03 (E/S síncrona en el hilo de interfaz):** `Task.Run` en `JsonConfigStore` (carga, guardado, lectura de esquema), `StartupService.RunAsync`, `DiagnosticsExporter.ExportAsync`, `DiagnosticsPackageBuilder.BuildAsync`, `AppServices.CreateDefault` en el host y `Directory.CreateDirectory` de «Iniciar de cero». Las pruebas existentes siguen en verde; la medición de RNF-02 sigue pendiente en C-06.
  - **M-04 (recreación de carpeta eliminada, CA-18):** `LogWriter`/`LogFileSet`, `JsonConfigStore`, `DiagnosticsPackageBuilder` y `DiagnosticsExporter` no crean la carpeta de datos ni `logs\`; el exportador rechaza con `DataFolderMissingReason` antes de staging. Pruebas: registro sin `logs\`, configuración sin raíz, paquete y exportación con carpeta ausente.
  - **M-05 (exportación muta configuración):** nuevo `IConfigStore.ReadSchemaVersionAsync` de solo lectura (sin crear, copiar, restaurar ni modificar); el resumen muestra `desconocida` si falta el archivo, está dañado o la versión es desconocida. Pruebas: bytes de `config.json` intactos y sin copias al construir/exportar con configuración corrupta.
  - **M-06 (segunda instancia escribe o inspecciona datos):** `StartupService.HandleSecondInstance` ya no llama a `Inspect()` ni registra; nueva `FallbackInstanceGuard` en el host si la API de instancia de Windows App SDK falla (mutex + evento por SID; la secundaria sale antes de crear servicios/ventana y la principal restaura/enfoca y registra `SECOND_INSTANCE`). Pruebas: `StartupServiceTests`, `StartupServiceIntegracionTests` y `FallbackInstanceGuardTests`.
  - **M-07 (esperas y handles sin cota):** `NativeMethods.CoWaitForMultipleObjects` con `uint handleCount`; redirección con tiempo máximo de 5 s y espera acotada sin evento; el handle del evento solo se cierra cuando la tarea de redirección terminó; `MutexInstanceCoordinator.ExecuteOnOwnerThread` con espera máxima de 10 s (B-01).
  - **M-08 (textos técnicos en la interfaz):** `StartupService` convierte `DataFolderStatus` en textos de `UiText` (`DataFolderUnavailable`, `DataFolderUnreadable`, `DataFolderNotWritable`) y nunca expone `FailureReason` ni tipos de excepción; pruebas de los tres casos en `StartupServiceTests` y claves en `UiTextTests`.
  - **Verificación (2026-12-30):** `dotnet build UPlay.sln` con 0 errores y 0 advertencias; 54/54 en `UPlay.Application.Tests`, 132/132 en `UPlay.Infrastructure.Tests` y 55/55 en `UPlay.App.Tests` (241 en total). No se ejecutó de nuevo el host; las Mh de interfaz y C-06 siguen pendientes.

### T-001 — Solución, SDK y gestión central de paquetes

- **Objetivo:** crear la base del repositorio de código, sin proyectos vacíos.
- **Archivos previstos (crear):** `UPlay.sln`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`.
- **Contenido:**
  - `global.json`: SDK `10.0.405`, `rollForward` `latestPatch` (`plan.md`, §3 y §6.1).
  - `Directory.Build.props`: TFM `net10.0-windows`, `Nullable` habilitado, `ImplicitUsings` habilitado, advertencias tratadas como errores.
  - `Directory.Packages.props`: CPM con `xunit.v3` **4.0.4** y `Microsoft.NET.Test.Sdk` **18.13.0**. No se añade `Microsoft.WindowsAppSDK` ni `CommunityToolkit.Mvvm` aquí; van en la sección 4 (condicionadas).
  - `UPlay.sln` sin proyectos todavía (se añaden en T-002).
- **Pruebas:** la ejecución de `dotnet --version` dentro del repositorio devuelve `10.0.405`. `dotnet --list-sdks` lo muestra instalado.
- **Verificación pendiente:** el TFM `net10.0-windows` sin versión de plataforma debe compilar. Si el SDK exige versión (`net10.0-windows10.0.x.y`), se registra en `plan.md`, sección 6.1, y se propone el valor. No se inventa. Se confirma con la documentación de plantillas de proyecto de WinUI 3 (`plan.md`, §6.1, pendiente).
- **Criterio de finalización:** los tres archivos existen; `global.json` fija `10.0.405`; `Directory.Packages.props` contiene exactamente las dos versiones indicadas; `dotnet build` de la solución vacía termina sin errores; la comprobación de TFM queda registrada.

### T-002 — Núcleo de aplicación: contratos, configuración y versión

- **Objetivo:** definir los contratos de `plan.md`, sección 4, y los modelos de configuración, sin implementación de E/S.
- **Dependencias:** T-001.
- **Archivos previstos (crear):**
  - `src/UPlay.Application/UPlay.Application.csproj`
  - `src/UPlay.Application/Configuracion/AppConfig.cs`, `ConfigLoadResult.cs`
  - `src/UPlay.Application/Puertos/*.cs`: `IConfigStore`, `IDataFolderLocator`, `IFirstRunStore`, `IAppLog`, `ISecretRedactor`, `IInstanceCoordinator`, `IDiagnosticsExporter`, `IWindowsInfo`
  - `src/UPlay.Application/Eventos/AppEventCode.cs` (ocho códigos de RF-06; `LOG_WRITE_FAILURE` eliminado por PQ-06)
  - `src/UPlay.Application/AppInfo.cs` (nombre «GAME HUB», versión `0.1.0` propuesta, con versión leída del ensamblado)
  - `tests/UPlay.Application.Tests/UPlay.Application.Tests.csproj`
  - `tests/UPlay.Application.Tests/AppInfoTests.cs`, `Configuracion/AppConfigTests.cs`
  - `UPlay.sln` (añadir proyectos)
- **Pruebas (U):** valores por defecto de `AppConfig` (`SchemaVersion = 1`, `Settings` vacío). `AppInfo.Version` coincide con la versión del ensamblado (CA-11, parte).
- **Criterio de finalización:** los contratos compilan; las pruebas U pasan; `UPlay.Application` no referencia proyectos de infraestructura ni de interfaz (comprobación con `dotnet list reference`, registrada).

### T-003 — Redactor de secretos

- **Objetivo:** implementar `RegexSecretRedactor` con los patrones S-1 a S-5 de `plan.md`, sección 7.
- **Dependencias:** T-002.
- **Archivos previstos (crear):**
  - `src/UPlay.Infrastructure/UPlay.Infrastructure.csproj`
  - `src/UPlay.Infrastructure/Seguridad/RegexSecretRedactor.cs`
  - `tests/UPlay.Infrastructure.Tests/UPlay.Infrastructure.Tests.csproj`
  - `tests/UPlay.Infrastructure.Tests/Seguridad/RedactorTests.cs`
  - `UPlay.sln` (añadir proyectos)
- **Pruebas (U):** cada patrón con valores ficticios (`0123456789ABCDEF0123456789ABCDEF`, `Bearer ficticio-token-123`, un JWT ficticio, `password=ficticia`). Marcadores como `<STEAM_API_KEY>` no se redactan. Texto sin secretos no cambia. Pruebas de falsos positivos sobre textos normales en español (CA-15, parte).
- **Criterio de finalización:** las pruebas pasan; los patrones están documentados en el código con una línea por patrón; la lista de patrones coincide con `plan.md`, sección 7.

### T-004 — Registro técnico: escritor asíncrono

- **Objetivo:** escribir entradas con formato, `seq` global, UTC y redacción, sin bloquear el hilo llamante. Sin rotación (la rotación es T-005).
- **Dependencias:** T-002, T-003.
- **Archivos previstos (crear):**
  - `src/UPlay.Infrastructure/Registro/LogWriter.cs`
  - `tests/UPlay.Infrastructure.Tests/Registro/LogWriterTests.cs`
  - `tests/UPlay.Infrastructure.Tests/Registro/EventosObligatoriosTests.cs` (empieza con un caso por código de RF-06)
- **Contenido:**
  - Cola con `Channel<T>` y un hilo de fondo. `Write` devuelve sin esperar la E/S.
  - Formato de `plan.md`, sección 5.3. Escape de saltos de línea. Redacción antes de escribir.
  - `seq` continúa desde el último de `logs\gamehub-000001.log`.
  - Fallo de escritura (PQ-06, resuelto): no lanza excepción; el fallo se guarda en memoria para que la interfaz muestre el aviso de la barra superior. No se escribe ningún evento en disco.
- **Pruebas (I/U):**
  - Por cada uno de los ocho códigos de RF-06: entrada con nivel, UTC y `seq` (CA-04).
  - Fallo de escritura (PQ-06): no lanza excepción y deja constancia en memoria para el aviso; no aparece `LOG_WRITE_FAILURE`.
  - Secreto ficticio en el mensaje y en el texto de una excepción: no aparece en el archivo (CA-15).
  - Carrera: 8 hilos × 500 entradas. Ninguna pérdida y `seq` estrictamente creciente.
  - Latencia: `Write` no bloquea más de 5 ms en la prueba de encolado (la medición real del host queda en C-06).
- **Criterio de finalización:** las pruebas pasan; ningún `Write` lanza excepción por fallo de disco; el archivo cumple el formato de `plan.md`, sección 5.3.

### T-005 — Registro técnico: rotación y límite total

- **Objetivo:** rotar por tamaño y borrar el archivo más antiguo al superar el límite (RF-07, CA-05).
- **Dependencias:** T-004.
- **Archivos previstos (crear/modificar):**
  - `src/UPlay.Infrastructure/Registro/LogFileSet.cs` (crear)
  - `src/UPlay.Infrastructure/Registro/LogWriter.cs` (modificar: integrar rotación)
  - `tests/UPlay.Infrastructure.Tests/Registro/RotacionTests.cs` (crear)
- **Contenido:** constantes de producción `2 MB` por archivo y `5` archivos. Un constructor con límites para pruebas (`LogLimits`, B-03: solo en pruebas). Al crear un archivo nuevo se escribe `LOG_ROTATION`. El archivo activo nunca se borra.
- **Pruebas (I):**
  - Con límite de prueba (2 KB × 3 archivos): al superar el límite se borra el archivo más antiguo por número de secuencia; el activo permanece; la sesión sigue escribiendo.
  - `LOG_ROTATION` aparece en el archivo nuevo.
  - Reinicio: se reanuda la numeración y no se borran archivos que no correspondan.
  - Los valores de producción son los de RF-07 (prueba de constante).
- **Criterio de finalización:** CA-05 en verde; la constante de producción no cambia por configuración del usuario (no hay API pública para cambiarla, B-03).

### T-006 — Carpeta de datos: ruta, constancia y decisión de primer arranque

- **Objetivo:** ruta de la carpeta de datos, constancia de arranque en HKCU y la tabla de decisión de `plan.md`, sección 5.1 (CA-01 y CA-18, parte lógica).
- **Dependencias:** T-002.
- **Archivos previstos (crear):**
  - `src/UPlay.Infrastructure/Datos/DataFolderLocator.cs`
  - `src/UPlay.Infrastructure/Datos/RegistryFirstRunStore.cs`
  - `src/UPlay.Application/Arranque/DataFolderDecision.cs`
  - `tests/UPlay.Application.Tests/Arranque/DataFolderDecisionTests.cs`
  - `tests/UPlay.Infrastructure.Tests/Datos/RegistroConstanciaTests.cs`
- **Contenido:**
  - `DataFolderLocator`: ruta = `Environment.GetFolderPath(LocalApplicationData)` + `GAME HUB`. Sin concatenación manual de variables de entorno.
  - `RegistryFirstRunStore`: lee y escribe `HKCU\Software\GAME HUB` con valores `FirstRunUtc` y `LastKnownPath`. La clave raíz es inyectable (en pruebas se usa `HKCU\Software\GAME HUB-Tests`). Si la lectura falla, lanza `FirstRunStoreUnavailableException`.
  - `DataFolderDecision.Decide` con la tabla de `plan.md`, §5.1. Función pura.
- **Pruebas:**
  - U: las cinco filas de la tabla de `plan.md`, §5.1, incluido el caso de registro ilegible.
  - I: escritura y lectura de la constancia en la clave de prueba; la clave de prueba se borra al terminar (es una clave creada por la propia prueba).
- **Criterio de finalización:** tabla completa cubierta; la constancia no contiene datos sensibles; la ruta de producción no depende de la cuenta concreta.

### T-007 — Carpeta de datos: creación, permisos, sonda y ruta no ASCII

- **Objetivo:** crear la carpeta y sus subcarpetas, comprobar que es escribible y obtener el estado para RF-08. Verificar permisos heredados (RNF-06) y rutas no ASCII (CA-17).
- **Dependencias:** T-006.
- **Archivos previstos (crear):**
  - `src/UPlay.Infrastructure/Datos/DataFolderInitializer.cs`
  - `tests/UPlay.Infrastructure.Tests/Datos/PrimerArranqueTests.cs` (parte de directorios)
  - `tests/UPlay.Infrastructure.Tests/Datos/PermisosTests.cs`
  - `tests/UPlay.Infrastructure.Tests/Datos/RutaNoAsciiTests.cs`
- **Contenido:**
  - `Directory.CreateDirectory` para la carpeta, `logs\` y `tmp\`. Sin `SetAccessControl`.
  - Sonda: crear y borrar `.probe-gamehub` (único archivo de prueba). Resultado: existe, legible, escribible.
  - Estado para RF-08 con marcadores `%LOCALAPPDATA%\GAME HUB`.
- **Pruebas:**
  - I (CA-16): tras crear la carpeta en una carpeta temporal bajo el perfil de prueba, `AreAccessRulesProtected` es falso y las reglas coinciden con las del directorio padre. Se comparan identidades y derechos.
  - I (CA-17): base inyectada con acentos y eñe (`Usuário-Ñandú`): la carpeta se crea, se escriben configuración y registro y se leen.
  - I (CA-01, parte): carpeta inexistente con `DataFolderAction.CreateNew` crea carpeta, `logs\` y `tmp\`.
- **Nota:** las pruebas de permisos usan APIs de `System.IO.FileSystem.AccessControl` del runtime de escritorio de Windows. **Verificar** en la documentación oficial que no requieren paquete NuGet adicional antes de añadir ninguno (`plan.md`, §6.2).
- **Criterio de finalización:** CA-16 y CA-17 en verde; la sonda no deja archivos residuales (registrado en la prueba).

### T-008 — Configuración JSON: lectura, escritura atómica y copias

- **Objetivo:** `JsonConfigStore` según `plan.md`, sección 5.2 (CA-02 y CA-03).
- **Dependencias:** T-002, T-007.
- **Archivos previstos (crear):**
  - `src/UPlay.Infrastructure/Configuracion/JsonConfigStore.cs`
  - `tests/UPlay.Infrastructure.Tests/Configuracion/JsonConfigStoreTests.cs`
  - `tests/UPlay.Infrastructure.Tests/Configuracion/EscrituraAtomicaTests.cs`
- **Contenido:**
  - Lectura: límite de 1 MB, UTF-8, `schemaVersion` entero `== 1`. Cualquier otro caso → `ConfigRestoredDefault` con `Corrupt` o `UnknownSchemaVersion` o `TooLarge`.
  - Copia del original a `config.json.corrupt-<UTC>.bak` antes de escribir la predeterminada. La copia no se elimina.
  - Escritura atómica: `config.json.tmp` → `File.Move(overwrite: true)`. Se borra un `config.json.tmp` huérfano al arrancar.
  - `settings` y propiedades raíz desconocidas se conservan al guardar.
- **Pruebas:**
  - I (CA-02): guardar `settings` con valores ficticios, reinstanciar el almacén y leer: los valores se restauran.
  - I (CA-03): archivo corrupto, `schemaVersion: 2`, archivo vacío, archivo de 1 MB + 1 byte, `schemaVersion` ausente: en todos los casos se restaura la predeterminada, se conserva la copia y el resultado indica el problema.
  - I (atomicidad): simulación de fallo entre escritura y reemplazo (tmp dejado a medias). `config.json` original intacto.
  - Verificar **H-05** (`File.Move` con `overwrite` atómico en NTFS) con la documentación oficial de .NET antes de cerrar la tarea. Si no se confirma, la tarea se registra como riesgo y se propone al usuario la alternativa de respaldo previo (sin cambio de alcance).
- **Criterio de finalización:** CA-02 y CA-03 en verde; H-05 verificada o registrada; ninguna copia se borra en las pruebas.

### T-009 — Servicio de arranque sin interfaz

- **Objetivo:** orquestar el arranque de CU-01 y CU-02 sin WinUI, con el orden exacto de la spec: primero la instancia única, luego la carpeta de datos, la configuración y el registro (CA-01, CA-03, CA-04, CA-18).
- **Dependencias:** T-004, T-006, T-008, T-010.
- **Archivos previstos (crear):**
  - `src/UPlay.Application/Arranque/StartupService.cs`
  - `src/UPlay.Application/Arranque/StartupOutcome.cs`
  - `tests/UPlay.Application.Tests/Arranque/StartupServiceTests.cs`
  - `tests/UPlay.Infrastructure.Tests/Arranque/StartupServiceIntegracionTests.cs`
- **Contenido:**
  - Paso 1: `IInstanceCoordinator.TryBecomePrimary`. Si no es primera instancia, registra `SECOND_INSTANCE` **solo si la carpeta es escribible** y devuelve `StartupSecondInstance` sin tocar datos (RF-10, CU-04).
  - Paso 2: `DataFolderDecision`. `CreateNew` → crear carpeta. `AskUser` → devolver `StartupNeedsUserDecision` sin crear nada. `Ready` → continuar.
  - Paso 3: `IConfigStore.LoadAsync`. Si hubo copia, `CONFIG_CORRUPT` y `CONFIG_BACKUP`.
  - Paso 4: `APP_START` con versión (RF-06).
  - Carpeta no escribible: `StartupReadOnly` con motivo (sección 8 de la spec).
- **Pruebas:**
  - U (con fakes): secuencia de pasos, decisión por caso, eventos registrados, segunda instancia sin escritura.
  - I (CA-01, CA-03, CA-04): primer arranque con carpeta inexistente; arranque con configuración dañada; `APP_START`, `CONFIG_CORRUPT`, `CONFIG_BACKUP`, `SECOND_INSTANCE` en el registro real.
  - I (CA-18, parte): carpeta eliminada tras un arranque anterior (constancia presente) → `StartupNeedsUserDecision`, sin archivos nuevos.
- **Criterio de finalización:** las pruebas pasan; no se escribe ningún dato en el caso de segunda instancia; el orden de pasos está cubierto por prueba.

### T-010 — Instancia única

- **Objetivo:** garantizar una sola primera instancia por cuenta (`plan.md`, §7, RF-10).
- **Dependencias:** T-002.
- **Archivos previstos (crear):**
  - `src/UPlay.Infrastructure/Instancia/MutexInstanceCoordinator.cs`
  - `tests/UPlay.Infrastructure.Tests/Instancia/InstanciaUnicaTests.cs`
- **Contenido:** mutex nombrado `Local\UPlay.GameHub.<SHA-256 del SID>`. `TryBecomePrimary` devuelve `true` solo para quien adquiere el mutex. `Dispose` libera el mutex y lo cierra.
- **Pruebas:**
  - I (CA-07, parte automatizada): dos procesos de prueba (lanzados desde `UPlay.Infrastructure.Tests` con un argumento de rol). El segundo no adquiere el mutex y termina sin crear archivos en la carpeta de datos temporal.
  - U: el nombre se deriva del SID de forma estable y no contiene el SID.
- **H-06 verificada (2026-12-26):** el ámbito del mutex es `Local\` (sesión de Windows) según Microsoft Learn, *Kernel object namespaces* (https://learn.microsoft.com/en-us/windows/win32/termserv/kernel-object-namespaces). Registrado en `plan.md`, §7 y `context.md`. No se cambia el alcance sin aprobación.
- **Criterio de finalización:** la prueba de dos procesos pasa de forma repetible (3 ejecuciones seguidas); H-06 registrada.

### T-011 — Contenido del paquete de diagnósticos

- **Objetivo:** construir el contenido de `plan.md`, sección 5.4 en una carpeta temporal, sin ejecutar la copia al destino (eso es T-012).
- **Dependencias:** T-003, T-004, T-006, T-007, T-008.
- **Archivos previstos (crear):**
  - `src/UPlay.Application/Diagnosticos/DiagnosticsPackageBuilder.cs`
  - `src/UPlay.Infrastructure/Sistema/WindowsInfo.cs`
  - `tests/UPlay.Application.Tests/Diagnosticos/DiagnosticsPackageBuilderTests.cs`
  - `tests/UPlay.Infrastructure.Tests/Diagnosticos/PaqueteDiagnosticosTests.cs`
- **Contenido:**
  - `LEEME.txt`, `resumen.txt` (versión de la app, versión de Windows, versión de esquema de la configuración, estado de la carpeta con marcadores), `registros\` (copias de los registros, redactadas de nuevo).
  - `WindowsInfo` lee `CurrentBuild` y `DisplayVersion` del registro HKLM (solo lectura). **Verificar** en la documentación oficial que la lectura no requiere permisos elevados.
  - No se copia `config.json` ni ninguna copia de configuración. No aparece el nombre de la cuenta ni rutas absolutas.
- **Pruebas:**
  - I (CA-06): secretos ficticios inyectados en `config.json`, en los registros y en una excepción: ningún patrón S-1 a S-5 aparece en el paquete.
  - U: ningún archivo del paquete contiene `Environment.UserName` ni la ruta del perfil.
  - U: el paquete no contiene `config.json`.
  - I (CA-04, `DIAG_EXPORT`): el constructor no registra el evento; la exportación (T-012) lo registra una sola vez cuando el paquete queda completo (resolución registrada en `plan.md` §5.4).
- **Criterio de finalización:** CA-06 en verde con los tres orígenes de secretos; el contenido coincide con `plan.md`, sección 5.4.

### T-012 — Exportación atómica con cancelación

- **Objetivo:** copiar el paquete al destino sin dejar archivos parciales (CU-03, RF-08, CA-20).
- **Dependencias:** T-011.
- **Archivos previstos (crear):**
  - `src/UPlay.Infrastructure/Diagnosticos/DiagnosticsExporter.cs`
  - `tests/UPlay.Infrastructure.Tests/Diagnosticos/ExportacionAtomicaTests.cs`
- **Contenido:**
  - Staging en `tmp\export-<guid>` dentro de la carpeta de datos.
  - Copia al destino como `GAMEHUB-diagnostico-<UTC>.partial` y renombrado a la carpeta final. Si algo falla o se cancela, se borra el `.partial` y el staging.
  - Rechazo de destinos iguales o dentro de la carpeta de datos, y de destinos sin permiso de escritura.
  - Registra `DIAG_EXPORT` (nivel información) una sola vez, solo si el paquete queda completo tras el renombrado final, con el nombre de la carpeta final.
- **Pruebas (I):**
  - CA-20: cancelación a mitad de la copia → ni carpeta final ni `.partial`.
  - CA-20: `IOException` simulado en la escritura (disco lleno) → ni carpeta final ni `.partial`; el staging se borra.
  - Destino dentro de la carpeta de datos → rechazado sin crear nada.
  - Éxito → carpeta final con el contenido de T-011 y `DIAG_EXPORT` en el registro.
- **Criterio de finalización:** CA-20 y la prueba de `DIAG_EXPORT` en verde. Los archivos de prueba no quedan en el destino de las pruebas.

### T-013 — Textos centralizados en español

- **Objetivo:** un único punto de textos visibles (RF-13, RNF-08, CA-12, parte automatizada).
- **Dependencias:** T-002.
- **Archivos previstos (crear):**
  - `src/UPlay.Application/Textos/UiText.cs`
  - `tests/UPlay.Application.Tests/Textos/UiTextTests.cs`
- **Contenido:** clases o constantes agrupadas por pantalla y aviso. Ningún texto visible aparece fuera de `UiText` en la capa de aplicación. Los textos de los avisos del arranque y de la exportación salen de aquí.
- **Pruebas (U):** ninguna clave vacía; ningún valor duplicado injustificado; todos los textos usan el español (revisión manual posterior en C-06).
- **Criterio de finalización:** pruebas U en verde. El escaneo de XAML queda para C-01.

### T-014 — Manejo de excepciones no controladas (lógica)

- **Objetivo:** la lógica de RF-11 y CA-08, sin interfaz. El aviso visual lo añade C-03.
- **Dependencias:** T-003, T-004.
- **Archivos previstos (crear):**
  - `src/UPlay.Application/Errores/UnhandledErrorHandler.cs`
  - `tests/UPlay.Application.Tests/Errores/UnhandledErrorHandlerTests.cs`
- **Contenido:**
  - `Handle(exception)`: registra `UNHANDLED_EXCEPTION` (nivel error) con el mensaje y la pila redactados. Devuelve `ErrorDecision` con las dos opciones de RF-11: exportar diagnósticos o continuar.
  - No llama a `IConfigStore`: la configuración no cambia.
  - Si el registro no es escribible, la función no lanza excepción y devuelve el detalle para el aviso (sección 8 de la spec).
- **Pruebas (U):**
  - CA-08: excepción inyectada: se registra el evento; no se escribe configuración; la decisión ofrece las dos opciones.
  - CA-15: secreto ficticio en el texto de la excepción: el registro no lo contiene.
  - Registro no escribible: no lanza excepción y devuelve el detalle.
- **Criterio de finalización:** CA-08, CA-15 (parte) y `UNHANDLED_EXCEPTION` en verde.

### T-015 — Pruebas de arquitectura y de ausencia de red

- **Objetivo:** verificar de forma automatizada que SPEC-001 no abre conexiones y respeta las reglas de dependencias (`plan.md`, §2 y §8, CA-10, CA-14 parte).
- **Dependencias:** T-009, T-012.
- **Archivos previstos (crear):**
  - `tests/UPlay.Infrastructure.Tests/Arquitectura/SinRedTests.cs`
  - `tests/UPlay.Infrastructure.Tests/Arquitectura/ReglasDependenciaTests.cs`
- **Contenido:**
  - Leer las referencias de ensamblado de `UPlay.Application` y `UPlay.Infrastructure` (metadatos con `System.Reflection`). Falla si hay referencias a `System.Net.*` o a `System.Net.Http`.
  - Verificar que `UPlay.Application` no referencia `UPlay.Infrastructure` ni `UPlay.App`.
- **Pruebas (A):** las dos pruebas.
- **Criterio de finalización:** ambas pruebas en verde. Se registra que CA-10 y CA-14 necesitan además la verificación manual de C-06.

### T-016 — Documento de contexto de nivel C

- **Objetivo:** crear `docs/specs/001-fundacion-arquitectonica/context.md`, obligatorio en nivel C (`docs/workflow.md`, sección 2).
- **Dependencias:** aprobación del plan.
- **Archivos previstos (crear):** `docs/specs/001-fundacion-arquitectonica/context.md`.
- **Contenido:** decisiones confirmadas y pendientes (PQ-01 a PQ-09), hipótesis H-01 a H-06 con su estado, fuentes del Anexo A de `plan.md`, riesgos vigentes y el registro de verificación pendiente (CA-13, CA-14, CA-09, CA-10). No copia secretos ni rutas reales de usuario.
- **Pruebas:** revisión documental por `code-reviewer` o revisión del agente principal. Sin pruebas automatizadas.
- **Criterio de finalización:** el archivo existe; cada hipótesis tiene estado; no contiene datos personales reales ni credenciales.

### T-017 — Host WinUI 3 (C-01)

- **Objetivo:** crear el host WinUI 3 desempaquetado y la navegación de siete secciones (RF-01, RF-02, CU-02), con ViewModels y textos centralizados.
- **Dependencias:** T-001 a T-016; confirmación del usuario (2026-12-29).
- **Archivos previstos (crear/modificar):**
  - `Directory.Packages.props` (añadir `Microsoft.WindowsAppSDK` 2.7.2 y `CommunityToolkit.Mvvm` 8.4.2)
  - `src/UPlay.App/UPlay.App.csproj`, `App.xaml`, `App.xaml.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs`
  - `src/UPlay.App/Recursos/app.manifest`
  - `src/UPlay.App/ViewModels/**`, `src/UPlay.App/Vistas/**`
  - `tests/UPlay.App.Tests/UPlay.App.Tests.csproj` y pruebas de navegación/escaneo
  - `UPlay.sln` (añadir proyectos)
- **Contenido:** TFM y `TargetPlatformMinVersion` según PQ-04 (Windows 11 25H2, build 26200) una vez confirmada la compatibilidad de la plantilla; `WindowsPackageType=None` y auto-inicialización del Bootstrapper; `app.manifest` con DPI y versión máxima probada; `NavigationView` con Inicio, Biblioteca, Sugerencias para jugar, Descargas, Estadísticas, Plataformas y Configuración; marcadores en las seis secciones que no son Configuración; indicador de carga de CU-02; ViewModel de navegación con `CommunityToolkit.Mvvm`; ningún literal visible fuera de `UiText`.
- **Pruebas:** U del ViewModel de navegación (siete secciones en orden); escaneo de literales XAML y C# de interfaz (CA-12); base para medir el arranque (CA-13).
- **Criterio de finalización:** el proyecto compila con advertencias como errores; las pruebas del proyecto de host pasan; los textos visibles salen de `UiText`.

### T-018 — Verificación de la regla de ubicación en el host (C-02)

- **Objetivo:** comprobar en la app desempaquetada que `LocalApplicationData` devuelve la ruta real y que HKCU no se redirige (H-01, H-02, H-03).
- **Dependencias:** T-017.
- **Contenido:** prueba en el host que escribe en `LocalApplicationData` y en `HKCU\Software\GAME HUB` (clave de prueba), compara la ruta real con la devuelta y registra el resultado en `context.md` y `plan.md`. Si H-02 se confirmara en modo empaquetado, detenerse y proponer la decisión al usuario.
- **Pruebas:** verificación manual registrada con evidencia; cierra CA-01 y CA-16 en el host.
- **Criterio de finalización:** resultado de H-01, H-02 y H-03 registrado; ninguna ruta fuera de `%LOCALAPPDATA%\GAME HUB`.

### T-019 — Integración de arranque en el host (C-03)

- **Objetivo:** integrar `StartupService`, instancia única y manejo de errores en la aplicación WinUI 3 (RF-10, RF-11).
- **Dependencias:** T-017.
- **Contenido:** composición manual de dependencias en `App.xaml.cs`; llamada a `StartupService.RunAsync`; `AppInstance` con redirección de activación para restaurar y enfocar la primera ventana (H-04); manejadores de `Application.UnhandledException`, `AppDomain.UnhandledException` y `TaskScheduler.UnobservedTaskException` que llaman a `UnhandledErrorHandler`; aviso visual de error con las dos opciones; aviso mínimo si falla antes de crear la ventana; cierre controlado.
- **Pruebas:** Mh de CA-07 (enfoque de la primera ventana minimizada) y de CA-08 (aviso visual con dos opciones).
- **Criterio de finalización:** la app arranca con `StartupService`, una segunda instancia restaura y enfoca la primera, y un error no controlado muestra el aviso sin terminar el proceso.

### T-020 — Diálogo de primer arranque con carpeta ausente (C-04)

- **Objetivo:** mostrar el diálogo de CA-18 cuando existe constancia de arranque previo pero falta la carpeta de datos.
- **Dependencias:** T-019; PQ-02 resuelta.
- **Contenido:** diálogo con las dos acciones de PQ-02: «Localizar la carpeta anterior» (mostrar `LastKnownPath`, abrir la carpeta padre en el Explorador y ofrecer «Reintentar») e «Iniciar de cero» (crear la carpeta vacía en la ruta esperada sin borrar nada). Si se reintenta con la carpeta restaurada, continuar el arranque.
- **Pruebas:** Mh de CA-18 (sin archivos creados antes de la decisión; «Iniciar de cero» no borra datos).
- **Criterio de finalización:** los dos flujos del diálogo funcionan y no se crea nada hasta que el usuario decide.

### T-021 — Página Configuración (C-05)

- **Objetivo:** implementar la página Configuración con versión, apertura de carpetas y exportación de diagnósticos (RF-12, RF-14, CU-03, CA-11, CA-20).
- **Dependencias:** T-017.
- **Contenido:** mostrar `AppInfo.Name` y `AppInfo.Version`; botones para abrir la carpeta de datos y la de registros con `explorer.exe` y `ArgumentList` (sin crear nada si no existe); acción «Exportar diagnósticos» con selector de carpeta que rechaza la carpeta de datos y llama a `DiagnosticsExporter`; mostrar el resultado con textos de `UiText`.
- **Pruebas:** Mh de CA-11; flujo con selector de CA-20; RF-14 verificado manualmente.
- **Criterio de finalización:** la página muestra la versión, abre ambas carpetas y exporta diagnósticos al destino elegido sin aceptar la carpeta de datos.

---

## 3. Cobertura de criterios de aceptación

Cada CA tiene al menos una tarea emitida o una tarea condicionada (sección 4), o una decisión explícita.

| CA | Tareas emitidas | Tareas condicionadas o decisión pendiente |
|---|---|---|
| CA-01 | T-006, T-007, T-008, T-009, T-018 | — (verificado en el host el 2026-12-29: `%LOCALAPPDATA%\GAME HUB`) |
| CA-02 | T-002, T-008 | — |
| CA-03 | T-008, T-009 | — |
| CA-04 | T-004, T-009, T-010, T-011, T-012, T-014 | PQ-06 resuelto (2026-12-26); `APP_START`/`APP_STOP`/`SECOND_INSTANCE` observados en el host |
| CA-05 | T-005 | — |
| CA-06 | T-003, T-011 | — |
| CA-07 | T-009, T-010, T-019 (restauración y enfoque con ventana minimizada verificados) | PQ-07 (estado oculto) |
| CA-08 | T-014, T-019 (implementado; Mh visual pendiente) | — |
| CA-09 | T-017 (U en verde: 7 secciones en orden) | C-06 (verificación visual) |
| CA-10 | T-015 (A en verde) | C-06 (captura manual) |
| CA-11 | T-002, T-017, T-021 (U en verde) | C-06 (Mh en Configuración) |
| CA-12 | T-013, T-017 (escaneo XAML/C# en verde) | C-06 (revisión manual de idioma) |
| CA-13 | — | C-06 (medición) y PQ-08 |
| CA-14 | T-015 (parte automatizada en verde) | C-06 (red desactivada) |
| CA-15 | T-003, T-004, T-011, T-014 | — |
| CA-16 | T-007, T-018 | — (verificado en el host el 2026-12-29) |
| CA-17 | T-007 | PQ-09 (perfil real) |
| CA-18 | T-006, T-009, T-020 (implementado; Mh pendiente) | PQ-02 resuelta; Mh del diálogo pendiente |
| CA-19 | — | PQ-03 (diferido a SPEC-015) |
| CA-20 | T-012, T-021 (U en verde; flujo con selector pendiente de Mh) | — |

---

## 4. Tareas condicionadas (sin ID hasta resolver las preguntas)

Estas tareas **no se emiten todavía** porque dependen de decisiones pendientes (`plan.md`, §12). Se numerarán con `T-NNN` cuando el usuario decida. Su contenido queda descrito para que el usuario pueda decidir con información.

**Estado (2026-12-30):** PQ-01, PQ-02, PQ-04 y PQ-06 están resueltas por el usuario (2026-12-26). El usuario confirmó el 2026-12-29 el inicio de la fase host, la adición de `Microsoft.WindowsAppSDK` 2.7.2 y `CommunityToolkit.Mvvm` 8.4.2 a `Directory.Packages.props` (ya previstos en `plan.md` §6.2) y la instalación del runtime de Windows App SDK cuando fuera necesario (`plan.md` §6.3). **C-01 a C-05 se emitieron como T-017 a T-021 y se implementaron el 2026-12-29** (sección 2 y notas de cierre), y el 2026-12-30 se aplicaron las correcciones de auditoría M-01 a M-08. C-06 (T-022) sigue dependiendo de T-017 a T-021 y de PQ-07, PQ-08 y PQ-09, además de las verificaciones manuales pendientes.

| Nombre provisional | Depende de | Contenido | Pruebas |
|---|---|---|---|
| **T-017 (C-01) Host WinUI 3** | PQ-01, PQ-04 | Emitida y descrita en la sección 2. | CA-09 (U del ViewModel y Mh), CA-12 (escaneo), CA-13 (base de medición). Proyecto de pruebas `tests/UPlay.App.Tests` |
| **T-018 (C-02) Verificación de la regla de ubicación** | PQ-01 | Emitida y descrita en la sección 2. | Verificación manual registrada. Bloquea el cierre de CA-01 y CA-16 en el host |
| **T-019 (C-03) Integración de arranque en el host** | PQ-01, PQ-04, T-017 | Emitida y descrita en la sección 2. | CA-07 (manual de enfoque), CA-08 (aviso visual). Mh |
| **T-020 (C-04) Diálogo de primer arranque con carpeta ausente** | PQ-02, T-019 | Emitida y descrita en la sección 2. | CA-18 (Mh) |
| **T-021 (C-05) Página Configuración** | PQ-01, T-017 | Emitida y descrita en la sección 2. | CA-11 (Mh), CA-20 (flujo con selector), RF-14 |
| **C-06 Verificación manual y mediciones (T-022)** | T-017 a T-021 | Registro de verificación con: CA-07 (enfoque con la primera ventana minimizada), CA-09 (siete secciones), CA-10 (captura del proceso durante arranque, navegación y reposo con herramientas integradas de Windows; si no basta, requiere autorización), CA-11, CA-12 (revisión del idioma), CA-13 (cinco arranques en frío en el equipo de referencia), CA-14 (red desactivada), CA-17 (perfil real, solo con PQ-09 autorizado), RNF-02 (medición en el host) | Registro de verificación con evidencia |
| **Cierre de CA-19** | PQ-03 | Sin tarea en SPEC-001. Confirmar que SPEC-015 incluye la prueba. | — |

Reglas para emitir estas tareas:

- No empiezan antes de la decisión del usuario.
- Cualquier cambio en la ubicación de la carpeta de datos (C-02) vuelve la spec a Borrador (`docs/workflow.md`, sección 7.1). No se hace en silencio.

---

## 5. Tareas no emitidas por decisión del agente

Para dejar trazabilidad, ninguna otra tarea ha sido omitida. Las siguientes decisiones no crean tareas:

- **No se crea `UPlay.Domain`.** No hay entidades en SPEC-001.
- **No se añade EF Core ni SQLite.** Corresponde a SPEC-002.
- **No se añade MSIX ni firma.** Corresponde a SPEC-015.
- **No se añade ningún paquete de registro, DI ni JSON externo.** Ver `plan.md`, §6.2.

---

## 6. Orden de ejecución y paralelismo

```
Fase 1:  T-001 → T-002
Fase 2:  T-003 ∥ T-006 ∥ T-010 ∥ T-013
Fase 3:  T-004 ∥ T-007  →  T-005 ∥ T-008  →  T-014
Fase 4:  T-009 → T-011 → T-012 → T-015
Fase 5:  T-017 → { T-018, T-019, T-021 } → T-020 → C-06 (T-022)
Paralelo: T-016 (documenter) en cualquier fase tras la aprobación del plan
```

- Fase 2: archivos disjuntos. No hay conflicto entre implementadores.
- Fase 3: `T-004` y `T-005` modifican `LogWriter.cs`. Se ejecutan en secuencia.
- Fase 5: T-017 crea el host; T-018, T-019 y T-021 pueden avanzar después con archivos disjuntos; T-020 depende de T-019. **Estado (2026-12-29):** T-017 a T-021 implementadas; T-018 verificada en el host; quedan pendientes las Mh de interfaz y C-06 (T-022).
- Al cierre de cada fase, `tester` ejecuta la batería y `code-reviewer` revisa (`docs/workflow.md`, sección 6). Sustitución provisional: revisión y pruebas del agente principal mientras los subagentes fallen por el proveedor.

---

## 7. Preguntas que bloquean tareas

| Pregunta | Bloquea |
|---|---|
| PQ-01 | **Resuelta (2026-12-26):** desempaquetada. Desbloquea C-01, C-02, C-03, C-05, C-06 |
| PQ-02 | **Resuelta (2026-12-26):** última ruta conocida, Explorador y Reintentar. Desbloquea C-04 |
| PQ-04 | **Resuelta (2026-12-26):** Windows 11 25H2 (build 26200). Desbloquea C-01, C-03 |
| PQ-06 | **Resuelta (2026-12-26):** fallo de escritura sin evento en disco y aviso en la barra superior (T-004 ajustada) |
| PQ-07 | Cierre completo de CA-07 |
| PQ-09 | Verificación manual de CA-17 |
| PQ-03 | Trazabilidad de CA-19 |

Las preguntas PQ-05 y PQ-08 no bloquean tareas. Se resuelven antes del cierre.
