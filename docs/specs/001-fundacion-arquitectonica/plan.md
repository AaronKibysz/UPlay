# Plan técnico — SPEC-001: Fundación de la aplicación

| Campo | Valor |
|---|---|
| Estado | Plan aprobado |
| Nivel de trabajo | C |
| Spec aprobada | 2026-12-26 |
| Plan aprobado por el usuario | Sí, 2026-12-26, mensaje «Apruebo el plan de SPEC-001» con las recomendaciones de PQ-01, PQ-02, PQ-04 y PQ-06 |
| Versiones verificadas | Ver Anexo A (fuentes y fechas de consulta, 2026-12-26 y 2026-12-29). Versiones pendientes marcadas en la sección 6. |

> Plan aprobado por el usuario el 2026-12-26 con las recomendaciones de PQ-01, PQ-02, PQ-04 y PQ-06. Redactado por el agente `planner`. Las preguntas PQ-03, PQ-05, PQ-07, PQ-08 y PQ-09 siguen pendientes; las resueltas están marcadas en la sección 12.
>
> Convención de certeza: **[V]** verificado en fuente oficial (ver Anexo A); **[H]** hipótesis pendiente de verificación; **[R]** recomendación de diseño; **[P]** pendiente de decisión del usuario.

---

## 1. Resumen

SPEC-001 entrega una aplicación WinUI 3 (C#, .NET 10) que arranca, muestra la navegación de siete secciones, guarda su configuración y sus registros en una carpeta de datos del usuario y se comporta de forma segura ante errores. La arquitectura es un monolito modular con los proyectos mínimos que la spec exige. No se crean proyectos vacíos.

Enfoque técnico:

- **Núcleo sin interfaz** (`UPlay.Application`, `UPlay.Infrastructure`): configuración JSON con escritura atómica, registro técnico asíncrono con rotación, redacción de secretos, carpeta de datos, instancia única, paquete de diagnósticos y manejo de errores. Se prueba sin WinUI.
- **Host WinUI 3** (`UPlay.App`): ventana, navegación y composición. Su configuración de empaquetado depende de PQ-01 y su versión mínima de PQ-04, así que sus tareas están en la sección de tareas condicionadas de `tasks.md`.
- **Sin dependencias de red ni de base de datos**. SPEC-001 no usa EF Core, no usa SQLite y no abre conexiones (CA-10, CA-14).
- **Dependencias NuGet mínimas**: Windows App SDK (obligatorio para WinUI 3), CommunityToolkit.Mvvm (solo en el host) y los paquetes de prueba. El resto usa solo bibliotecas incluidas en el SDK de .NET.

Regla de carpeta de datos (detalle en la sección 5.1): `%LOCALAPPDATA%\GAME HUB\`, obtenida con la API de carpetas conocidas de Windows, sin concatenar variables de entorno a mano. La regla depende de que la app no esté virtualizada. Eso es una **hipótesis [H]** que debe verificarse antes de cerrar CA-01 y CA-16 en el host.

---

## 2. Arquitectura afectada

Referencias: `docs/architecture.md`, secciones 2 y 5.

| Capa / módulo | Uso en SPEC-001 | Proyecto |
|---|---|---|
| `UPlay.Domain` | **No se crea en SPEC-001.** No hay entidades de dominio. La configuración es un objeto de aplicación. | — |
| `UPlay.Application` | Contratos (puertos), modelo de configuración, orquestación de arranque, textos centralizados, paquete de diagnósticos (lógica), manejo de errores (lógica) | `src/UPlay.Application` |
| `UPlay.Infrastructure` | Sistema de archivos, JSON, registro técnico, redacción, registro de Windows (constancia), mutex de instancia única, versión de Windows | `src/UPlay.Infrastructure` |
| `UPlay.App` | WinUI 3, ViewModels, composición, arranque. **Implementado en T-017 a T-021 (2026-12-29).** | `src/UPlay.App` |
| `UPlay.Platforms.*`, `Library`, `Downloader`, `Tracking`, `Recommendations`, `SaveGames`, `Background`, `Notifications` | No se tocan. | — |

Reglas de dependencia que se verifican en tests (T-015):

- `UPlay.Application` no depende de `UPlay.Infrastructure` ni de `UPlay.App`.
- `UPlay.Infrastructure` depende de `UPlay.Application`.
- Ningún proyecto de SPEC-001 referencia tipos de red (`System.Net.*`) [R].
- `UPlay.App` depende de ambos y es el único que usa WinUI.

Proyectos de prueba: `tests/UPlay.Application.Tests` y `tests/UPlay.Infrastructure.Tests`. Son proyectos de test y no entran en la regla de dependencias de producción.

---

## 3. Archivos

Todas las rutas son nuevas. Ninguna modifica archivos existentes salvo que se indique. Los archivos marcados **(condicionado)** solo se crean tras resolver PQ-01 y PQ-04.

| Acción | Ruta | Propósito |
|---|---|---|
| Crear | `UPlay.sln` | Solución |
| Crear | `global.json` | Fija el SDK de .NET 10 a **10.0.405** con `rollForward` `latestPatch` [V][R] |
| Crear | `Directory.Build.props` | Propiedades comunes: TFM Windows, `Nullable`, `ImplicitUsings`, advertencias como errores [R] |
| Crear | `Directory.Packages.props` | Gestión central de versiones (CPM) de todos los paquetes del plan [R] |
| Crear | `src/UPlay.Application/UPlay.Application.csproj` | Proyecto de aplicación |
| Crear | `src/UPlay.Application/Configuracion/AppConfig.cs` | Modelo de configuración con versión de esquema y `settings` reservado (A-02) |
| Crear | `src/UPlay.Application/Configuracion/ConfigLoadResult.cs` | Resultado de lectura: cargada, creada, restaurada por defecto |
| Crear | `src/UPlay.Application/Puertos/*.cs` | `IConfigStore`, `IDataFolderLocator`, `IFirstRunStore`, `IAppLog`, `ISecretRedactor`, `IInstanceCoordinator`, `IDiagnosticsExporter`, `IWindowsInfo` |
| Crear | `src/UPlay.Application/Eventos/AppEventCode.cs` | Códigos de los eventos obligatorios de RF-06 |
| Crear | `src/UPlay.Application/Arranque/StartupService.cs` | Secuencia de arranque sin interfaz |
| Crear | `src/UPlay.Application/Arranque/DataFolderDecision.cs` | Decisión pura de primer arranque (tabla de CA-01 y CA-18) |
| Crear | `src/UPlay.Application/Diagnosticos/DiagnosticsPackageBuilder.cs` | Contenido del paquete (RF-08, RF-09) |
| Crear | `src/UPlay.Application/Errores/UnhandledErrorHandler.cs` | Lógica de RF-11 |
| Crear | `src/UPlay.Application/Textos/UiText.cs` | Textos en español centralizados (RF-13) |
| Crear | `src/UPlay.Application/AppInfo.cs` | Nombre y versión de la aplicación (RF-12) |
| Crear | `src/UPlay.Infrastructure/UPlay.Infrastructure.csproj` | Proyecto de infraestructura |
| Crear | `src/UPlay.Infrastructure/Registro/LogWriter.cs` | Escritor asíncrono del registro técnico |
| Crear | `src/UPlay.Infrastructure/Registro/LogFileSet.cs` | Rotación por tamaño y límite total |
| Crear | `src/UPlay.Infrastructure/Seguridad/RegexSecretRedactor.cs` | Redacción de patrones (sección 7) |
| Crear | `src/UPlay.Infrastructure/Datos/DataFolderLocator.cs` | Ruta de la carpeta de datos |
| Crear | `src/UPlay.Infrastructure/Datos/RegistryFirstRunStore.cs` | Constancia de arranque en HKCU |
| Crear | `src/UPlay.Infrastructure/Datos/DataFolderInitializer.cs` | Creación, sonda de escritura y estado (RF-08) |
| Crear | `src/UPlay.Infrastructure/Configuracion/JsonConfigStore.cs` | Lectura, escritura atómica, copias de configuración dañada |
| Crear | `src/UPlay.Infrastructure/Instancia/MutexInstanceCoordinator.cs` | Instancia única por mutex nombrado |
| Crear | `src/UPlay.Infrastructure/Sistema/WindowsInfo.cs` | Versión de Windows (lectura del registro, solo lectura) |
| Crear | `src/UPlay.Infrastructure/Diagnosticos/DiagnosticsExporter.cs` | Exportación con staging, `.partial` y cancelación |
| Crear | `tests/UPlay.Application.Tests/**` | Pruebas unitarias de la capa de aplicación |
| Crear | `tests/UPlay.Infrastructure.Tests/**` | Pruebas de integración de infraestructura y arquitectura |
| Crear | `docs/specs/001-fundacion-arquitectonica/context.md` | Contexto obligatorio de nivel C (`docs/workflow.md`, sección 2). Lo crea `documenter`. |
| Crear **(condicionado)** | `src/UPlay.App/**` | Host WinUI 3, navegación, ViewModels, ventana, configuración, `app.manifest` |
| Crear **(condicionado)** | `src/UPlay.App/Recursos/app.manifest` | Compatibilidad y DPI. Declara la versión máxima probada de Windows [V] |

> **Estado de ejecución (2026-12-29):** las rutas de host marcadas **(condicionado)** se crearon en T-017 a T-021. Se añadieron también `src/UPlay.App/Hosting/`, `src/UPlay.App/ViewModels/`, `src/UPlay.App/Vistas/` y `tests/UPlay.App.Tests/`.

---

## 4. Interfaces y contratos

Contratos en `UPlay.Application`. Firmas orientativas; el nombre final se fija en la implementación. Todo texto de error visible para el usuario sale de `UiText`.

```csharp
// Configuración (RF-04, RF-05, A-02)
public sealed record AppConfig(int SchemaVersion, JsonObject Settings);
// Valores por defecto: SchemaVersion = 1, Settings = {} (vacío)

public abstract record ConfigLoadResult;
public sealed record ConfigLoaded(AppConfig Config) : ConfigLoadResult;
public sealed record ConfigCreated(AppConfig Config) : ConfigLoadResult;            // primer arranque
public sealed record ConfigRestoredDefault(AppConfig Config, string BackupPath,
                       ConfigProblem Problem) : ConfigLoadResult;                    // RF-05
public enum ConfigProblem { Corrupt, UnknownSchemaVersion, TooLarge }

public interface IConfigStore
{
    Task<ConfigLoadResult> LoadAsync(CancellationToken ct);
    Task SaveAsync(AppConfig config, CancellationToken ct);   // escritura atómica (sección 5.2)
    // Lectura de solo lectura para diagnósticos: no crea, copia, restaura ni modifica config.json.
    // Devuelve null si el archivo falta, está dañado o la versión es desconocida.
    Task<int?> ReadSchemaVersionAsync(CancellationToken ct);
}

// Carpeta de datos (RF-03)
public interface IDataFolderLocator { string Path { get; } }   // %LOCALAPPDATA%\GAME HUB

public sealed record FirstRunRecord(DateTimeOffset FirstRunUtc, string LastKnownPath);

public interface IFirstRunStore
{
    // null: sin constancia. Lanza FirstRunStoreUnavailableException si no es legible.
    FirstRunRecord? Read();
    void Write(FirstRunRecord record);
}

public enum DataFolderAction { Ready, CreateNew, AskUser }

// Decisión pura (tabla en la sección 5.1). Sin E/S.
public static class DataFolderDecision
{
    public static DataFolderAction Decide(bool folderExists, FirstRunRecord? record, bool recordUnavailable);
}

// Registro técnico (RF-06, RF-07)
public enum AppLogLevel { Info, Warning, Error }
public enum AppEventCode
{
    AppStart, AppStop, ConfigCorrupt, ConfigBackup, UnhandledException,
    LogRotation, SecondInstance, DiagnosticsExport
}
public interface IAppLog
{
    void Write(AppLogLevel level, AppEventCode code, string message, Exception? exception = null);
}

// Seguridad (RF-09, CA-15)
public interface ISecretRedactor { string Redact(string text); }

// Instancia única (RF-10)
public interface IInstanceCoordinator : IDisposable
{
    bool TryBecomePrimary();   // false: ya hay una primera instancia
}

// Diagnósticos (RF-08, CU-03, CA-20)
public sealed record DiagnosticsResult(bool Succeeded, string? PackagePath, string? FailureReason);
public interface IDiagnosticsExporter
{
    Task<DiagnosticsResult> ExportAsync(string destinationParent, CancellationToken ct);
}

public interface IWindowsInfo { string DisplayVersion { get; } string Build { get; } }

// Arranque sin interfaz (CU-02, CU-01, CA-18)
public abstract record StartupOutcome;
public sealed record StartupReady(AppConfig Config, ConfigLoadResult LoadResult) : StartupOutcome;
public sealed record StartupNeedsUserDecision(string LastKnownPath, DateTimeOffset FirstRunUtc) : StartupOutcome;
public sealed record StartupReadOnly(string Reason) : StartupOutcome;   // RF, sección 8 (sin permisos)
public sealed record StartupSecondInstance() : StartupOutcome;           // termina sin escribir datos

public sealed class StartupService
{
    public Task<StartupOutcome> RunAsync(CancellationToken ct);
}
```

Dependencias entre componentes:

- `StartupService` usa `IInstanceCoordinator` (primer paso), `IDataFolderLocator`, `IFirstRunStore`, `DataFolderInitializer`, `IConfigStore` e `IAppLog`.
- `DiagnosticsPackageBuilder` usa `IDataFolderLocator`, `IDataFolderInitializer` (consulta sin escritura), `IWindowsInfo`, `IConfigStore` (solo `ReadSchemaVersionAsync`, nunca `LoadAsync` ni el contenido de la configuración) e `ISecretRedactor`.
- `UnhandledErrorHandler` usa `IAppLog` y `ISecretRedactor`. **No** llama a `IConfigStore`, de modo que una excepción no escribe la configuración (RF-11).
- Los eventos no son un bus. Son llamadas directas a `IAppLog`.

Concurrencia:

- `LogWriter` recibe entradas por `Channel<T>` (biblioteca incluida en el SDK) y las escribe en un hilo de fondo. El hilo de interfaz solo encola (RNF-02) [R].
- Las operaciones de configuración y exportación son `async` y se ejecutan fuera del hilo de interfaz. La construcción de servicios del host, `StartupService.RunAsync`, las lecturas/escrituras de `JsonConfigStore`, la construcción del paquete y la exportación envuelven su E/S síncrona en `Task.Run` (plan §4, RNF-02).

---

## 5. Modelo de datos

SPEC-001 no tiene base de datos. SPEC-002 la define. Aquí se describen los artefactos persistentes de la fundación: la carpeta de datos, la configuración, el registro técnico y la constancia de primer arranque.

### 5.1 Ubicación de la carpeta de datos

**Regla [R]:**

- Carpeta de datos: `%LOCALAPPDATA%\GAME HUB\`. La ruta base se obtiene con `Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)`, que usa la API de carpetas conocidas de Windows. Típicamente `C:\Users\<usuario>\AppData\Local`. Nunca se concatenan variables de entorno a mano.
- Subcarpetas y archivos:

```
%LOCALAPPDATA%\GAME HUB\
├── config.json                                  configuración vigente
├── config.json.corrupt-<yyyyMMddTHHmmssZ>.bak   copias de configuración dañada o de versión desconocida (nunca se borran)
├── logs\
│   └── gamehub-000001.log ... gamehub-000005.log registro técnico (sección 5.3)
└── tmp\
    └── export-<guid>\                           staging de exportación (solo carpetas creadas por la app)
```

- La carpeta no es configurable (Q4). El nombre de la carpeta no depende de la cuenta ni del idioma.
- **Mecanismo de empaquetado [R], PQ-01 resuelta:** `WindowsPackageType=None` (aplicación desempaquetada y dependiente del framework). La app usa el Bootstrapper de Windows App SDK por auto-inicialización [V]. En SPEC-001 no se genera paquete MSIX. El empaquetado y la distribución son de SPEC-015.

**Hipótesis [H] verificadas en C-02/C-03 (2026-12-29):**

- **H-01.** En una app desempaquetada, `LocalApplicationData` devuelve la ruta real y no hay redirección de escritura. Base: la documentación oficial de MSIX describe la virtualización solo para apps empaquetadas que están «virtualized» [V]. **Verificada en T-018 (2026-12-29):** el host creó `config.json`, `logs\` y `tmp\` directamente en `%LOCALAPPDATA%\GAME HUB` (ruta real devuelta por `Environment.GetFolderPath(LocalApplicationData)`); no apareció ninguna ruta `Packages\...` de GAME HUB.
- **H-02.** En apps empaquetadas, la escritura en `LocalApplicationData` se redirige a `%LOCALAPPDATA%\Packages\<PackageFamilyName>\LocalCache\Local\`. La fuente oficial no lo detalla para WinUI 3 [H]. Fuentes comunitarias lo describen (Anexo A, fuentes 21 a 23). **No verificada en modo empaquetado:** SPEC-001 usa el modo desempaquetado de PQ-01 y en ese modo no se observó redirección; el comportamiento empaquetado queda para SPEC-015. Las opciones si se confirmara siguen siendo las descritas: (a) mantener el modo desempaquetado; (b) desactivar la virtualización en el manifiesto, con la capacidad restringida `unvirtualizedResources` [H, requiere fuente oficial]; (c) usar `ApplicationData.LocalFolder`. La opción (c) cambiaría la ruta que fija la spec (RF-08 y RF-14) y exigiría volver a Borrador (`docs/workflow.md`, sección 3). **No se elige sin decisión del usuario.**
- **H-03.** Las escrituras en `HKCU` de una app desempaquetada no se redirigen. Se usa en la constancia de la sección 5.1.1. **Verificada en T-018 (2026-12-29):** el host escribió `FirstRunUtc` y `LastKnownPath` directamente en `HKCU\Software\GAME HUB`; los valores se leyeron en esa clave.
- **H-04.** La redirección de instancia de Windows App SDK (`AppInstance`) funciona en una app desempaquetada con Bootstrapper. Necesaria para RF-10 (CA-07). **Verificada en T-019 (2026-12-29):** con la primera ventana minimizada, una segunda instancia terminó con código 0, la ventana se restauró y pasó a primer plano, y el registro de la primera instancia recibió `SECOND_INSTANCE`. Fuentes oficiales consultadas el 2026-12-29 (Anexo A, fuentes 24 y 25).

**Lógica de primer arranque (RF-03, CA-01, CA-18), tabla de decisión [R]:**

| Carpeta existe | Constancia (HKCU) | Constancia ilegible | Acción |
|---|---|---|---|
| No | No | No | `CreateNew`: crear carpeta, configuración predeterminada, registrar constancia y primer evento (CU-01) |
| No | Sí | — | `AskUser`: no crear nada. Ofrecer «localizar la carpeta anterior» o «iniciar de cero» (PQ-02) |
| No | — | Sí | `AskUser`. Si el registro no se puede leer, se trata como constancia existente (más seguro que crear en silencio) |
| Sí | No | — | `Ready`: escribir constancia si no existe |
| Sí | Sí | — | `Ready` |

**5.1.1 Constancia de arranque**

- Clave: `HKCU\Software\GAME HUB`.
- Valores: `FirstRunUtc` (REG_SZ, ISO 8601 en UTC) y `LastKnownPath` (REG_SZ, ruta absoluta de la carpeta de datos).
- Uso: distingue «primer arranque» de «carpeta eliminada tras un arranque» (CA-18). `LastKnownPath` permite indicar la ubicación anterior en la opción «iniciar de cero» (E-02).
- Sin datos sensibles. No contiene credenciales ni nombre de cuenta.
- Limitación conocida: si el usuario borra la clave, la app lo trata como primer arranque. Esto no borra nada y queda documentado (sección 9).

### 5.2 Configuración (`config.json`)

Esquema versión 1:

```json
{
  "schemaVersion": 1,
  "settings": {}
}
```

- `schemaVersion` (entero, obligatorio). Si falta, no es entero o es menor que 1 o mayor que 1, se considera versión desconocida (RF-05).
- `settings` (objeto) está reservado para ajustes de otras specs (A-02). En SPEC-001 está vacío. Al guardar se conserva tal cual, incluidas propiedades desconocidas del nivel raíz [R].
- Tamaño máximo aceptado: **1 MB**. Un archivo mayor se trata como dañado [R].
- Codificación UTF-8 sin BOM.

**Escritura atómica (E-10, RF-04) [R]:**

1. Serializar a `config.json.tmp` en la misma carpeta, con `FileStream` y `Flush(true)`.
2. Reemplazar `config.json` con `File.Move(tmp, destino, overwrite: true)`.
3. Si el paso 1 falla, `config.json` original no se toca.
4. Al arrancar se borra `config.json.tmp` huérfano. Solo se borra el archivo tmp que escribe la app (nombre fijo).

**H-05 (verificada parcialmente el 2026-12-26 en T-008).** La documentación oficial de .NET confirma que `File.Move(origen, destino, overwrite: true)` reemplaza el archivo de destino si existe (https://learn.microsoft.com/en-us/dotnet/api/system.io.file.move?view=net-10.0). La API de Win32 que utiliza en Windows (`MoveFileEx` con `MOVEFILE_REPLACE_EXISTING`) también está documentada como reemplazo del destino (https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw). La atomicidad del reemplazo dentro del mismo volumen NTFS es una propiedad del sistema de archivos (renombrado de metadatos), no una garantía contractual explícita de la documentación de .NET; queda registrada como riesgo residual R-14. El archivo temporal `config.json.tmp` se crea en la misma carpeta y, por tanto, en el mismo volumen que el destino. Si se requiere una garantía mayor, la alternativa sería `ReplaceFile` con copia de respaldo; no se adopta sin aprobación.

**Configuración dañada o versión desconocida (RF-05, E-04):**

1. Copiar el original a `config.json.corrupt-<UTC>.bak` (copia, no movimiento).
2. Registrar `CONFIG_CORRUPT` (nivel advertencia) y `CONFIG_BACKUP` (nivel información).
3. Escribir la configuración predeterminada con la escritura atómica.
4. Mostrar el aviso (en el host).

Las copias nunca se eliminan automáticamente (E-04, constitución §2 punto 6).

**Lectura para diagnósticos (RF-08, CA-18) [R]:** `IConfigStore.ReadSchemaVersionAsync` es de solo lectura. Si `config.json` falta, es ilegible, está dañado o tiene una versión desconocida, devuelve `null` sin crear la carpeta ni el archivo, sin copia de respaldo, sin restaurar y sin mutar las propiedades desconocidas. `DiagnosticsPackageBuilder` muestra `desconocida` en el resumen en ese caso. Ninguna operación del almacén de configuración ni del registro crea la carpeta de datos o la de registros si faltan (CA-18).

### 5.3 Registro técnico (`logs\gamehub-NNNNNN.log`)

- Formato de línea (UTF-8, una entrada por línea):

```
<seq 10 dígitos>|<UTC ISO 8601 con milisegundos>|<NIVEL>|<CODIGO>|<mensaje>
0000000042|2026-12-26T10:15:03.120Z|INFO|APP_START|GAME HUB 0.1.0 iniciado
```

- `seq` es un número de secuencia global, monótono, que sobrevive a reinicios y rotaciones. Al arrancar se lee el último `seq` del archivo activo y se continúa desde ahí. La ordenación usa `seq`, no la hora (§9 de la spec).
- Los saltos de línea del mensaje y de las excepciones se escapan (`\n` literal) para mantener una entrada por línea.
- Los mensajes pasan por `ISecretRedactor` antes de escribirse (sección 7).
- Límites [V en spec, RF-07]: 2 MB por archivo y 5 archivos, 10 MB en total. Los valores de producción son constantes. Solo las pruebas los cambian por inyección de constructor (B-03).
- Límite por entrada (corrección de auditoría M-02, 2026-12-30): 64 KB en UTF-8 por línea, incluido el prefijo y el salto de línea. Si el mensaje redactado supera el presupuesto, se recorta por límite de carácter UTF-8 y se añade el marcador `[TRUNCADO]`. El formato de línea y el resto de límites no cambian.
- El registro nunca crea la carpeta de datos ni la de registros: si no existen, el fallo de E/S se conserva en memoria y se avisa en la barra superior (PQ-06, CA-18). `TryFlush(TimeSpan)` permite vaciar la cola con tiempo acotado en rutas terminales.
- Al crear un archivo nuevo se escribe `LOG_ROTATION` (nivel información) con el archivo anterior y el nuevo.

**Eventos obligatorios (RF-06):**

| Código | Nivel | Cuándo |
|---|---|---|
| `APP_START` | INFO | Arranque con versión |
| `APP_STOP` | INFO | Cierre |
| `CONFIG_CORRUPT` | WARN | Configuración dañada o versión desconocida |
| `CONFIG_BACKUP` | INFO | Copia de configuración creada |
| `UNHANDLED_EXCEPTION` | ERROR | Excepción no controlada |
| `LOG_ROTATION` | INFO | Rotación de registros |
| `SECOND_INSTANCE` | INFO | Instancia principal al recibir una activación redirigida de otra instancia; la secundaria no escribe registro |
| `DIAG_EXPORT` | INFO | Exportación de diagnósticos |

**Fallo de escritura del registro (PQ-06, resuelto el 2026-12-26):** no se escribe ningún evento en disco, porque el disco no es escribible. El escritor no lanza excepciones, conserva el fallo en memoria y la interfaz muestra un aviso en la barra superior (RF-06, sección 8 de la spec).

### 5.4 Paquete de diagnósticos (RF-08)

Carpeta `GAMEHUB-diagnostico-<UTC>` dentro de la carpeta de destino elegida por el usuario:

```
GAMEHUB-diagnostico-20261226T101503Z\
├── LEEME.txt          descripción del paquete y aviso de revisión antes de compartir
├── resumen.txt        versión de la app, versión de Windows, versión de esquema, estado de la carpeta de datos
└── registros\         copias de gamehub-NNNNNN.log, redactadas de nuevo
```

- No contiene `config.json`, ni su contenido, ni copias de configuración (RF-08).
- El estado de la carpeta de datos usa marcadores: `%LOCALAPPDATA%\GAME HUB`. No contiene rutas absolutas ni el nombre de la cuenta de Windows.
- Ningún archivo del paquete supera el contenido de los registros conservados.
- `WindowsInfo` lee `DisplayVersion` y `CurrentBuild` de `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion` con `OpenSubKey(..., writable: false)`. **Verificado en T-011 (2026-12-29):** un usuario estándar tiene acceso de lectura a todas las claves del registro; la escritura se limita a HKCU (Microsoft Learn, *User Account Control for Game Developers*, https://learn.microsoft.com/en-us/windows/win32/dxtecharts/user-account-control-for-game-developers, actualizada 2025-07-24, consultada 2026-12-29). La lectura no requiere elevación.
- **Resolución T-011/T-012 (2026-12-29):** `DiagnosticsPackageBuilder` construye el contenido sin registrar `DIAG_EXPORT`; `DiagnosticsExporter` registra el evento una sola vez (nivel INFO, solo el nombre de la carpeta final) cuando el renombrado de `.partial` a la carpeta final termina correctamente. Si el registro falla después, el paquete exportado sigue siendo válido.
- **Correcciones de auditoría M-04 y M-05 (2026-12-30):** la construcción del paquete y la exportación leen la versión de esquema con `ReadSchemaVersionAsync` sin abrir ni modificar `config.json`, ni crear copias. Si la carpeta de datos no existe, `DiagnosticsExporter` rechaza la exportación con `DataFolderMissingReason` antes de crear staging o `.partial`, y `DiagnosticsPackageBuilder` lanza `DirectoryNotFoundException` sin recrear la carpeta (CA-18).

---

## 6. Dependencias externas

### 6.1 Versiones verificadas

| Componente | Versión propuesta | Fuente oficial y fecha | Certeza |
|---|---|---|---|
| .NET SDK | **10.0.405** (fijada en `global.json`) | https://dotnet.microsoft.com/en-us/download/dotnet/10.0 (consultada 2026-12-26). Ese día la última de parche es 10.0.16 (runtime) con SDK 10.0.405 | [V] |
| .NET runtime | 10.0.16 (última de parche listada) | Misma URL, 2026-12-26 | [V] |
| Windows App SDK (canal estable) | **2.7.2** (12/08/2026) | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads (actualizada 2026-12-08, consultada 2026-12-26) y https://www.nuget.org/packages/Microsoft.WindowsAppSDK (2.7.2, 12/8/2026) | [V] |
| WinUI 3 | Incluido en Windows App SDK 2.7.2 | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/ (actualizada 2026-09-10, consultada 2026-12-26) | [V] |
| Compatibilidad WinAppSDK 2.x con Windows | Win10 1809 o posterior. Win11 21H2 a 26H2 | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/support (actualizada 2026-09-24, consultada 2026-12-26) | [V] |
| Compatibilidad WinAppSDK 2.7.2 con .NET 10 y con la plantilla WinUI | **Verificada de forma empírica en T-017 (2026-12-29):** la solución compila con .NET SDK 10.0.405, `Microsoft.WindowsAppSDK` 2.7.2 y el TFM de Windows; el host desempaquetado arrancó con el runtime 2.7.2. No se consultó una matriz oficial completa | Comprobación local de compilación y ejecución (2026-12-29) | [V] compilación y ejecución; matriz oficial no consultada |
| TFM exacto (`net10.0-windows…`) y `TargetPlatformMinVersion` | **Verificado en T-017 (2026-12-29):** `net10.0-windows10.0.26100.0` y `TargetPlatformMinVersion` `10.0.26100.0`; el SDK de Windows incluido en .NET SDK 10.0.405 admitió como máximo `10.0.26100.0` (usar `10.0.26200.0` produjo `NETSDK1135`). El mínimo de PQ-04 (build 26200) se aplica con `WindowsCompatibility.MinimumBuild = 26200` en tiempo de ejecución, `maxversiontested 10.0.26200.0` en `app.manifest` y la documentación de requisitos | Comprobación local de compilación (2026-12-29) | [V] para el TFM compilado y la comprobación de ejecución |
| Windows mínimo (RNF-07) | **Windows 11 25H2** (build 26200), recomendado. Ver PQ-04 | https://learn.microsoft.com/en-us/lifecycle/products/windows-11-home-and-pro (actualizada 2026-09-29): 24H2 finaliza 10/14/2026, 25H2 finaliza 10/13/2027, 26H1 y 26H2 vigentes. En https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/support, Win11 25H2 aparece con build 26200 y fin GA 2027-10-12 | [V] |
| MSIX / empaquetado | **No aplica a SPEC-001** (SPEC-015). Versiones de herramientas MSIX **pendientes** | https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-behind-the-scenes (actualizada 2026-10-12) | [V] para el comportamiento; versión de herramienta [H] pendiente |
| EF Core | **No se usa en SPEC-001.** Referencia: 10.0.16 (net10.0) y 11.0.1 (net11.0) | https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite/10.0.16 y /11.0.1 (2026-12-26) | [V]. Decisión en SPEC-002 (P-005) |
| Visual C++ Redistributable | Requisito de la app desempaquetada | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/deploy-unpackaged-apps (actualizada 2026-11-20) | [V] requisito. Versión [H] pendiente |

### 6.2 Paquetes NuGet

Cada paquete se justifica por necesidad, licencia, mantenimiento y compatibilidad con .NET 10.

| Paquete | Versión | Fuente | Justificación | Licencia | Compatibilidad .NET 10 y mantenimiento |
|---|---|---|---|---|---|
| `Microsoft.WindowsAppSDK` | **2.7.2** | https://www.nuget.org/packages/Microsoft.WindowsAppSDK (12/8/2026) | **Necesario.** WinUI 3, Bootstrapper y AppLifecycle (`AppInstance`) para RF-01, RF-10. Solo en `UPlay.App` (condicionado) | Enlace «License Info» en NuGet. **Texto no leído: pendiente de confirmar** | Mantenido por Microsoft. TFM de .NET 10 **pendiente** de verificar en la plantilla oficial (tarea C-01). Dependencias transitivas: `Microsoft.WindowsAppSDK.WinUI`, `.Runtime`, `.Base`, entre otras |
| `CommunityToolkit.Mvvm` | **8.4.2** | https://www.nuget.org/packages/CommunityToolkit.Mvvm (3/25/2026) | **Recomendado.** `ObservableObject` y `RelayCommand` para ViewModels (MVVM de `architecture.md`). Evita escribir INotifyPropertyChanged a mano. Solo en `UPlay.App` (condicionado) | MIT (NuGet: «MIT license») | Mantenido por .NET Foundation. NuGet lista `net10.0` y `net10.0-windows` como compatibles (calculado) |
| `xunit.v3` | **4.0.4** | https://www.nuget.org/packages/xunit.v3 (12/4/2026) | **Necesario.** Framework de pruebas (CA-01 a CA-20). Usado en los dos proyectos de prueba | Apache-2.0 (NuGet: «Apache-2.0 license») | Mantenido por la .NET Foundation. Soporta net8.0 o superior; NuGet lista `net10.0` y `net10.0-windows` como compatibles (calculado) |
| `Microsoft.NET.Test.Sdk` | **18.13.0** | https://www.nuget.org/packages/Microsoft.NET.Test.Sdk (12/8/2026) | **Necesario para `dotnet test`** en los proyectos de prueba. Su página indica que es requerido para integrarse con la plataforma de pruebas de Visual Studio | MIT (NuGet: «MIT license») | Mantenido por Microsoft. Destino `net8.0` y superiores. **Prueba de humo en T-001:** con .NET 10 SDK y xunit.v3 el proyecto usa Microsoft.Testing.Platform (MTP); `global.json` activa `test.runner = Microsoft.Testing.Platform` y se ejecuta con `dotnet test --project <proyecto>` (guía oficial: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test, consultada 2026-12-26) |

**Paquetes considerados y descartados (no se añaden):**

- **Entity Framework Core**: no es necesario en SPEC-001. Se decide en SPEC-002 (P-005).
- **Serilog, NLog, log4net**: no se usan. El registro técnico tiene requisitos propios (formato, secuencia, límite de 10 MB, redacción). Un paquete de registro añadiría una dependencia para una tarea de unas 200 líneas.
- **Microsoft.Extensions.DependencyInjection / Hosting**: no se usan. La composición es manual en `UPlay.App`. Se revisará en SPEC-002.
- **Newtonsoft.Json**: no se usa. Se usa `System.Text.Json`, que viene con el SDK de .NET [V para el hecho de que está en el SDK, pendiente de confirmar en la fuente de la API].
- **FlaUI / WinAppDriver (automatización de interfaz)**: no se usan en SPEC-001. CA-09 y CA-11 se verifican manualmente con el registro de verificación (tarea C-06). Una automatización de interfaz requeriría una nueva aprobación (AGENTS §3.2).
- **Winapp CLI**: no se instala. Es opcional y no está en este plan. Instalarlo requiere autorización específica (AGENTS §3.2).

### 6.3 Requisitos de ejecución (no son paquetes NuGet)

- **Windows App SDK Runtime** (instalador o paquetes MSIX). Requisito de la app desempaquetada dependiente del framework [V]. Su instalación requiere confirmación del usuario y debe figurar en este plan (AGENTS §3.2). **Estado (2026-12-29):** el usuario autorizó la instalación si era necesaria; en el equipo de desarrollo ya estaba instalado `Microsoft.WindowsAppRuntime.2` 2.7.2.0 (x64 y x86), comprobado con `Get-AppxPackage`, y no fue necesaria ninguna instalación. El host arrancó y se cerró correctamente con ese runtime. La instalación en otros equipos y su encadenado corresponden a SPEC-015.
- **Visual C++ Redistributable** [V requisito]. En el equipo de desarrollo el host arrancó correctamente con las dependencias presentes; la versión exacta no se registró.
- **Modo de desarrollo de Windows** (desarrollo y sideloading) [V, requisito de la documentación de despliegue].

---

## 7. Seguridad

**Credenciales (constitución §3, RNF-05):**

- SPEC-001 no guarda credenciales. Las credenciales futuras se guardarán con Windows Credential Manager o DPAPI (SPEC-003 y siguientes).
- Ningún archivo del repositorio ni del paquete de diagnósticos contiene claves reales. Las pruebas usan valores ficticios y marcadores (`<STEAM_API_KEY>`).

**Redacción de secretos (RNF-05, RF-09, CA-06, CA-15) [R]:**

`RegexSecretRedactor` aplica los patrones siguientes a todo texto que se escribe en el registro, a las excepciones y a los archivos del paquete de diagnósticos. Cada secreto se sustituye por `[REDACTADO]`. En S-4 y S-5 se conservan la clave o el nombre de la cabecera y el separador, y se sustituye solo el valor, para que el registro siga siendo legible sin exponer el secreto (decisión de implementación registrada el 2026-12-26 tras la revisión de código). Si una expresión regular agota su tiempo de espera (1 s), el redactor devuelve `[REDACTADO]` para todo el texto: prevalece no filtrar secretos.

| Id | Patrón (orientativo) | Objetivo |
|---|---|---|
| S-1 | `\b[0-9A-Fa-f]{32}\b` | Claves de API de 32 caracteres hexadecimales (Steam Web API) |
| S-2 | `(?i)bearer\s+[A-Za-z0-9\-._~+/]+=*` | Tokens de portador |
| S-3 | `\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\b` | JWT |
| S-4 | `(?i)\b(password\|passwd\|pwd\|token\|api[_-]?key\|secret\|clave\|contraseña)\b\s*[=:]\s*\S+` | Pares clave-valor de credenciales |
| S-5 | `(?i)authorization:\s*\S.*` | Cabeceras de autorización |

Límites conocidos (sección 9): la redacción por patrones es heurística. La protección principal es no escribir secretos en ningún sitio. Los patrones se revisan en cada spec que maneje credenciales.

**Permisos de archivos y rutas (RNF-06, CA-16) [R]:**

- La carpeta de datos se crea con `Directory.CreateDirectory`, que hereda las ACL del perfil. La app no llama a `SetAccessControl` ni añade reglas.
- La sonda de escritura crea y borra un archivo propio con nombre fijo (`.probe-gamehub`) dentro de la carpeta. Es la única escritura de prueba.
- La validación de la ruta de exportación rechaza: destinos iguales o dentro de la carpeta de datos (CU-03, paso 2), destinos inexistentes y destinos sin permiso de escritura.

**Validación de entradas (archivos externos) [R]:**

- `config.json`: límite de 1 MB, JSON válido, `schemaVersion` entero. Cualquier otro contenido se trata como dañado (sección 5.2).
- Ningún archivo externo se ejecuta ni se interpreta como código.
- Las rutas que se pasan a `explorer.exe` (RF-14) van en `ProcessStartInfo.ArgumentList` y nunca se concatenan en una cadena de comandos [R].

**Privacidad y telemetría (constitución §2, RNF-03, CA-10):**

- No hay telemetría. No hay conexiones de red en el uso normal de SPEC-001. Se verifica con tests de arquitectura (T-015) y con captura manual (tarea C-06).
- El paquete de diagnósticos no se envía a ningún sitio (CU-03, paso 5).

**Registro y datos personales (constitución §2, puntos 6 a 8):**

- El nombre de la cuenta de Windows aparece en la ruta de la carpeta de datos. Los registros y el paquete lo sustituyen por `%LOCALAPPDATA%`.
- La rotación borra solo archivos de registro técnico de la app, autorizada por la constitución §2 punto 6. No borra copias de configuración, paquetes exportados ni la carpeta de datos.

**Instancia única [R]:**

- Mutex nombrado: `Local\UPlay.GameHub.<hash SHA-256 del SID de la cuenta>`. El hash evita exponer el SID en el nombre. **H-06 verificada en T-010 (2026-12-26)** con la documentación oficial de Microsoft: cada sesión de Windows tiene su propio espacio de nombres de objetos de núcleo; el prefijo `Local\` limita el mutex a la sesión (https://learn.microsoft.com/en-us/windows/win32/termserv/kernel-object-namespaces). Se mantiene `Local\`: una sesión RDP podría tener su propia instancia (R-09).
- **Respaldo del host si la API de Windows App SDK falla (corrección M-06, 2026-12-30):** `FallbackInstanceGuard` usa `MutexInstanceCoordinator` y un evento con nombre por SID. La segunda instancia señala el evento y termina antes de crear servicios o ventana; la principal recibe la activación, restaura y enfoca la ventana y registra `SECOND_INSTANCE` una vez. La redirección de activación de WinAppSDK espera con tiempo máximo (5 s) y no cierra el identificador del evento mientras la tarea de redirección siga en curso (M-07).

---

## 8. Pruebas

Tipos: **U** unitaria, **I** integración (sistema de archivos real en carpeta temporal o HKCU de prueba), **A** arquitectura, **M** manual con registro de verificación (tarea C-06), **Mh** manual de host (tarea C-01 o C-03).

### 8.1 Trazabilidad CA-01 a CA-20

| CA | Prueba prevista | Tipo | Ubicación | Tareas |
|---|---|---|---|---|
| CA-01 | Carpeta inexistente y sin constancia: se crean carpeta, `config.json` y el primer `APP_START` | I | `tests/UPlay.Infrastructure.Tests/Datos/PrimerArranqueTests.cs` | T-006, T-007, T-008, T-009 |
| CA-02 | Escritura de `settings` con valores de prueba, reinicio simulado y lectura: los valores se restauran | I | `tests/UPlay.Infrastructure.Tests/Configuracion/JsonConfigStoreTests.cs` | T-008 |
| CA-03 | `config.json` corrupto, versión 2, archivo vacío y archivo de 1 MB+1 byte. Se restaura la predeterminada, se conserva la copia y se registran `CONFIG_CORRUPT` y `CONFIG_BACKUP` | I | `…/JsonConfigStoreTests.cs`, `…/StartupServiceTests.cs` | T-008, T-009 |
| CA-04 | Una prueba por evento obligatorio (8 casos): nivel, UTC y `seq` presentes. Caso adicional: fallo de escritura no lanza excepción, no escribe evento y queda registrado en memoria para el aviso (PQ-06) | U + I | `tests/UPlay.Infrastructure.Tests/Registro/EventosObligatoriosTests.cs` | T-004, T-009, T-010, T-011, T-012, T-014 |
| CA-05 | Límite de prueba (p. ej. 2 KB por archivo y 3 archivos). Se escriben entradas hasta superar el límite. Se elimina el archivo más antiguo por `seq`, el activo permanece y la sesión continúa | I | `tests/UPlay.Infrastructure.Tests/Registro/RotacionTests.cs` | T-005 |
| CA-06 | Secretos ficticios (`0123456789ABCDEF0123456789ABCDEF`, `Bearer ficticio…`) en `config.json`, registros y excepciones. El paquete no contiene ninguno de los patrones S-1 a S-5 | I | `tests/UPlay.Infrastructure.Tests/Diagnosticos/PaqueteDiagnosticosTests.cs` | T-011 |
| CA-07 | (a) Automatizada: un segundo proceso de prueba no adquiere el mutex y termina sin escribir datos (no crea ni modifica archivos). (b) Restaurar y enfocar la primera instancia: **manual** con la primera ventana minimizada (Mh) | I + Mh | `tests/UPlay.Infrastructure.Tests/Instancia/InstanciaUnicaTests.cs`; verificación manual en C-03 | T-010, T-009, C-03 |
| CA-08 | Excepción inyectada en `UnhandledErrorHandler`: se registra `UNHANDLED_EXCEPTION` con detalle redactado, la configuración no cambia y la función devuelve la opción de aviso. El aviso visual se prueba en el host | U + Mh | `tests/UPlay.Application.Tests/Errores/UnhandledErrorHandlerTests.cs` | T-014, C-03 |
| CA-09 | (a) U: el ViewModel de navegación expone las siete secciones en orden. (b) Mh: se ven en la ventana | U + Mh | `tests/UPlay.App.Tests/Navegacion/NavegacionViewModelTests.cs` (proyecto de prueba del host, condicionado a PQ-01) | C-01, C-06 |
| CA-10 | (a) A: ningún proyecto de SPEC-001 referencia `System.Net.*`. (b) M: captura de conexiones del proceso durante arranque, navegación por las siete secciones y reposo | A + M | `tests/UPlay.Infrastructure.Tests/Arquitectura/SinRedTests.cs`; C-06 | T-015, C-06 |
| CA-11 | Versión visible en Configuración igual a `AppInfo.Version`. (a) U: `AppInfo` coincide con la versión del ensamblado. (b) Mh: el texto aparece en la página | U + Mh | `tests/UPlay.Application.Tests/AppInfoTests.cs`; C-05 | T-002, C-05 |
| CA-12 | (a) U: el catálogo `UiText` no tiene claves vacías ni duplicadas. (b) Escaneo de literales en XAML (`Text`, `Content`, `Header`, `PlaceholderText`) y en C# de UI que no pasen por `UiText`. (c) M: revisión del idioma | U + M | `tests/UPlay.Application.Tests/Textos/UiTextTests.cs`; escaneo en C-01 | T-013, C-01 |
| CA-13 | Medición del tiempo hasta el primer fotograma de la ventana en el equipo de referencia (Q2): arranque en frío, cinco repeticiones, valores registrados | M | Registro en `docs/specs/001-fundacion-arquitectonica/context.md` o registro de verificación (C-06) | C-06 |
| CA-14 | Con red desactivada: arranque, siete secciones, guardado de configuración y exportación. (a) A: sin referencias de red (CA-10). (b) M: desactivar la red y ejecutar el flujo | A + M | C-06 | T-015, C-06 |
| CA-15 | Excepción con secreto ficticio: el registro y el mensaje de error no lo contienen. Igual que CA-06 para el registro | U + I | `tests/UPlay.Infrastructure.Tests/Seguridad/RedactorTests.cs`, `…/Registro/EventosObligatoriosTests.cs` | T-003, T-004, T-014 |
| CA-16 | Tras crear la carpeta: `AreAccessRulesProtected` es falso, y las reglas coinciden con las heredadas del directorio padre (perfil, carpeta temporal de prueba). Sin reglas añadidas por la app | I | `tests/UPlay.Infrastructure.Tests/Datos/PermisosTests.cs` | T-007 |
| CA-17 | Ruta con acentos y eñe (`C:\Pruebas\Usuário-Ñandú\…`) como base inyectada: la carpeta se crea, se escriben configuración y registro y se leen. Perfil real: manual con consentimiento (PQ-09) | I | `tests/UPlay.Infrastructure.Tests/Datos/RutaNoAsciiTests.cs` | T-007 |
| CA-18 | (a) U: tabla de `DataFolderDecision`: carpeta ausente con constancia produce `AskUser` y no crea nada. (b) I: flujo de `StartupService` con carpeta eliminada tras un arranque previo. (c) Mh: diálogo con opciones (C-04) | U + I + Mh | `tests/UPlay.Application.Tests/Arranque/DataFolderDecisionTests.cs`; `…/StartupServiceTests.cs` | T-006, T-009, C-04 |
| CA-19 | **Diferida a SPEC-015.** SPEC-001 no implementa desinstalación ni borrado de la carpeta. La prueba de desinstalación pertenece a SPEC-015 (PQ-03) | — | SPEC-015 | PQ-03 |
| CA-20 | Cancelación a mitad de exportación y `IOException` simulado (disco lleno): no queda carpeta final ni `.partial`; las carpetas `tmp\export-<guid>` se borran; el destino dentro de la carpeta de datos se rechaza | I | `tests/UPlay.Infrastructure.Tests/Diagnosticos/ExportacionAtomicaTests.cs` | T-012 |

### 8.2 Otras pruebas

- **Concurrencia de escritura del registro:** muchas entradas desde varios hilos. No se pierde ninguna y `seq` es estrictamente creciente (T-004).
- **Latencia del hilo de interfaz (RNF-02):** medición de encolado de entradas y escrituras de configuración y exportación. Umbral 100 ms. La medición se registra; no se declara cumplida sin evidencia (constitución §6 punto 24). Tarea T-004 con prueba de encolado y, en C-06, medición en el host.
- **Registro con permisos insuficientes (fallo de escritura):** la app no lanza excepciones, el arranque continúa y se muestra aviso discreto (sección 8 de la spec).

### 8.3 Resultado de la verificación del host (2026-12-29)

Equipo de prueba: Windows 11 26H2 (build 26300.10251 x64), .NET SDK 10.0.405 y `Microsoft.WindowsAppRuntime.2` 2.7.2.0 x64/x86. No se reproduce en este documento ninguna ruta real de usuario.

- **Compilación y pruebas automatizadas:** `dotnet build UPlay.sln` con 0 errores y 0 advertencias; 51/51 pruebas en `UPlay.Application.Tests`, 118/118 en `UPlay.Infrastructure.Tests` y 52/52 en `UPlay.App.Tests`. Los proyectos `UPlay.App` y `UPlay.App.Tests` están en `UPlay.sln`.
- **T-018 (H-01, H-02, H-03; CA-01/CA-16 en el host):** al ejecutar `UPlay.App.exe` se crearon `config.json`, `logs\gamehub-000001.log` y `tmp\` directamente en `%LOCALAPPDATA%\GAME HUB`. La ruta devuelta por `Environment.GetFolderPath(LocalApplicationData)` fue la ruta real y no apareció ninguna carpeta `Packages\...` de GAME HUB. `HKCU\Software\GAME HUB` recibió `FirstRunUtc` y `LastKnownPath`, que se leyeron en esa misma clave. No se creó ninguna ruta de datos fuera de `%LOCALAPPDATA%\GAME HUB`.
- **T-019 (H-04; RF-10, CA-07 parcial):** el registro mostró `APP_START` con `GAME HUB 0.1.0` y, tras cerrar la ventana, `APP_STOP`. Una segunda ejecución terminó con código 0 sin abrir ventana y el registro de la primera instancia recibió `SECOND_INSTANCE`; con la primera ventana minimizada, la segunda instancia la restauró y la puso en primer plano. El evento `SECOND_INSTANCE` lo escribe la instancia principal al recibir la activación redirigida, para no compartir el archivo de registro abierto con la segunda instancia. El estado oculto/bandeja queda pendiente de PQ-07.
- **Pendiente de verificación manual (T-022/C-06 y Mh de T-019, T-020 y T-021):** aviso visual de error con dos opciones, diálogo de carpeta ausente, página Configuración en la interfaz, siete secciones visibles, revisión manual del idioma, CA-10 y CA-14 con red desactivada, CA-13, CA-17 (sujeta a PQ-09) y RNF-02.
- **Actualización 2026-12-30 (correcciones de auditoría M-01 a M-08):** la auditoría independiente no encontró hallazgos críticos ni altos y señaló 8 medios y 18 bajos. Se aplicaron los 8 medios y el tiempo máximo en la coordinación del mutex (B-01). Build con 0 errores y 0 advertencias; 54/54 pruebas en `UPlay.Application.Tests`, 132/132 en `UPlay.Infrastructure.Tests` y 55/55 en `UPlay.App.Tests` (241 en total). No cambia el estado de verificación manual de C-06.

---

## 9. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| R-01. El empaquetado MSIX virtualiza AppData y la carpeta de datos queda en `Packages\…\LocalCache` (H-02) | Media | Alto: incumple la regla de ubicación y RF-08 | PQ-01 (modo desempaquetado). C-02 verifica H-01 y H-02. Cualquier cambio exige volver a Borrador |
| R-02. La constancia en HKCU se pierde o se borra y el sistema trata la instalación como primer arranque | Baja | Medio: se crea una carpeta vacía sin aviso | Se documenta. No borra datos. Si la carpeta sigue existiendo, no se crea nada |
| R-03. HKCU no es legible y el sistema pide decisión de usuario sin motivo | Baja | Bajo | Tratado como constancia existente (sección 5.1). Aviso de CA-18 |
| R-04. El evento `LOG_WRITE_FAILURE` no puede escribirse si el disco falla (contradicción de la spec) | Resuelto | Medio | PQ-06: el fallo no se escribe en disco; se avisa en la barra superior y la spec se revisó (RF-06) |
| R-05. El arranque en 5 s (RNF-01) no se cumple en el equipo de referencia o no se puede medir de forma repetible | Media | Medio | Medición real en C-06. No se declara cumplido sin registro |
| R-06. La redacción por patrones deja pasar secretos con formato no previsto o marca falsos positivos | Media | Alto | Patrones revisados en cada spec con credenciales. Pruebas con valores ficticios. La protección principal es no escribir secretos |
| R-07. Cambios de versiones de Windows App SDK 2.7.x o .NET 10.0.x rompen la compilación | Media | Medio | CPM con versiones fijas. `global.json` con `latestPatch`. Actualizaciones solo con confirmación |
| R-08. La versión mínima Windows 11 25H2 queda sin soporte en octubre de 2027 | Cierta | Medio | Revisar la versión mínima en la siguiente spec de distribución (SPEC-015) |
| R-09. El mutex no cubre varias sesiones de la misma cuenta (RDP) | Baja | Bajo | H-06 verificada en T-010 (2026-12-26): `Local\` se limita a la sesión de Windows. Se acepta que una sesión RDP tenga su propia instancia |
| R-10. La prueba de dos procesos es inestable en CI | Media | Bajo | Timeout explícito. La prueba se repite. Se separa como prueba de integración lenta |
| R-11. La app desempaquetada requiere la instalación previa del runtime de Windows App SDK y del Visual C++ Redistributable | Alta | Medio | Requisito documentado (sección 6.3). Instalación encadenada en SPEC-015 |
| R-12. Las pruebas de ruta con acentos usan una carpeta simulada y no el perfil real | Media | Bajo | Perfil real solo con consentimiento (PQ-09) |
| R-13. CA-07 exige la primera instancia «oculta» y ese estado depende de SPEC-014 | Alta | Bajo | PQ-07 |
| R-14. La documentación de .NET no garantiza explícitamente que `File.Move(overwrite: true)` sea atómico en NTFS (H-05) | Baja | Medio | El archivo temporal está en la misma carpeta y volumen; la atomicidad del renombrado NTFS es una propiedad del sistema de archivos. Si se exige garantía contractual, proponer `ReplaceFile` con aprobación |

---

## 10. Orden de implementación

Dependencias (detalle en `tasks.md`):

```
T-001 → T-002 → { T-003, T-006, T-010, T-013 }
T-003 → T-004 → T-005
T-006 → T-007 → T-008 → T-009 (también requiere T-004 y T-010)
T-003, T-004 → T-014
T-007, T-008 → T-011 → T-012
T-009, T-012 → T-015
T-016 (documentación, en paralelo tras la aprobación del plan)
T-017 → { T-018, T-019, T-021 } → T-020 → T-022 (C-06)
```

Paralelismo:

- **Fase 1:** T-001, luego T-002.
- **Fase 2:** T-003, T-006, T-010 y T-013 en paralelo (archivos disjuntos).
- **Fase 3:** T-004 y T-007 en paralelo. Después, T-005 y T-008 en paralelo.
- **Fase 4:** T-014 y T-009. Después T-011, T-012 y T-015.
- **Documentación:** T-016 en paralelo a cualquier fase.
- **Fase host:** PQ-01, PQ-02, PQ-04 y PQ-06 están resueltas (2026-12-26) y el usuario confirmó el inicio de la fase host el 2026-12-29. **C-01 a C-05 se emitieron como T-017 a T-021 y se implementaron el 2026-12-29.** Añadieron `Microsoft.WindowsAppSDK` 2.7.2 y `CommunityToolkit.Mvvm` 8.4.2 a `Directory.Packages.props` (ya previstos en §6.2); el runtime de Windows App SDK 2.7.2 ya estaba instalado (§6.3). C-06 (T-022) sigue dependiendo de T-017 a T-021 y de PQ-07, PQ-08 y PQ-09.

Limitación de subagentes (AGENTS §5): máximo tres exploraciones en paralelo, un único agente de investigación activo y ningún par de implementadores modificando los mismos archivos.

---

## 11. Criterios de verificación

La spec pasa a **Verificada** (con confirmación del usuario) solo si:

1. Todas las pruebas automatizadas de las tareas T-001 a T-021 se han ejecutado y están en verde. El registro indica resultados reales, no previstos.
2. Todas las pruebas manuales de C-01 a C-06 se han ejecutado y su resultado consta en el registro de verificación. Las mediciones de RNF-01 (CA-13) tienen valores registrados.
3. Las hipótesis H-01 a H-06 han sido verificadas o sustituidas por una decisión documentada. Si H-02 se confirma, la regla de ubicación está resuelta con la opción elegida por el usuario.
4. Cada CA de la sección 8.1 tiene su evidencia, salvo CA-19 (diferido a SPEC-015 con confirmación de PQ-03).
5. Las preguntas PQ-01, PQ-02, PQ-04 y PQ-06 están resueltas por el usuario.
6. Las dependencias de paquetes están fijadas en `Directory.Packages.props` con las versiones del plan. Cualquier cambio exige confirmación.
7. Sin telemetría, sin red y sin secretos en registros ni en paquetes, según la prueba A y las capturas manuales.

**Estado de verificación (actualizado el 2026-12-30):** las pruebas automatizadas de T-001 a T-021 están en verde (54 + 132 + 55 = 241, incluidas las correcciones de auditoría) y la verificación del host de T-018 y de parte de T-019 consta en §8.3. **La spec aún no puede pasar a Verificada:** faltan las pruebas manuales y mediciones de C-06 (T-022), H-02 no se probó en modo empaquetado (fuera de alcance por PQ-01) y las preguntas PQ-03, PQ-05, PQ-07, PQ-08 y PQ-09 siguen pendientes.

---

## 12. Preguntas abiertas

Estas preguntas no se resuelven por delegación. Son del usuario. Las recomendaciones son orientativas.

| ID | Pregunta | Recomendación | Bloquea |
|---|---|---|---|
| PQ-01 | **Modo de ejecución y empaquetado en SPEC-001.** ¿La app se ejecuta desempaquetada y dependiente del framework (`WindowsPackageType=None`) o empaquetada en MSIX? | **Resuelta por el usuario el 2026-12-26:** desempaquetada, dependiente del framework, con auto-inicialización del Bootstrapper. Evita la virtualización de AppData (H-02). El empaquetado MSIX queda para SPEC-015 | Tareas C-01 a C-06, verificación de H-01 y H-02, cierre de CA-01 y CA-16 en el host |
| PQ-02 | **Significado de «localizar la carpeta anterior» (RF-03, Q5).** Sin configuración de ruta, ¿qué hace la app? | **Resuelta por el usuario el 2026-12-26:** mostrar la última ruta conocida (`LastKnownPath`), abrir la carpeta padre en el Explorador y ofrecer «Reintentar». No copiar ni mover datos automáticamente. «Iniciar de cero» crea la carpeta vacía en la ruta esperada sin borrar nada (E-02) | C-04 y el cierre de CA-18 de extremo a extremo |
| PQ-03 | **CA-19 depende de SPEC-015.** ¿Confirmas que SPEC-015 incluirá la prueba de que la desinstalación no borra la carpeta de datos, y que SPEC-001 no implementa desinstalación? | Sí. CA-19 queda como trazabilidad pendiente en SPEC-015 | Trazabilidad completa de CA-19. No bloquea tareas |
| PQ-04 | **Versión mínima de Windows 11 (RNF-07).** ¿Confirmas Windows 11 25H2 (build 26200) como mínimo? | **Resuelta por el usuario el 2026-12-26:** Windows 11 25H2 (build 26200) o posterior. Ver fuentes de la sección 6.1 | C-01 (`TargetPlatformMinVersion`, `app.manifest`) |
| PQ-05 | **Ediciones de Windows (RNF-07).** ¿Se declara soporte para Enterprise, Education o LTSC? La investigación no las ha verificado | No declararlas. Solo Home y Pro según la fuente de la sección 6.1 | La redacción final de RNF-07 al cierre. No bloquea tareas |
| PQ-06 | **Fallo de escritura del registro (RF-06).** Si el disco no se puede escribir, el evento `LOG_WRITE_FAILURE` no puede guardarse en disco. ¿Qué se espera? | **Resuelta por el usuario el 2026-12-26:** el evento no se guarda en disco; el fallo se comunica con un aviso en la barra superior. Se revisó la spec (RF-06) y se eliminó `LOG_WRITE_FAILURE` de los eventos obligatorios | Test de CA-04 para el fallo de escritura (T-004) |
| PQ-07 | **CA-07 y el estado «oculto».** La spec pide verificar con la primera instancia «minimizada y oculta». El estado oculto depende de la bandeja (SPEC-014). | Verificar en SPEC-001 con la ventana minimizada. El estado oculto se verifica en SPEC-014 | Solo el cierre completo de CA-07 |
| PQ-08 | **Equipo de referencia para CA-13 (RNF-01).** ¿Quién mide y en qué equipo? | El equipo de referencia de RNF-01, con medición en el equipo del usuario, registrada en el registro de verificación | C-06 (cierre de CA-13). No bloquea tareas |
| PQ-09 | **Perfil real con acentos (CA-17).** Probar con un perfil real exige crear una cuenta de Windows. ¿Autorizas esa acción? | Prueba con carpeta simulada en T-007. Perfil real solo con autorización explícita (AGENTS §3.2) | Solo la verificación manual de CA-17 |

Otros puntos a registrar en `docs/decisions/README.md` por el agente principal (no los registra `planner`):

- PQ-01 a PQ-06 como `P-NNN`, si el agente principal lo considera.
- Actualizar en la spec el campo «Plan técnico» (`Pendiente`) cuando el plan esté en revisión. La spec no la modifica `planner`.

---

## Anexo A. Fuentes consultadas

Consultadas el **2026-12-26**, salvo las fuentes 20 y 24 a 26 (T-011 y fase host, consultadas el **2026-12-29**).

1. Microsoft Learn. *Latest Windows App SDK downloads*. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads (actualizada 2026-12-08). Versión estable 2.7.2 (12/08/2026). [V]
2. Microsoft Learn. *Build desktop Windows apps with the Windows App SDK*. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/ (actualizada 2026-09-10). WinUI 3 incluido. [V]
3. Microsoft Learn. *Windows App SDK and supported Windows releases*. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/support (actualizada 2026-09-24). Win10 1809 o posterior. Win11 25H2 (build 26200), GA fin 2027-10-12. [V]
4. Microsoft Learn. *Windows 11 Home and Pro — Microsoft Lifecycle*. https://learn.microsoft.com/en-us/lifecycle/products/windows-11-home-and-pro (actualizada 2026-09-29). 24H2 fin 10/14/2026; 25H2 fin 10/13/2027. [V]
5. Microsoft .NET. *Download .NET 10.0*. https://dotnet.microsoft.com/en-us/download/dotnet/10.0. Runtime 10.0.16 y SDK 10.0.405 (diciembre de 2026). [V]
6. Microsoft Learn. *Windows App SDK deployment guide for framework-dependent unpackaged apps*. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/deploy-unpackaged-apps (actualizada 2026-11-20). .NET 6 o posterior. Visual C++ Redistributable. Instalador y paquetes MSIX. [V]
7. Microsoft Learn. *Initialize the Windows App SDK Framework package dynamically*. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/use-windows-app-sdk-run-time (actualizada 2026-11-20). `WindowsPackageType=None` activa la auto-inicialización. [V]
8. Microsoft Learn. *Windows App SDK deployment guide for self-contained apps*. https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/self-contained-deploy/deploy-self-contained-apps (actualizada 2026-11-20). Propiedad `WindowsAppSDKSelfContained`. Empaquetado de runtime en la app. [V]
9. Microsoft Learn. *Understanding how packaged desktop apps run on Windows*. https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-behind-the-scenes (actualizada 2026-10-12). Virtualización de AppData para apps «virtualized». No detalla WinUI 3 empaquetada. [V para lo que describe; H-02 pendiente]
10. Microsoft Learn. *Build your first WinUI app*. https://learn.microsoft.com/en-us/windows/apps/get-started/start-here (actualizada 2026-12-16). .NET 10 SDK. [V]
11. NuGet. *Microsoft.WindowsAppSDK 2.7.2*. https://www.nuget.org/packages/Microsoft.WindowsAppSDK (12/8/2026). [V]
12. NuGet. *CommunityToolkit.Mvvm 8.4.2*. https://www.nuget.org/packages/CommunityToolkit.Mvvm (3/25/2026). MIT. [V]
13. NuGet. *xunit.v3 4.0.4*. https://www.nuget.org/packages/xunit.v3 (12/4/2026). Apache-2.0. [V]
14. NuGet. *Microsoft.NET.Test.Sdk 18.13.0*. https://www.nuget.org/packages/Microsoft.NET.Test.Sdk (12/8/2026). MIT. [V]
15. NuGet. *Microsoft.EntityFrameworkCore.Sqlite 10.0.16 y 11.0.1*. https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite/10.0.16 (12/8/2026). Referencia para SPEC-002. [V]
16. Microsoft Learn. *SQLite Database Provider — EF Core*. https://learn.microsoft.com/en-us/ef/core/providers/sqlite/ (actualizada 2026-12-15). SQLite 3.46.1 o posterior. [V] (referencia SPEC-002)
17. Microsoft Learn. *File.Move Method (System.IO)*, .NET 10. https://learn.microsoft.com/en-us/dotnet/api/system.io.file.move?view=net-10.0 (actualizada 2026-10-16, consultada 2026-12-26). `Move(origen, destino, overwrite: true)` reemplaza el destino. [V] (H-05)
18. Microsoft Learn. *MoveFileExW function (winbase.h)*. https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw (actualizada 2025-07-01, consultada 2026-12-26). `MOVEFILE_REPLACE_EXISTING` y movimiento entre volúmenes. [V] (H-05)
19. Microsoft Learn. *Moving and Replacing Files*. https://learn.microsoft.com/en-us/windows/win32/fileio/moving-and-replacing-files (actualizada 2025-03-12, consultada 2026-12-26). `ReplaceFile` y `MoveFileEx`. [V] (H-05)
20. Microsoft Learn. *User Account Control for Game Developers*. https://learn.microsoft.com/en-us/windows/win32/dxtecharts/user-account-control-for-game-developers (actualizada 2025-07-24, consultada 2026-12-29). Un usuario estándar tiene acceso de lectura a todas las claves del registro; la escritura solo se concede en HKCU. [V] (T-011: lectura de HKLM sin elevación)
24. Microsoft Learn. *App instancing with the Windows App SDK*. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/applifecycle/applifecycle-instancing (consultada 2026-12-29). Instancia única y objeto `AppInstance`; base para la redirección de activación del host. [V]
25. Microsoft Learn. *Single-instancing in a WinUI app*. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/applifecycle/applifecycle-single-instance (consultada 2026-12-29). Patrón oficial: `FindOrRegisterForKey`, evento `Activated`, redirección desde la segunda instancia y espera con `CoWaitForMultipleObjects`. [V] (H-04 verificada en T-019)
26. Microsoft Learn. *FolderPicker class (Microsoft.Windows.Storage.Pickers)*. https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.windows.storage.pickers.folderpicker?view=windows-app-sdk-2.0 (consultada 2026-12-29). Selector de carpeta de Windows App SDK 2.x usado en Configuración. [V]

**Fuentes comunitarias (solo apoyan la hipótesis H-02; no son fuentes oficiales):**

21. Stack Overflow, pregunta 74634728 (2022-11-30, editada 2023-07-07). Redirección de escrituras de AppData en apps WinUI 3 empaquetadas a `%localappdata%\Packages\<…>\LocalCache\…`. [H]
22. GitHub, microsoft/WindowsAppSDK, Discussion #4195 (2024-02-13). Cambio de `LocalState` a `LocalCache` tras migrar de UWP. [H]
23. GitHub, microsoft/WindowsAppSDK, Discussion #4018 (2023-12-05). Solución por `FileSystemWriteVirtualization` desactivada y capacidad `unvirtualizedResources`. [H]

**No verificado en esta sesión (pendiente):**

- Texto de la licencia de Microsoft.WindowsAppSDK («License Info»).
- ~~Compatibilidad del TFM de WinUI 3 y .NET 10 en la plantilla oficial.~~ Comprobada localmente en T-017 (2026-12-29): compilación y ejecución con `net10.0-windows10.0.26100.0`, .NET SDK 10.0.405 y Windows App SDK 2.7.2; no se consultó la matriz oficial completa.
- ~~Ámbito del mutex por sesión o por cuenta (H-06).~~ Verificado en T-010 (2026-12-26): `Local\` limita el mutex a la sesión de Windows.
- ~~Comportamiento atómico de `File.Move(overwrite: true)` (H-05).~~ Verificado parcialmente en T-008 (2026-12-26): la documentación oficial confirma el reemplazo del destino; la atomicidad es una propiedad del renombrado NTFS y queda como riesgo residual R-14.
- ~~Permisos para leer `DisplayVersion` y `CurrentBuild` de HKLM sin elevación (T-011).~~ Verificado en T-011 (2026-12-29): un usuario estándar tiene acceso de lectura a todas las claves del registro (fuente 20).
- ~~H-01, H-03 y H-04.~~ Verificadas en el host desempaquetado en T-018 y T-019 (2026-12-29); ver §5.1 y §8.3. H-02 no se probó en modo empaquetado (fuera de alcance por PQ-01).
- Política oficial de soporte de .NET 10 (la investigación previa la cita de fuente secundaria).
