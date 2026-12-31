# Plan técnico — SPEC-002: Base de datos

| Campo | Valor |
|---|---|
| Estado | Plan aprobado |
| Nivel de trabajo | C |
| Spec aprobada | 2026-12-30 |
| Plan aprobado por el usuario | Sí, 2026-12-31, mensaje «todo aprobado, inicia»; incluye P-005 (EF Core 10.0.16), Q-03 opción A y Q-04 |
| Versiones verificadas | Ver Anexo A (fuentes oficiales consultadas el 2026-12-30) |

> Documento redactado por el agente `planner`. No aprueba nada; el plan lo aprueba el usuario. La spec SPEC-002 está aprobada desde el 2026-12-30, incluida la confirmación explícita de PQ-03 (el MVP no cifra el archivo completo de la base de datos).
>
> Convención de certeza: **[V]** verificado en fuente oficial (ver Anexo A); **[H]** hipótesis pendiente de verificación, comprobada por la tarea indicada; **[R]** recomendación de diseño; **[P]** pendiente de decisión del usuario.
>
> El usuario aprobó el plan el 2026-12-31, incluida **P-005** (**EF Core 10.0.16**), **Q-03 opción A** (con carpeta no escribible, una base con versión anterior que requiere migración no se abre en solo lectura; se avisa y se ofrecen reintentar o cerrar) y **Q-04** (equipo de referencia disponible). **P-006** (límite superior de biblioteca) sigue abierta y no bloquea ninguna tarea: el diseño y las pruebas cubren el mínimo confirmado de 5.000 juegos.

---

## 1. Resumen

SPEC-002 entrega la infraestructura común de la base de datos local de GAME HUB sobre **SQLite** mediante **EF Core 10.0.16** (recomendación para P-005), con una única base por usuario de Windows en la carpeta de datos de SPEC-001 (`%LOCALAPPDATA%\GAME HUB`). El esquema de negocio de cada módulo llega en su propia especificación; aquí se entregan el archivo, su versión, las migraciones atómicas con copia previa, la recuperación, las reglas comunes del modelo, la custodia de credenciales, el registro técnico y las pruebas de capacidad y rendimiento.

Enfoque técnico:

- **Contratos en `UPlay.Application` sin EF Core ni SQLite** (`BaseDatos/`): apertura, recuperación, sesión/estado en ejecución y custodia de credenciales. `StartupService` integra la preparación de la base de datos en el arranque existente; los nuevos resultados se añaden sin romper los contratos de SPEC-001.
- **Implementación en `UPlay.Infrastructure`** (`BaseDatos/`, `Credenciales/`): clasificador de apertura, creación inicial, migraciones EF Core en una transacción SQLite propia, copias previas verificadas, restauración atómica con preservación del archivo dañado, espera máxima de 5 s, modo de solo lectura, guardia de integridad en ejecución y bóveda de credenciales DPAPI + Windows Credential Manager.
- **Arranque sin ventana principal prematura**: se añade una ventana de carga mínima (`StartupWindow`) que muestra el indicador de carga y aloja los diálogos de arranque; la `MainWindow` solo se crea y activa cuando la base de datos está lista (versión actual, migrada o restaurada) o cuando SPEC-001 abre en solo lectura con base legible. Los errores bloqueantes (versión futura, fallo de migración, fallo de copia previa, corrupción, bloqueo) se muestran en la ventana de carga y nunca abren la `MainWindow` con datos incompletos.
- **Reglas comunes verificables** (CA-19): el esquema de producción v1 es una línea base vacía con `PRAGMA application_id` propio y `PRAGMA user_version = 1`; las reglas de identificadores, UTC, duraciones, claves foráneas, procedencia externa e imágenes se expresan como convenciones reutilizables de EF Core y se verifican con un esquema representativo de pruebas (5.000 juegos incluidos) que no fija el esquema de negocio definitivo.
- **Dependencias fijadas centralmente** en `Directory.Packages.props`: `Microsoft.EntityFrameworkCore.Sqlite` 10.0.16, `Microsoft.Data.Sqlite` 10.0.16, `System.Security.Cryptography.ProtectedData` 10.0.16 y, como transitiva fijada, `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14.

## 2. Arquitectura afectada

Según `docs/architecture.md` (Regla R-04 y dependencias permitidas):

| Capa / proyecto | Responsabilidad en SPEC-002 |
|---|---|
| `UPlay.Application` | Contratos (`BaseDatos/`, `Credenciales/`), orquestación del arranque (`StartupService`), resultados de arranque y textos (`UiText`). Sin referencias a EF Core, SQLite, WinUI ni `System.Security.Cryptography.ProtectedData`. |
| `UPlay.Infrastructure` | EF Core 10, SQLite, clasificador y flujos de apertura/migración/recuperación, ficheros de copia y preservación, convenciones del modelo, guardia de integridad, bóveda de credenciales, códigos de evento en `LogWriter`. Referencia `UPlay.Application` y paquetes; no referencia `UPlay.App`. |
| `UPlay.App` | Host WinUI: `StartupWindow` (carga y diálogos de arranque), creación de `MainWindow` solo cuando el arranque de datos termina, diálogos de confirmación de recuperación, avisos de solo lectura e integridad, estados de carga de secciones. |
| Pruebas | `UPlay.Application.Tests` (reglas de arranque con dobles), `UPlay.Infrastructure.Tests` (SQLite real en carpetas temporales, fallos inyectados, concurrencia, capacidad, rendimiento, permisos, credenciales), `UPlay.App.Tests` (textos y ViewModels) y `tests/UPlay.CrashHelper` (proceso auxiliar para CA-14). |

Flujo de arranque ampliado (`StartupService`):

1. Instancia única (sin cambios, SPEC-001).
2. Decisión y estado de la carpeta de datos (`DataFolderLocator` + `DataFolderInitializer`, sin cambios).
3. Preparación de la base de datos (`IDatabaseBootstrapper.PrepareAsync`) con el estado de carpeta obtenido en el paso 2:
   - carpeta no escribible: no se crea ni modifica nada; si hay base legible con versión actual se abre en solo lectura y se devuelve el arranque en solo lectura con sesión de base de datos; si no hay base legible se mantiene el resultado `StartupReadOnly` de SPEC-001.
   - carpeta escribible: clasificación y flujo CU-01/CU-02/CU-03/CU-04/CU-05 o bloqueo.
4. Constancia de primer arranque y carga de configuración (sin cambios; no se modifica ningún archivo si el paso 3 devuelve un resultado bloqueante distinto de solo lectura con base abierta).
5. Registro técnico `APP_START` solo cuando el arranque termina listo o en solo lectura con base utilizable; los eventos de base de datos se registran durante el paso 3 (el `LogWriter` ya está inicializado con la carpeta de datos).
6. `StartupOutcome` resultante:
   - `StartupReady` (ampliado con la sesión de base de datos en una propiedad opcional),
   - `StartupReadOnly` (ampliado con la sesión de base de datos en solo lectura cuando aplica),
   - `StartupDatabaseNeedsRecovery` (ofrece restaurar copia válida o crear base nueva con confirmación explícita),
   - `StartupDatabaseBlocked` (versión futura, fallo de copia previa, fallo de migración, formato desconocido/corrupción no recuperable, bloqueo o permiso agotados, fallo de escritura al crear; con acciones «Reintentar»/«Cerrar» o «Recuperar»),
   - los resultados existentes `StartupNeedsUserDecision` y `StartupSecondInstance` se mantienen.

La recuperación confirmada se ejecuta mediante `IDatabaseRecoveryService` y después se repite la preparación (mismo flujo que reinicia una migración pendiente tras restaurar una copia de versión anterior).

## 3. Archivos

| Acción | Ruta | Propósito |
|---|---|---|
| Crear | `src/UPlay.Application/BaseDatos/DatabaseEnums.cs` | `DatabaseAccessMode`, `DatabaseProblem`, `DatabaseBackupValidity`, `DatabaseCredentialStatus` y estados públicos del dominio de base de datos. |
| Crear | `src/UPlay.Application/BaseDatos/DatabaseModels.cs` | Registros públicos: `DatabaseSessionInfo`, `DatabaseBackupInfo`, `DatabaseRecoveryOffer`, `DatabaseRecoveryResult`, `DatabaseOpenResult` (listo, requiere recuperación, bloqueado), `DatabaseIntegrityFailure`. |
| Crear | `src/UPlay.Application/BaseDatos/IDatabaseBootstrapper.cs` | Puerto de preparación/apertura de la base de datos (clasificación, creación, migración, copia previa, solo lectura). |
| Crear | `src/UPlay.Application/BaseDatos/IDatabaseRecoveryService.cs` | Puerto de restauración de copia válida y creación de base nueva tras daño, con preservación previa del archivo dañado. |
| Crear | `src/UPlay.Application/BaseDatos/IDatabaseSession.cs` | Contrato de la sesión abierta: modo, versión de esquema, estado de integridad, detención de escrituras y fábrica de conexiones/transacciones abstraída para módulos futuros. |
| Crear | `src/UPlay.Application/Credenciales/ICredentialVault.cs` y `CredentialModels.cs` | Custodia de claves/tokens: guardar, leer (configurada/no configurada/ilegible), eliminar; nunca expone secretos en textos de error. |
| Modificar | `src/UPlay.Application/Arranque/StartupService.cs` | Integrar `IDatabaseBootstrapper` en el orden del paso 3 de la sección 2 y registrar eventos de base de datos. |
| Modificar | `src/UPlay.Application/Arranque/StartupOutcome.cs` | Añadir `StartupDatabaseNeedsRecovery`, `StartupDatabaseBlocked` y propiedades opcionales de sesión en `StartupReady`/`StartupReadOnly` sin romper constructores existentes. |
| Modificar | `src/UPlay.Application/Textos/UiText.cs` | Nuevo grupo `BaseDatos` y textos de carga, errores, confirmaciones, solo lectura, integridad y credenciales; alta en `All`/`CreateEntries`. |
| Modificar | `src/UPlay.Application/Eventos/AppEventCode.cs` | Nuevos códigos de evento de base de datos y recuperación (sección 4.6). |
| Crear | `src/UPlay.Infrastructure/BaseDatos/GameHubDbContext.cs` | `DbContext` EF Core 10 con `DatabaseConventions` aplicadas; sin entidades de negocio en producción v1. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseConventions.cs` | Convenciones verificables del modelo (UUID estables, UTC, segundos enteros, FK restrictivas, procedencia externa, imágenes referenciadas) y su comprobación. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/Migrations/20261230000000_InitialBaseline.cs` | Migración EF Core v1 vacía (línea base); no crea tablas de negocio. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/Migrations/GameHubDbContextModelSnapshot.cs` | Instantánea del modelo v1 vacío para futuras migraciones de módulos. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseConstants.cs` | Nombres de archivo/carpetas (`gamehub.db`, `backups`, `backups\damaged`, `tmp`), `ApplicationId` (`0x47485542`, ASCII `GHUB`), versión actual (`1`), formatos de nombre y patrón de marca de ruta. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/SqliteConnectionFactory.cs` | Cadenas de conexión: `Default Timeout=5`, `Pooling=False`, `Foreign Keys=True`, `Mode=ReadOnly` cuando aplica; creación de conexiones y comandos con cancelación acotada. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseMigrationCatalog.cs` | Catálogo inyectable `version -> (migrationId, clase EF)`; producción v1 con la línea base; catálogos de prueba con v2 representativa. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseOpenClassifier.cs` | Clasificación de la base (ausente, dañada/truncada, formato/versión desconocida, futura, actual, anterior migrable o sin migración, bloqueo, permiso) con comprobación de integridad y `user_version`/`application_id`. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseMigrationRunner.cs` | Migración EF Core en transacción SQLite única mediante `IMigrator.GenerateScript(..., NoTransactions)` + `PRAGMA user_version` y verificación posterior. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseBackupManager.cs` | Copia previa con `BackupDatabase`, validación de copias (tamaño, apertura, integridad, versión reconocida), enumeración de la copia válida más reciente y nombres únicos con marca UTC y nonce. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseRecoveryService.cs` | Preservación del archivo dañado en `backups\damaged`, restauración mediante staging verificado y reemplazo atómico/recuperable, creación de base nueva con confirmación y preservación previa. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseBootstrapper.cs` | Implementación de los flujos CU-01 a CU-05/RF-01 a RF-13 sobre el clasificador, migrador, copias y recuperación; registro técnico sanitizado. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseSession.cs` | Sesión abierta en solo lectura o lectura/escritura; semáforo de escritura, ámbitos `IDatabaseWriteScope`, guardia de integridad y evento `IntegrityFailureDetected`; cierre y liberación de conexiones. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/DatabaseFileOperations.cs` | Implementación de `IDatabaseFileOperations` (interfaz interna): copiar, mover, reemplazar, comprobar existencia/tamaño, abrir flujo, enumerar; permite inyectar fallos deterministas en pruebas y no modificar permisos. |
| Crear | `src/UPlay.Infrastructure/BaseDatos/SqliteErrorTranslator.cs` | Traducción de `SqliteException`/`IOException`/`UnauthorizedAccessException` a problemas de dominio (`Locked`, `IntegrityFailure`, `SpaceOrDisk`, `AccessDenied`, `Unknown`) sin exponer mensajes técnicos en la interfaz. |
| Crear | `src/UPlay.Infrastructure/Credenciales/WindowsCredentialVault.cs` | Implementación de `ICredentialVault`: cifrado del secreto con DPAPI `CurrentUser`, almacenamiento en Windows Credential Manager (`CredWriteW`/`CredReadW`/`CredDeleteW`, `CRED_TYPE_GENERIC`), límites documentados y resultado «no configurada» ante secreto ilegible. |
| Crear | `src/UPlay.Infrastructure/Credenciales/NativeCredentialMethods.cs` | Declaraciones P/Invoke de `advapi32` para Credential Manager y gestión segura de memoria nativa (`CredFree`, borrado de buffers). |
| Modificar | `src/UPlay.Infrastructure/Registro/LogWriter.cs` | Mapeo explícito en `CodeText` de todos los códigos nuevos y sanitización de detalles (solo nombre de archivo relativo, jamás rutas absolutas). |
| Crear | `src/UPlay.App/StartupWindow.xaml` y `StartupWindow.xaml.cs` | Ventana mínima de carga con `ProgressRing` y texto de carga; aloja los diálogos de arranque y recuperación; no muestra datos ni navegación. |
| Modificar | `src/UPlay.App/UPlay.App.csproj` | Incluir `StartupWindow.xaml` y los recursos nuevos del host. |
| Crear | `src/UPlay.App/ViewModels/StartupViewModel.cs` | Estado de carga, aviso de carga lenta y texto de carga de la ventana de arranque. |
| Crear | `src/UPlay.App/Arranque/StartupOutcomeRouter.cs` | Decisión pura (sin WinUI) que mapea cada `StartupOutcome` a: mostrar `StartupWindow`/`MainWindow`, tipo de diálogo, acciones disponibles y textos; base de las pruebas de «no abre ventana principal». |
| Modificar | `src/UPlay.App/App.xaml.cs` | Crear/activar `StartupWindow` al inicio; crear `MainWindow` solo cuando el resultado permite abrirla; mostrar diálogos de recuperación/versión futura/bloqueo en `StartupWindow`; suscribir aviso de integridad en ejecución y detener escrituras. |
| Modificar | `src/UPlay.App/Hosting/AppServices.cs` | Componer `GameHubDbContext`, fábrica SQLite, clasificador, migrador, copias, recuperación, `DatabaseSession`, bóveda de credenciales y `StartupService` ampliado; liberar la sesión al cerrar. |
| Modificar | `src/UPlay.App/ViewModels/MainWindowViewModel.cs` | Aviso de solo lectura de base de datos, aviso de fallo de integridad y textos de carga de secciones; sin lógica de EF Core. |
| Modificar | `src/UPlay.App/MainWindow.xaml` | Mostrar avisos de integridad/solo lectura de datos si procede; la ventana ya no se usa como pantalla de carga inicial. |
| Modificar | `Directory.Packages.props` | Fijar versiones de EF Core/SQLite/ProtectedData/transitivas (sección 6). |
| Modificar | `src/UPlay.Infrastructure/UPlay.Infrastructure.csproj` | Referencias a `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.Data.Sqlite`, `System.Security.Cryptography.ProtectedData`. |
| Modificar | `UPlay.sln` | Incluir el proyecto auxiliar `tests/UPlay.CrashHelper/UPlay.CrashHelper.csproj`. |
| Crear | `tests/UPlay.CrashHelper/UPlay.CrashHelper.csproj` y `Program.cs` | Proceso auxiliar `net10.0-windows` que abre la base, inicia una transacción de prueba, señala un archivo y espera para ser terminado de forma forzada (CA-14). |
| Crear | `tests/UPlay.Infrastructure.Tests/BaseDatos/…` | Pruebas de integración de apertura, migración, copias, recuperación, concurrencia, bloqueo, permisos, integridad, registro, credenciales, capacidad y rendimiento (sección 8). |
| Crear | `tests/UPlay.Application.Tests/BaseDatos/…` | Pruebas de `StartupService` con dobles del puerto de base de datos y de los resultados de arranque. |
| Crear | `tests/UPlay.App.Tests/Arranque/StartupViewModelTests.cs` | Pruebas de estado de carga y textos de la ventana de arranque y avisos. |
| Crear | `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs` | Pruebas de que los resultados bloqueantes/de recuperación no abren `MainWindow` y de las acciones ofrecidas. |
| Modificar | `tests/UPlay.Application.Tests/Arranque/StartupServiceTests.cs` | Adaptar constructores al nuevo puerto de base de datos manteniendo los casos de SPEC-001. |
| Modificar | `tests/UPlay.Infrastructure.Tests/Arranque/StartupServiceIntegracionTests.cs` | Añadir integración del arranque con base de datos real y ampliar los dobles existentes. |
| Modificar | `tests/UPlay.App.Tests/Textos/EscaneoTextosTests.cs` | Incluir `StartupWindow.xaml` en el escaneo de textos visibles. |

## 4. Interfaces y contratos

### 4.1 Principios

- Los contratos viven en `UPlay.Application` (`BaseDatos/` y `Credenciales/`) y no usan tipos de EF Core, `Microsoft.Data.Sqlite`, WinUI ni `ProtectedData`. Las firmas son orientativas en este plan; el implementador mantiene los nombres y responsabilidades y puede ajustar detalles de firma sin cambiar el comportamiento.
- Nada de lo existente en SPEC-001 se rompe: los constructores posicionales de `StartupOutcome` se conservan y las ampliaciones son propiedades `init` opcionales. Los dobles de prueba de `StartupService` se actualizan para el nuevo puerto.
- Los puertos no exponen rutas absolutas ni nombres de archivo completos hacia la interfaz; las rutas solo se manejan en Infrastructure y en el host para operaciones de archivo delegadas.
- Los errores de dominio usan enumerados; la interfaz traduce por `UiText`. Los textos técnicos de excepción nunca llegan a la vista (RNF-06).

### 4.2 Contratos de base de datos

```csharp
namespace UPlay.Application.BaseDatos;

public enum DatabaseAccessMode { ReadWrite, ReadOnly }

public enum DatabaseProblem
{
    None,
    Missing,                         // no existe gamehub.db
    Corrupt,                         // integrity_check != ok o página inválida
    Truncated,                       // archivo de tamaño 0 o incompleto
    UnknownFormat,                   // cabecera SQLite ausente o application_id ajeno
    UnknownVersion,                  // user_version no está en el catálogo
    OlderVersionWithoutMigration,    // versión anterior sin migración en el catálogo
    FutureVersion,                   // versión posterior a la admitida
    MigrationFailed,
    BackupFailed,                    // no se pudo crear o validar la copia previa
    Locked,                          // bloqueo agotó los 5 s
    AccessDenied,                    // permiso de lectura/escritura denegado
    DiskFullOrIoError,               // espacio, disco o E/S durante escritura
    FolderNotWritable,               // carpeta de datos no escribible (RF-01)
    WritableRequiredForMigration,    // solo lectura con versión anterior migrable (Q-03)
    PreserveDamagedFailed,           // no se pudo preservar el archivo dañado antes de sustituir
    RestoreFailed,                   // fallo al preparar, validar o reemplazar la restauración
    IntegrityFailureDuringUse        // RF-18
}

public enum DatabaseRecoveryKind
{
    DamagedFile,           // base existente dañada, truncada o formato desconocido
    MissingWithCopies,     // no existe base pero hay copias (válidas o no)
    UnknownOlderVersion    // versión anterior sin migración (se trata como dañada)
}

public sealed record DatabaseSessionInfo(
    DatabaseAccessMode Mode,
    int SchemaVersion,
    bool CreatedNew);

public sealed record DatabaseBackupInfo(
    string FileName,          // solo nombre relativo dentro de backups\
    DateTimeOffset CreatedUtc,
    int SchemaVersion,
    long SizeBytes);

public sealed record DatabaseRecoveryOffer(
    DatabaseRecoveryKind Kind,
    bool HasValidBackup,
    DatabaseBackupInfo? LatestValidBackup,
    bool CanCreateNewEmpty);

public abstract record DatabaseOpenResult;

public sealed record DatabaseOpened(
    DatabaseSessionInfo Info,
    IDatabaseSession Session) : DatabaseOpenResult;

public sealed record DatabaseRecoveryRequired(
    DatabaseRecoveryOffer Offer) : DatabaseOpenResult;

public sealed record DatabaseBlocked(
    DatabaseProblem Problem,
    bool CanRetry) : DatabaseOpenResult;

public sealed record DatabaseRecoveryResult(
    bool Succeeded,
    DatabaseProblem Problem,
    bool DamagedPreserved,
    bool RestoredFromBackup);

public sealed record DatabaseIntegrityFailure(
    DatabaseProblem Problem,
    DateTimeOffset DetectedUtc);

public interface IDatabaseBootstrapper
{
    // Clasifica y ejecuta CU-01/CU-02/CU-03/CU-04 o decide recuperación/bloqueo.
    // No lanza excepciones de E/S ni de SQLite hacia fuera; las traduce a resultados.
    Task<DatabaseOpenResult> PrepareAsync(DataFolderStatus folderStatus, CancellationToken ct);
}

public interface IDatabaseRecoveryService
{
    // Ejecuta la acción confirmada por el usuario. Revalida la copia elegida antes de usarla.
    Task<DatabaseRecoveryResult> RecoverAsync(
        DatabaseRecoveryAction action,
        string? backupFileName,
        CancellationToken ct);
}

public enum DatabaseRecoveryAction { RestoreLatestValidBackup, CreateNewEmpty }

public interface IDatabaseSession : IAsyncDisposable
{
    DatabaseSessionInfo Info { get; }
    bool WritesAllowed { get; }                 // false en solo lectura y tras fallo de integridad
    DatabaseProblem Health { get; }             // None mientras la sesión es sana
    event Action<DatabaseIntegrityFailure>? IntegrityFailureDetected;

    // Devuelve un ámbito de escritura exclusiva; espera hasta 5 s y falla con DatabaseProblem.Locked.
    // Tras IntegrityFailureDuringUse rechaza la escritura sin tocar el archivo.
    Task<IDatabaseWriteScope> AcquireWriteAsync(CancellationToken ct);

    // Ejecuta PRAGMA integrity_check en segundo plano; si falla, marca la sesión no escribible.
    Task<bool> VerifyIntegrityAsync(CancellationToken ct);
}

public interface IDatabaseWriteScope : IAsyncDisposable
{
    IDatabaseConnection Connection { get; }
}

public interface IDatabaseConnection
{
    // Abstracción mínima para módulos futuros: ejecutar comandos y transacciones sin exponer EF/SQLite.
    Task<int> ExecuteAsync(string sql, IReadOnlyDictionary<string, object?> parameters, CancellationToken ct);
    Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> QueryAsync(
        string sql, IReadOnlyDictionary<string, object?> parameters, CancellationToken ct);
    Task<IAsyncDisposable> BeginTransactionAsync(CancellationToken ct); // confirmada al liberar sin error
}
```

Notas de contrato:

- `IDatabaseSession` es la única vía de acceso de módulos futuros; en esta spec se prueba con el esquema representativo de la sección 5.7 y se deja lista para que los módulos de negocio definan repositorios en Infrastructure.
- `DatabaseOpened.Info.CreatedNew` es `true` en CU-01 y en creación nueva confirmada tras daño (CU-05 sin copia válida); `Mode` es `ReadOnly` en RF-01 con base legible.
- En `DatabaseRecoveryOffer`: `DamagedFile` con copia válida → `HasValidBackup=true`, `CanCreateNewEmpty=false` (solo restaurar o cerrar); `DamagedFile` sin copia válida → `HasValidBackup=false`, `CanCreateNewEmpty=true`; `MissingWithCopies` → `CanCreateNewEmpty=true` siempre y `HasValidBackup` según exista copia válida; `UnknownOlderVersion` → `CanCreateNewEmpty=true` con preservación previa del archivo existente (se trata como dañado según RF-02/RF-07).
- `DatabaseProblem.FolderNotWritable` y `WritableRequiredForMigration` no se devuelven como `DatabaseBlocked` si la base actual se puede abrir en solo lectura; se devuelven como `StartupReadOnly` con o sin sesión según RF-01.

### 4.3 Contratos de arranque

```csharp
// UPlay.Application.Arranque
public sealed record StartupReady(AppConfig Config, ConfigLoadResult LoadResult) : StartupOutcome
{
    public DatabaseSessionInfo? Database { get; init; }
    public IDatabaseSession? DatabaseSession { get; init; }
}

public sealed record StartupReadOnly(string Reason) : StartupOutcome
{
    public DatabaseSessionInfo? Database { get; init; }
    public IDatabaseSession? DatabaseSession { get; init; }
}

public sealed record StartupDatabaseNeedsRecovery(DatabaseRecoveryOffer Offer) : StartupOutcome;

public sealed record StartupDatabaseBlocked(DatabaseProblem Problem, bool CanRetry) : StartupOutcome;
```

Reglas de `StartupService`:

1. El puerto `IDatabaseBootstrapper` se invoca dentro del `Task.Run` existente y siempre con el estado de carpeta calculado en el paso 2.
2. Si `PrepareAsync` devuelve `DatabaseOpened` con `Mode=ReadWrite`, `StartupService` continúa con constancia/configuración y devuelve `StartupReady` con la sesión.
3. Si devuelve `DatabaseOpened` con `Mode=ReadOnly` (carpeta no escribible y base legible), no escribe constancia ni configuración; registra `DATABASE_OPENED_READONLY`; devuelve `StartupReadOnly` con `Reason` de SPEC-001 y la sesión. La interfaz mantiene el aviso de SPEC-001 y muestra datos en solo lectura.
4. Si devuelve `DatabaseRecoveryRequired`, no escribe constancia ni configuración; devuelve `StartupDatabaseNeedsRecovery`.
5. Si devuelve `DatabaseBlocked`, no escribe constancia ni configuración; devuelve `StartupDatabaseBlocked`.
6. Si `PrepareAsync` devuelve un bloqueo `FolderNotWritable` sin base legible, se mantiene el resultado `StartupReadOnly` de SPEC-001 sin sesión.
7. `APP_START` se registra solo cuando el resultado es `StartupReady` o `StartupReadOnly` con base abierta; nunca en resultados bloqueantes ni de recuperación.

Flujo de la interfaz (`App.xaml.cs`):

- `StartupWindow` se crea y activa al comenzar `LaunchAsync`; muestra `ProgressRing` y texto de carga («Preparando la base de datos…» / «Abriendo la base de datos…» / «Actualizando la base de datos…» según fase notificada por `StartupService` o texto genérico de carga). `StartupWindow` no contiene navegación ni datos.
- Los diálogos de primer arranque de SPEC-001 (carpeta faltante, solo lectura) se muestran sobre `StartupWindow` mediante el mismo `_dialogGate`.
- `StartupReady` o `StartupReadOnly` con base abierta: se crea y activa `MainWindow`, se cierra `StartupWindow` sin cerrar la aplicación y se muestran los avisos correspondientes.
- `StartupDatabaseNeedsRecovery`: diálogo en `StartupWindow` con el texto de confirmación exigido (antigüedad de la copia, reemplazo de datos actuales, posible pérdida de datos posteriores, conservación del archivo dañado) y acciones «Restaurar copia» / «Crear base nueva» / «Cerrar» según `Offer`. Al confirmar, se llama a `IDatabaseRecoveryService.RecoverAsync` fuera del hilo de interfaz y se repite `RunStartupAttemptAsync`. Si falla, se muestra el aviso de fallo con «Reintentar» / «Cerrar» sin modificar nada más.
- `StartupDatabaseBlocked`: `FutureVersion` muestra el aviso de versión más reciente y solo «Cerrar»; `BackupFailed`, `MigrationFailed`, `Locked`, `AccessDenied` y `DiskFullOrIoError` muestran aviso con «Reintentar» / «Cerrar»; el resto de bloqueos muestran aviso comprensible y «Cerrar». Nunca se crea `MainWindow`.
- `StartupSecondInstance` y `StartupNeedsUserDecision` conservan el comportamiento de SPEC-001 sobre `StartupWindow`.
- La decisión de qué ventana, diálogo y acciones mostrar se aísla en `StartupOutcomeRouter` (`src/UPlay.App/Arranque/StartupOutcomeRouter.cs`), sin dependencias de WinUI, para probar que ningún resultado bloqueante, de recuperación o de duda abre `MainWindow`.

### 4.4 Sesión en ejecución, concurrencia e integridad (RF-11, RF-18)

- `IDatabaseSession` se crea al abrir con éxito; la retiene `AppServices` y se libera al cerrar la aplicación o antes de reemplazar el archivo.
- Las escrituras adquieren `IDatabaseWriteScope` con un `SemaphoreSlim(1,1)` por sesión y una transacción SQLite `BEGIN IMMEDIATE`; las lecturas usan conexiones propias en modo lectura/escritura sin bloquear al lector.
- Cada operación tiene como límite 5 s: `Default Timeout=5` en la cadena de conexión y `CancellationTokenSource(TimeSpan.FromSeconds(5))` en comandos/transacciones. Si SQLite devuelve `SQLITE_BUSY`/`SQLITE_LOCKED` se traduce a `DatabaseProblem.Locked`; la interfaz muestra aviso comprensible y nunca fuerza la escritura.
- `Pooling=False` evita conexiones reutilizadas con modos o archivos obsoletos al reemplazar/restaurar y permite cerrar todos los manejadores antes de operaciones de archivo. Antes de copiar, restaurar o crear se llama a `SqliteConnection.ClearAllPools()` por seguridad adicional.
- Fallo de integridad en ejecución: `DatabaseSession` traduce `SQLITE_CORRUPT` (11) y `SQLITE_NOTADB` (26) y el resultado negativo de `VerifyIntegrityAsync` a `IntegrityFailureDuringUse`; pone `WritesAllowed=false`, invalida cualquier ámbito de escritura activo, eleva `IntegrityFailureDetected` una sola vez y registra `DATABASE_INTEGRITY_FAILURE`. `App` muestra el aviso de RF-18 con las acciones de recuperación de RF-08: «Restaurar copia» / «Crear base nueva» / «Cerrar». Si el usuario elige recuperar, se cierra `MainWindow` sin borrar nada y se reutiliza el mismo flujo de recuperación con `StartupWindow` y el servicio de recuperación; nunca se sigue escribiendo sobre datos posiblemente corruptos.

### 4.5 Credenciales (RF-15)

```csharp
namespace UPlay.Application.Credenciales;

public enum CredentialReadStatus { Found, NotConfigured, Unreadable }
public enum CredentialSaveStatus { Saved, Failed }
public enum CredentialFailureReason
{
    None, InvalidKey, SecretTooLarge, UserCanceled, StoreUnavailable, ProtectionFailed, Unknown
}

public sealed record CredentialReadResult(CredentialReadStatus Status, string? Secret);
public sealed record CredentialSaveResult(CredentialSaveStatus Status, CredentialFailureReason Reason);
public sealed record CredentialDeleteResult(bool Succeeded, CredentialFailureReason Reason);

public interface ICredentialVault
{
    Task<CredentialSaveResult> SaveAsync(string key, string secret, CancellationToken ct);
    Task<CredentialReadResult> ReadAsync(string key, CancellationToken ct); // Secret solo en memoria
    Task<CredentialDeleteResult> DeleteAsync(string key, CancellationToken ct);
}
```

- `key` es un identificador lógico no secreto (`steam.api_key`, `epic.token`); la clave nunca contiene el secreto. Se valida con `^[a-z0-9][a-z0-9._-]{0,63}$`.
- Si un secreto no existe, no puede descifrarse o el proveedor no está disponible, `ReadAsync` devuelve `NotConfigured` o `Unreadable` (nunca `Found` con null, nunca texto plano de respaldo). La interfaz pide volver a introducirlo con un texto de `UiText`.
- `SecretTooLarge` cubre el límite de Credential Manager documentado en el Anexo A. Los secretos nunca se registran en logs, diagnósticos, configuración ni base de datos.

### 4.6 Eventos y textos centralizados

Nuevos códigos de `AppEventCode` (todos con mapeo explícito en `LogWriter.CodeText`):

`DatabaseCreated`, `DatabaseOpened`, `DatabaseOpenedReadOnly`, `DatabaseMigrationStarted`, `DatabaseMigrationCompleted`, `DatabaseMigrationFailed`, `DatabaseBackupFailed`, `DatabaseBackupCreated`, `DatabaseOpenFailed`, `DatabaseCorrupt`, `DatabaseFutureVersion`, `DatabaseLocked`, `DatabaseLockTimeout`, `DatabaseIntegrityFailure`, `DatabaseDamagedPreserved`, `DatabaseRecoveryStarted`, `DatabaseRecoveryCompleted`, `DatabaseRecoveryFailed`, `DatabaseWriteFailed`, `CredentialUnreadable`.

`UiText` incorpora el grupo `BaseDatos` con, al menos, las siguientes claves (texto final en español revisado en la implementación; todas entran en `All`/`CreateEntries` y en las pruebas de textos):

- Carga: `PreparingDatabase`, `OpeningDatabase`, `MigratingDatabase`, `RestoringDatabase`, `LoadingSlowNotice` (reutilizado si aplica).
- Errores bloqueantes: versión futura, fallo de copia previa, fallo de migración, corrupción/formato desconocido, bloqueo/permiso agotado, fallo de escritura.
- Títulos y acciones: `Retry`, `Close`, `RestoreBackup`, `CreateNewDatabase`, `ContinueReadOnly`.
- Confirmaciones: restauración de copia con antigüedad, advertencia de reemplazo, posible pérdida de datos posteriores y conservación del archivo dañado; creación nueva sobre dañada; base ausente con copias válidas o sin copia válida.
- Avisos: solo lectura de base de datos, fallo de integridad en ejecución, copia restaurada correctamente, base nueva creada, credencial no configurada y petición de volver a introducirla.
- No se muestran nombres de excepciones ni rutas absolutas; la antigüedad de la copia se expresa en días/horas/minutos y la ruta de la carpeta se muestra con el marcador `%LOCALAPPDATA%\GAME HUB` o solo el nombre de la carpeta.

## 5. Modelo de datos

### 5.1 Archivos y carpetas

| Ruta relativa a la carpeta de datos (`%LOCALAPPDATA%\GAME HUB`) | Uso |
|---|---|
| `gamehub.db` | Base de datos local única por usuario (SQLite). Nombre fijo. |
| `backups\pre-migration-v{from}-to-v{to}-{yyyyMMddTHHmmssfffZ}-{nonce8}.db` | Copia previa a migración. `from`/`to` son enteros de versión; marca UTC y nonce aleatorio de 8 hex. |
| `backups\damaged\damaged-{yyyyMMddTHHmmssfffZ}-{nonce8}.db` | Copia identificable del archivo dañado preservado antes de restaurar o recrear. Se conservan también los sidecars `-journal`, `-wal`, `-shm` si existen, con el mismo nombre base y su sufijo. |
| `tmp\restore-{guid}.db` | Staging de restauración (mismo volumen que `gamehub.db`). |
| `tmp\create-{guid}.db` | Staging de creación nueva cuando se sustituye una base dañada (sección 5.5.5). |
| `logs\`, `tmp\` | Ya definidos en SPEC-001; no se cambian. |
| `backups\` y `backups\damaged\` | Se crean solo cuando se necesita escribir en ellos; nunca en arranque de solo lectura. |

- Sidecars: el MVP no activa `journal_mode=WAL`; se mantiene el modo por defecto de SQLite (`DELETE`) [V: `PRAGMA journal_mode` en sqlite.org] y no se ejecuta ningún `PRAGMA journal_mode` que cambie el valor. Si al clasificar existen sidecars de una ejecución anterior, se cierran conexiones (`Pooling=False`, `ClearAllPools`) y se consideran parte del archivo al preservar/mover, pero no se consideran copias de seguridad.
- No se elimina ningún archivo de base de datos, copia, archivo dañado ni staging de forma automática. Un staging o copia incompleta se conserva (RF-06, RF-16). El único archivo que la aplicación puede crear/sobrescribir temporalmente es el propio staging con nombre único nuevo; no reutiliza nombres de copias existentes.

### 5.2 Formato, cabecera y versión

- Formato SQLite estándar, sin cifrado del archivo completo en el MVP (PQ-03 confirmada).
- `PRAGMA application_id = 0x47485542` (`GHUB`) y `PRAGMA user_version = 1` en la línea base. `application_id` y `user_version` ocupan campos del header SQLite [V: `fileformat2.html`]. Un archivo con `application_id` distinto o sin cabecera SQLite válida se clasifica como `UnknownFormat`/`Truncated`.
- `user_version` es la fuente autoritativa de la versión de esquema. Se mantiene sincronizada con `__EFMigrationsHistory` generada por EF Core: ambas se escriben dentro de la misma transacción de creación/migración. Al abrir se comprueba que la última migración registrada en la tabla de historial corresponde a la versión declarada; una incoherencia se clasifica como `UnknownFormat`/`UnknownVersion` sin modificar el archivo [H: formato exacto de la fila de historial de EF Core 10; se verifica en la tarea T-010 con `IMigrator.GenerateScript`].
- `user_version` se actualiza con `PRAGMA user_version = N` dentro de la misma transacción SQLite que las migraciones. Que SQLite revierta también el cambio de `user_version` al hacer rollback es una hipótesis [H] que se verifica en la prueba de CA-05; si no se cumpliera, se aborta el plan de migración en transacción única y se replantea antes de implementar las tareas dependientes.
- Se ejecuta `PRAGMA integrity_check` [V: sqlite.org] en la apertura (lectura/escritura y solo lectura) y al validar copias. Resultado distinto de la cadena `ok` → `Corrupt`.
- `PRAGMA foreign_keys` es por conexión [V: sqlite.org]; la fábrica usa `Foreign Keys=True` en todas las conexiones de escritura y lectura.
- Catálogo de versiones (`MigrationCatalog`): mapa `version -> (migrationId, clase EF)` inyectable. Producción v1 contiene solo `1 -> InitialBaseline`. Los catálogos de prueba pueden incluir versiones adicionales (v2 representativa de la sección 5.7) sin modificar el catálogo de producción. Una versión del archivo que no está en el catálogo:
  - mayor que la actual → `FutureVersion`;
  - menor que la actual o igual a 0 con archivo no vacío → `UnknownVersion`/`OlderVersionWithoutMigration` (tratado como dañado/formato desconocido, RF-02/RF-07).

### 5.3 Modelo v1 de producción y convenciones comunes

- **Línea base v1**: `InitialBaseline` (migración EF Core vacía) no crea tablas de negocio. Crea/usa `__EFMigrationsHistory` y fija `PRAGMA application_id` y `user_version=1` al crear la base. El esquema de negocio se añade en las specs de cada módulo mediante nuevas migraciones EF Core sobre el mismo `GameHubDbContext`.
- **`DatabaseConventions`** aplica y verifica las reglas de RF-14/CA-19 en cualquier `DbContext` de GAME HUB:
  1. **Identificadores:** claves primarias `Guid` generadas en la aplicación (nunca derivadas de rutas, títulos o nombres visibles), almacenadas como `TEXT` con el mapeo por defecto de EF Core SQLite; la estabilidad se prueba renombrando título/ruta y comprobando que el `Guid` no cambia. [R: `Guid` en aplicación con `ValueGeneratedNever`; los módulos pueden usar `Guid.NewGuid()` o UUID v7, siempre almacenado como `Guid` en el modelo.]
  2. **Fechas UTC:** todas las propiedades de fecha/hora se normalizan a UTC mediante un converter de convención (`DateTimeOffset`/`DateTime` guardados en UTC, sin offset local). Nombres terminados en `Utc`.
  3. **Duraciones:** propiedades de duración con nombre terminado en `Seconds`, tipo `int` o `long`, con restricción `CHECK (col >= 0)` en la migración. No se guardan duraciones como `TimeSpan`/texto.
  4. **Integridad referencial:** relaciones con clave foránea obligatoria y `DeleteBehavior.Restrict` por defecto; los módulos que necesiten otro comportamiento lo justifican en su spec. `PRAGMA foreign_keys=ON` en cada conexión.
  5. **Estadísticas externas separadas y con procedencia:** las estadísticas de plataformas se guardan en tablas propias (`external_*`) distintas de las sesiones locales, con columnas de procedencia obligatorias (`source`, `retrieved_utc` y, si aplica, identificador externo); no se mezclan con tablas locales.
  6. **Imágenes como archivos:** se guarda solo la ruta relativa de caché local (`TEXT`, bajo la carpeta de caché local) y metadatos; no se admiten columnas `BLOB` ni binarios de imagen en tablas de negocio. `DatabaseConventions` rechaza propiedades `byte[]` en entidades de imagen (o propiedades marcadas como imagen) en las pruebas de convenciones.

### 5.4 Clasificador de apertura (orden exacto)

1. **Estado de carpeta** (`DataFolderStatus` de SPEC-001):
   - No escribible y `gamehub.db` no existe o no es legible → resultado `DatabaseBlocked(FolderNotWritable)` que `StartupService` convierte en `StartupReadOnly` sin sesión de SPEC-001; no se crea ni modifica nada.
   - No escribible y `gamehub.db` legible → abrir en `Mode=ReadOnly` (sin crear carpetas ni registro en disco), clasificar:
     - versión actual, integridad `ok`, formato GHUB → `DatabaseOpened(ReadOnly)` (RF-01/CA-18).
     - versión anterior migrable → `DatabaseBlocked(WritableRequiredForMigration, CanRetry:false)` (no se puede migrar ni copiar sin escritura; no se abre la ventana principal con un esquema incompatible).
     - versión futura → `FutureVersion`; versión no reconocida/formato/corrupción → flujo de recuperación o bloqueo según 5.5.5, sin escribir nada; si para recuperar se necesita escribir y la carpeta no es escribible, se informa con «Reintentar»/«Cerrar».
2. **Carpeta escribible**:
   - **Base ausente**: inspeccionar `backups\` (y subcarpetas de copias de base; solo nombres válidos de copia previa; se excluye `backups\damaged\` como fuente de restauración porque contiene archivos dañados, no copias válidas). Si no hay copias → crear base v1 (CU-01). Si hay copias → validar cada una; devolver `DatabaseRecoveryRequired(MissingWithCopies)` con la copia válida más reciente si existe; si ninguna es válida, `HasValidBackup=false`, `CanCreateNewEmpty=true`.
   - **Base existente**: tamaño 0 → `Truncated` (flujo de dañada). Abrir con timeout 5 s; si no se puede abrir por bloqueo/permiso, reintentar hasta 5 s y luego `Locked`/`AccessDenied`. Abrir correctamente:
     - `PRAGMA application_id` debe ser `GHUB`; si no → `UnknownFormat`.
     - `PRAGMA integrity_check` debe devolver `ok`; si no → `Corrupt`.
     - `PRAGMA user_version`:
       - igual a `CurrentSchemaVersion` (1) y `__EFMigrationsHistory` coherente → `DatabaseOpened(ReadWrite, Current)` (CU-02).
       - mayor que la actual → `FutureVersion` sin modificar nada (CU-04).
       - menor y migrable según catálogo → preparar migración (CU-03).
       - menor sin migración/catálogo desconocido → tratar como dañado/formato desconocido (RF-02/RF-07).
3. **Errores de apertura**: cualquier excepción de E/S o SQLite no clasificable se traduce a `DatabaseProblem` y se registra sanitizada; nunca se propaga a la interfaz (RNF-06). Si el fallo impide saber si la base es legible, se devuelve `Locked`/`AccessDenied`/`DiskFullOrIoError` con `CanRetry=true` o el resultado de recuperación si se confirma que el archivo está dañado.

### 5.5 Flujos y atomicidad

#### 5.5.1 CU-01 — creación inicial (base ausente, sin copias)

- Se abre una conexión SQLite nueva sobre `gamehub.db` con `Foreign Keys=True`, `Default Timeout=5`, `Pooling=False` y se ejecuta, en **una única transacción** `BEGIN IMMEDIATE ... COMMIT`:
  1. el script de la migración `InitialBaseline` generado por EF Core con `IMigrator.GenerateScript(null, targetMigration, MigrationsSqlGenerationOptions.NoTransactions)` (crea `__EFMigrationsHistory` y registra la línea base);
  2. `PRAGMA application_id = 0x47485542`;
  3. `PRAGMA user_version = 1`.
- Si la transacción falla o se interrumpe, SQLite revierte el diario y el archivo puede quedar vacío/truncado o ausente; al siguiente arranque se aplica RF-07/RF-08 (se conserva el archivo dañado y se ofrece crear base nueva con confirmación explícita, nunca creación silenciosa sobre un archivo existente). No se crea en `tmp\` para que un cierre inesperado deje exactamente el caso «archivo incompleto sin datos confirmados» descrito en RF-09/casos límite y no se dependa de mover archivos para la creación.
- Tras confirmar, se valida `PRAGMA integrity_check` y versión; si algo no cuadra, se clasifica como dañada y se aplica RF-07/RF-08.

#### 5.5.2 CU-02 — apertura con versión actual

- Sin escrituras sobre el archivo: solo `PRAGMA integrity_check`, `application_id`, `user_version`, coherencia de historial y constancia de la sesión. Los datos existentes se devuelven tal cual; ninguna migración ni copia se ejecuta (CA-02).

#### 5.5.3 CU-03 — migración desde versión anterior

1. Se detecta versión `from` conocida y `< CurrentSchemaVersion`, con plan de migraciones `from → ... → to` en el catálogo.
2. **Copia previa (RF-06):** se abre `gamehub.db` en lectura/escritura con `Pooling=False`; se crea el nombre único `pre-migration-v{from}-to-v{to}-{utc}-{nonce}.db` en `backups\`; se ejecuta `BackupDatabase` online [V: Microsoft docs, bloquea escrituras mientras dura] hacia un destino en `backups\` con ese nombre. Se cierra el destino y se valida la copia: archivo existe, tamaño > 0, se abre en `Mode=ReadOnly` con `Pooling=False`, `PRAGMA integrity_check` = `ok`, `application_id` = GHUB y `user_version` reconocida (actual o anterior con migración). Si la validación falla o la copia se interrumpe: la copia parcial se conserva con su nombre y **no se inicia la migración**; se devuelve `DatabaseBlocked(BackupFailed, CanRetry:true)` y la base queda intacta (CA-04). Un nombre nuevo (timestamp/nonce distintos) permite reintentar sin sobrescribir la copia fallida.
3. **Migración atómica:** se genera el script con `IMigrator.GenerateScript(fromMigration, toMigration, MigrationsSqlGenerationOptions.NoTransactions)` [V: sobrecarga documentada; opción `NoTransactions`]. En una única conexión/transacción SQLite propia:
   - `BEGIN IMMEDIATE`;
   - ejecutar el script completo (incluye la actualización de `__EFMigrationsHistory` de EF Core);
   - `PRAGMA user_version = to`;
   - `COMMIT`.
   Si cualquier instrucción falla o el proceso se interrumpe antes de `COMMIT`, se ejecuta `ROLLBACK` (si la conexión sigue viva) y la base debe conservar la versión `from` completa y la copia previa intacta (CA-05). No se usa `Database.MigrateAsync`/`Migrate` porque en EF Core 10 cada migración se ejecuta en su propia transacción y no admite una transacción externa [V: breaking changes EF Core 10 y documentación de migraciones]; no se crea un segundo proveedor SQLite.
4. **Verificación posterior:** tras `COMMIT`, releer `user_version` y `__EFMigrationsHistory`, ejecutar `PRAGMA integrity_check` y consultar los datos existentes (`SELECT COUNT(*)` de tablas conocidas del catálogo) para confirmar que se conservan. Si la verificación falla tras el commit, es un fallo de integridad/recuperación: se registra `DatabaseMigrationFailed`/`DatabaseCorrupt`, se conserva la copia previa y se ofrece/ejecuta la recuperación de RF-08; nunca se reintenta automáticamente escribiendo sobre datos posiblemente corruptos.
5. Si el script contiene `PRAGMA foreign_keys` o DDL transaccional, se verifica en la prueba de integración que la transacción única no falla; cualquier limitación detectada se documenta y se resuelve antes de cerrar CA-05.

#### 5.5.4 Validación de copias y «copia válida más reciente»

- Se consideran copias candidatas solo archivos `.db` de `backups\` con nombre `pre-migration-vX-to-vY-...` (las copias `backups\damaged\` no son candidatas a restaurar; son evidencia conservada). La copia previa creada en una migración anterior puede estar en versión `from` anterior y sigue siendo válida si es reconocida (actual o anterior con migración; RF-08).
- Validación de cada candidata: existe, tamaño > 0, `Mode=ReadOnly`, `Pooling=False`, `application_id` GHUB, `PRAGMA integrity_check` = `ok`, `user_version` en el catálogo con ruta de migración disponible o igual a la actual. No se modifica ninguna copia al validarla.
- Ordenación: por `CreatedUtc` derivado de la marca UTC del nombre (y `LastWriteTimeUtc` como desempate) descendente; se elige la primera válida. La copia más reciente **válida** puede ser más antigua que copias más recientes dañadas; se conservan todas.
- Las copias parciales o inválidas se registran (`DatabaseCorrupt`/`DatabaseRecoveryFailed` con nombre relativo y motivo de dominio) y se conservan; no impiden nuevas copias.

#### 5.5.5 CU-05 — recuperación de base dañada / ausente

1. **Preservación del archivo dañado (obligatoria antes de sustituir):**
   - Si `gamehub.db` existe (incluido tamaño 0 o formato desconocido), se copia a `backups\damaged\damaged-{utc}-{nonce}.db` con un `FileStream` de copia y `Flush(flushToDisk:true)`, y se copian los sidecars existentes con el mismo nombre base. Se comprueba que la copia existe y tiene el mismo tamaño que el original. Si la copia no puede completarse o verificarse, se **aborta** la restauración/creación sin tocar la base activa (CA-09/CA-10) y se devuelve `PreserveDamagedFailed`.
   - Si la base está ausente (MissingWithCopies), no hay archivo que preservar.
2. **Restauración de copia válida (confirmada por el usuario):**
   - El servicio revalida la copia elegida (nombre recibido del aviso) con la lista de la sección 5.5.4; si ya no es válida, falla sin modificar nada.
   - Se copia la copia elegida a `tmp\restore-{guid}.db` con `Flush(flushToDisk:true)` y se valida el staging igual que una copia (tamaño, apertura, integridad, versión reconocida). Si falla, se conserva todo y se informa `RestoreFailed`.
   - Se preserva el archivo dañado según el punto 1 (si existe).
   - **Reemplazo atómico:** con todas las conexiones cerradas y `ClearAllPools()`, si existe `gamehub.db` se usa `File.Replace(staging, gamehub.db, destinationBackupFileName:null, ignoreMetadataErrors:true)` [V: `File.Replace` reemplaza el archivo destino de forma atómica en el mismo volumen; con backup null el archivo reemplazado no se duplica porque ya está preservado en `backups\damaged\`]; el staging desaparece al completarse el reemplazo. Si no existe `gamehub.db`, se usa `File.Move(staging, gamehub.db, overwrite:false)` (mismo volumen, sin sobrescribir). El resultado final debe contener: `gamehub.db` = copia restaurada íntegra; `backups\damaged\...` = archivo dañado original preservado antes; copia elegida intacta en `backups\`. No se sobrescribe ni elimina ninguna copia existente (nonce único para la preservación).
   - Cualquier fallo antes del reemplazo deja `gamehub.db` intacta y el staging en `tmp\` (recuperable, no se borra automáticamente); el siguiente arranque vuelve a clasificar y permite reintentar (caída antes de `File.Replace`); un fallo después del reemplazo se detecta en la verificación posterior y se trata como base dañada conservando todas las copias y el archivo reemplazado como dañado.
3. **Restauración de una copia de versión anterior:** la restauración deja el archivo en su versión original; al repetir `PrepareAsync` se aplica el flujo normal CU-03, que crea una nueva copia previa antes de migrar (caso límite de la spec).
4. **Creación de base nueva tras daño (confirmación explícita):**
   - Se exige `CanCreateNewEmpty=true` y confirmación del usuario en el diálogo; nunca automática.
   - Se preserva el archivo dañado (punto 1); si no puede preservarse, se aborta sin sustituir nada.
   - Se crea la línea base v1 en `tmp\create-{guid}.db` con la transacción de 5.5.1, se valida (integridad y versión) y se sustituye `gamehub.db` con el mismo procedimiento de reemplazo atómico (`File.Replace` si existía, `File.Move` si no). Si el usuario confirma sobre una base ausente con copias no válidas, no hay archivo dañado que preservar; se crea en `tmp\` y se mueve a `gamehub.db` sin sobrescribir nada existente.
   - Se conservan todas las copias previas y las copias dañadas; no se borra nada.
5. **Sin copia válida y sin confirmación:** se conserva todo (archivo dañado, copias) y la aplicación no abre la ventana principal; el usuario puede cerrar (CA-07).

### 5.6 Concurrencia y transacciones de módulos (RF-10, RF-11, RF-13)

- Toda escritura de módulo se ejecuta dentro de `IDatabaseWriteScope`: transacción `BEGIN IMMEDIATE`; confirmación al liberar correctamente; rollback y `DatabaseWriteFailed` si falla cualquier paso. Un fallo de espacio/permisos/disco se traduce a `DiskFullOrIoError`/`AccessDenied` y la operación se cancela completa sin dejar estados parciales (CA-13, CA-17).
- Las lecturas usan conexiones independientes con `Default Timeout=5` y devuelven solo datos confirmados (por la serialización de SQLite y el diario por defecto). El semáforo de sesión evita escritores concurrentes dentro del proceso; SQLite y su timeout de 5 s cubren escritores de otros procesos.
- Si el bloqueo supera 5 s: `DatabaseProblem.Locked`, aviso comprensible, sin forzar la escritura; el usuario puede reintentar.
- Un fallo de integridad en una conexión de lectura/escritura se propaga a la sesión completa (4.4).

### 5.7 Esquema representativo de pruebas (solo pruebas; no producción)

Para CA-19, CA-25 y CA-26 se define un catálogo de prueba inyectable con versión 1 vacía y versión 2 con el siguiente esquema representativo (nombres en inglés, código en inglés; datos ficticios):

- `platforms(id TEXT PK, name TEXT NOT NULL UNIQUE)`
- `games(id TEXT PK, title TEXT NOT NULL, platform_id TEXT NOT NULL REFERENCES platforms(id) ON DELETE RESTRICT, installed INTEGER NOT NULL, last_played_utc TEXT NULL, playtime_seconds INTEGER NOT NULL DEFAULT 0 CHECK (playtime_seconds >= 0), image_cache_path TEXT NULL, created_utc TEXT NOT NULL)`
- `genres(id TEXT PK, name TEXT NOT NULL UNIQUE)` y `game_genres(game_id TEXT NOT NULL REFERENCES games(id), genre_id TEXT NOT NULL REFERENCES genres(id), PRIMARY KEY (game_id, genre_id))`
- `external_stats(id TEXT PK, game_id TEXT NOT NULL REFERENCES games(id), source TEXT NOT NULL, retrieved_utc TEXT NOT NULL, playtime_seconds INTEGER NULL CHECK (playtime_seconds IS NULL OR playtime_seconds >= 0), achievements_unlocked INTEGER NULL, achievements_total INTEGER NULL, UNIQUE (game_id, source))`
- `local_sessions(id TEXT PK, game_id TEXT NOT NULL REFERENCES games(id), started_utc TEXT NOT NULL, ended_utc TEXT NULL, duration_seconds INTEGER NOT NULL CHECK (duration_seconds >= 0))`
- `game_images(id TEXT PK, game_id TEXT NOT NULL REFERENCES games(id), cache_relative_path TEXT NOT NULL, image_type TEXT NOT NULL)`

Índices representativos: `ix_games_title_nocase` en `games(title COLLATE NOCASE)`, `ix_games_platform_installed` en `(platform_id, installed)`, `ix_games_last_played` en `(last_played_utc)`, `ix_games_genres_genre_game` en `game_genres(genre_id, game_id)`, `ix_external_stats_game_source` en `(game_id, source)`, `ix_local_sessions_game_started` en `(game_id, started_utc)`, `ix_game_images_game` en `(game_id)`. El conjunto de búsquedas y filtros representativos y el protocolo de medición de CA-26 se detallan en la sección 8. La búsqueda por subcadena (`LIKE '%texto%'`) no usa índice; con 5.000 filas se mide su coste real en el equipo de referencia y, si supera 300 ms, se documenta y se evalúa un índice de texto o una estrategia de prefijo en la spec del módulo de biblioteca sin cambiar el umbral de este plan.

### 5.8 Registro técnico (RF-17)

- Cada fallo de apertura, migración, integridad, bloqueo o recuperación se registra con el código de evento nuevo y una línea de detalle **no sensible**: problema de dominio, nombre de archivo relativo (`gamehub.db`, `backups\...`), versión `from`/`to`, duración de la espera y código SQLite numérico si ayuda al diagnóstico. Nunca se registran rutas absolutas (se sustituye la carpeta de datos por `%LOCALAPPDATA%\GAME HUB`), nombres de cuenta, contenido de la base, secretos ni cadenas de conexión.
- Se pasa todo detalle por `RegexSecretRedactor` antes de escribir y se añade prueba con secretos ficticios (CA-23). Si el `LogWriter` no es escribible se mantiene el comportamiento de SPEC-001 (aviso en barra superior, sin reintentos bloqueantes).

## 6. Dependencias externas

Todas las versiones se fijan en `Directory.Packages.props` (gestión central de paquetes activa, con `CentralPackageTransitivePinningEnabled=true`). Solo se instalan las siguientes dependencias nuevas; las versiones y fuentes se han consultado el **2026-12-30** (detalle en el Anexo A). No se instalan herramientas de línea de comandos de EF Core: las migraciones se escriben en código compilado (la línea base es vacía) y no se requiere `dotnet-ef` [R].

| Paquete o herramienta | Versión verificada | Fuente oficial | Justificación | Licencia |
|---|---|---|---|---|
| `Microsoft.EntityFrameworkCore.Sqlite` | `10.0.16` [V] | https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite/10.0.16 (consultado 2026-12-30); proveedor documentado en https://learn.microsoft.com/en-us/ef/core/providers/sqlite/ | Proveedor SQLite de EF Core exigido por D-002; recomendación P-005: rama 10 alineada con .NET 10 LTS y con el SDK `10.0.405`/TFM `net10.0-windows`; incluye `Microsoft.EntityFrameworkCore.Relational` y `Microsoft.Data.Sqlite` como dependencias. | MIT [V] |
| `Microsoft.Data.Sqlite` | `10.0.16` [V] | https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.16 (consultado 2026-12-30); cadenas de conexión en https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/connection-strings | Acceso ADO.NET directo para clasificación, `PRAGMA integrity_check`, copias (`BackupDatabase`), migración en transacción propia y control de `Mode=ReadOnly`, `Foreign Keys`, `Default Timeout`, `Pooling`. Se referencia explícitamente para fijar la misma versión que el proveedor EF. | MIT [V] |
| `System.Security.Cryptography.ProtectedData` | `10.0.16` [V] | https://www.nuget.org/packages/System.Security.Cryptography.ProtectedData/10.0.16 (consultado 2026-12-30); API https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata | Cifrado DPAPI `DataProtectionScope.CurrentUser` del secreto antes de guardarlo en Windows Credential Manager; protección ligada al usuario de Windows, portable entre ejecuciones del mismo perfil y sin texto plano de respaldo (RF-15). También permite probar el caso de secreto no descifrable (CA-21) sin cuentas reales. | MIT [V] |
| `SQLitePCLRaw.bundle_e_sqlite3` (transitiva fijada) | `2.1.14` [V] | https://www.nuget.org/packages/SQLitePCLRaw.bundle_e_sqlite3/2.1.14 (consultado 2026-12-30) | Bundle nativo de SQLite que usa el proveedor SQLite de EF Core. Se fija la versión transitiva para evitar deriva entre compilaciones y no mezclar proveedores SQLite. La versión exacta de SQLite nativa incluida debe cumplir el mínimo documentado por el proveedor (≥ 3.46.1 [V]) y se comprueba con `SELECT sqlite_version()` en la tarea T-003 [H hasta esa comprobación]. | Apache-2.0 [V] |
| Windows Credential Manager (API del sistema, sin paquete) | Windows 10/11 (API `advapi32`, `wincred.h`) [V] | https://learn.microsoft.com/en-us/windows/win32/api/wincred/nf-wincred-credwritew ; https://learn.microsoft.com/en-us/windows/win32/api/wincred/nf-wincred-credreadw ; https://learn.microsoft.com/en-us/windows/win32/api/wincred/ns-wincred-credentialw (consultado 2026-12-30) | Custodia de secretos mediante `CredWriteW`/`CredReadW`/`CredDeleteW`, `CRED_TYPE_GENERIC`; sin dependencia NuGet ni archivo de secretos en la carpeta de datos. Límites documentados: `CRED_MAX_CREDENTIAL_BLOB_SIZE` 2560 bytes y `CRED_MAX_STRING_LENGTH` 256 caracteres. | API del sistema operativo (Windows) |
| SQLite (nativa) | Incluida en `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14; mínimo del proveedor ≥ 3.46.1 [V] | https://www.sqlite.org/pragma.html ; https://www.sqlite.org/fileformat2.html ; https://learn.microsoft.com/en-us/ef/core/providers/sqlite/ (consultado 2026-12-30) | Motor de base de datos local; `PRAGMA integrity_check`, `user_version`, `application_id` y diario por defecto. Sin cifrado del archivo completo (PQ-03). | Dominio público (SQLite) [V] |

Notas:

- EF Core 11.0.1 está publicado en NuGet (fecha de paquete 2026-12-08 [V: consulta NuGet 2026-12-30]); se recomienda la rama 10 por alineación con .NET 10 LTS y porque es la versión contra la que se validan las APIs usadas (`IMigrator.GenerateScript`, `MigrationsSqlGenerationOptions.NoTransactions` [V]). Si el usuario eligiera EF Core 11 al aprobar el plan, habría que revalidar esas APIs y el restore antes de implementar T-002.
- No se añade `Microsoft.EntityFrameworkCore.Design` ni `dotnet-ef`: la línea base v1 es una migración vacía escrita a mano y las migraciones de prueba viven en el proyecto de pruebas; los módulos futuros decidirán si necesitan herramientas de diseño en su plan.
- No se añaden paquetes de red, logging externo, JSON ni de UI. `RegexSecretRedactor`, `LogWriter`, `TimeProvider` y `System.Text.Json` ya existen o son de la BCL.
- Se mantiene `CentralPackageTransitivePinningEnabled=true`; al restaurar (tarea T-002) se revisa que no aparezcan proveedores SQLite alternativos (`Microsoft.Data.Sqlite.Core` sin bundle, `SQLitePCLRaw.provider.*` distintos) ni paquetes de red.

## 7. Seguridad

- **Credenciales (RF-15, CA-20, CA-21):**
  - `WindowsCredentialVault` cifra el secreto en memoria con `ProtectedData.Protect(..., DataProtectionScope.CurrentUser)` y guarda el resultado como `CRED_TYPE_GENERIC` en Windows Credential Manager con nombre de destino `GAME HUB/credential/{key}` (prefijo de la aplicación; `key` validada con `^[a-z0-9][a-z0-9._-]{0,63}$`). La lectura (`CredReadW`) descifra con `ProtectedData.Unprotect(..., CurrentUser)`.
  - Si el secreto supera los límites documentados (`CRED_MAX_CREDENTIAL_BLOB_SIZE` 2560 bytes; `CRED_MAX_STRING_LENGTH` 256 para nombres/alias) se devuelve `SecretTooLarge`/`InvalidKey` sin guardar nada.
  - Si el destino no existe, el blob está dañado, no descifra, o la API falla → `NotConfigured`/`Unreadable`, nunca texto plano de respaldo. La interfaz pide volver a introducirlo.
  - `NativeCredentialMethods` libera la memoria nativa con `CredFree` y limpia los buffers gestionados de bytes del secreto tras usarlos; ninguna excepción ni log incluye el secreto ni el blob. Los errores se traducen a `CredentialFailureReason` sin mensajes nativos.
  - Las claves/tokens no se escriben en la base de datos, copias, configuración, registro técnico, diagnósticos ni nombres de archivo. Como máximo, la base de datos puede guardar un identificador no secreto del proveedor cuando un módulo lo necesite (RF-15).
  - Pruebas con secretos ficticios (p. ej. `TEST-SECRET-...`); nunca se usan claves reales de Steam/Epic/GOG ni cuentas reales. Las pruebas unitarias usan un adaptador nativo falso para Credential Manager; la protección DPAPI se prueba con datos ficticios. Cualquier comprobación manual con Credential Manager usa una entrada ficticia con prefijo `GAME HUB/credential/test-...` y se elimina al terminar.
- **Permisos de archivos y rutas (RNF-05, CA-29):**
  - No se usa `FileSecurity`, `DirectorySecurity`, `SetAccessControl`, `SetAccessRule` ni elevación de privilegios. Todos los archivos se crean con las APIs de `System.IO` en la carpeta de datos existente y heredan sus permisos del perfil de usuario.
  - `DataFolderInitializer` y la nueva lógica de base de datos reutilizan la carpeta de SPEC-001; `backups\`, `backups\damaged\` y `tmp\` se crean solo cuando se va a escribir y con los permisos heredados.
  - Todas las operaciones de archivo se resuelven a rutas absolutas dentro de la carpeta de datos y se valida que no salgan de ella; los nombres de copia se validan con una expresión regular estricta (sin separadores ni `..`) y las copias dañadas/en staging usan nombres generados por la aplicación con GUID/nonce.
  - La copia previa se escribe con `Flush(flushToDisk:true)`; no se cambian atributos, ACL ni propietario.
- **Integridad y recuperación (RF-08, RF-10, RF-16, CA-22):**
  - No existe código de borrado de bases de datos, copias, copias dañadas ni staging. Las sustituciones de `gamehub.db` se hacen solo tras preservar el archivo dañado; un fallo de preservación aborta.
  - Las copias se validan abriéndolas en `Mode=ReadOnly`; nunca se modifican al validarlas. Los scripts de migración son código compilado del catálogo; no se ejecutan scripts externos.
  - `File.Replace`/`File.Move` solo se usan con archivos del mismo volumen (`tmp\` y `gamehub.db` están bajo la misma carpeta de datos) y con nombres de respaldo únicos; no se sobrescribe ninguna copia existente.
- **Registro y diagnósticos (RF-17, CA-23):**
  - Los detalles de eventos usan solo nombres relativos, marcadores de ruta (`%LOCALAPPDATA%\GAME HUB`), versiones y códigos numéricos de error. Se prohíben rutas absolutas, nombre de cuenta de Windows, contenido de filas de la base, secretos y cadenas de conexión.
  - Todo detalle pasa por `RegexSecretRedactor`. Si el registro no es escribible se aplica SPEC-001 (aviso en barra superior, escritura en disco no bloqueante).
  - Los diagnósticos existentes de SPEC-001 no incluyen la base de datos ni copias; las pruebas dejarán constancia de que los secretos ficticios no aparecen en el paquete exportado.
- **Privacidad y sin red (RNF-04, RNF-05, PQ-03):**
  - Sin conexiones de red ni telemetría; `SinRedTests` se amplía para cubrir los espacios de nombres nuevos.
  - No se cifra el archivo completo de la base de datos en el MVP (decisión confirmada PQ-03); la protección es la del perfil de usuario de Windows y el cifrado del sistema si el usuario lo activa. Esta limitación debe hacerse visible en la documentación de privacidad cuando exista.
  - Las pruebas usan rutas y datos temporales ficticios; no se incluyen datos personales reales.

## 8. Pruebas

Convenciones: las pruebas de infraestructura usan SQLite real en carpetas temporales bajo `Path.GetTempPath()` con datos ficticios; los fallos de E/S se simulan con `IDatabaseFileOperations`/ganchos internos de prueba y los de SQL con migraciones de prueba; las pruebas de Credential Manager usan un adaptador nativo falso y DPAPI real con secretos ficticios. Las pruebas de integración de arranque usan `StartupService` con `IDatabaseBootstrapper` real y dobles de los demás puertos de SPEC-001. Las comprobaciones marcadas «manual» requieren el equipo de referencia y se registran antes de declarar la spec **Verificada**.

| Criterio de aceptación | Prueba prevista | Tipo | Ubicación |
|---|---|---|---|
| CA-01 | `PrimeraApertura_SinBaseNiCopias_CreaBaseV1EnCarpetaDatos`: archivo `gamehub.db` creado, `application_id` GHUB, `user_version=1`, `integrity_check=ok`, sin copias y sin tablas de negocio. | Integración/persistencia | `tests/UPlay.Infrastructure.Tests/BaseDatos/AperturaBaseDatosTests.cs` |
| CA-02 | `AperturaVersionActual_ReutilizaDatosSinModificar`: catálogo inyectable con versión actual que contiene datos; abrir no cambia contenido, hash, tamaño ni versión; segunda apertura de v1 vacía funciona. | Integración/persistencia | `tests/UPlay.Infrastructure.Tests/BaseDatos/AperturaBaseDatosTests.cs` |
| CA-03 | `MigracionVersionAnterior_CreaCopiaValidaMigraYConservaDatos`: catálogo v1→v2; existe copia previa válida; datos anteriores presentes; versión 2 e historial coherentes; fallo posterior desactivado. | Integración/persistencia | `tests/UPlay.Infrastructure.Tests/BaseDatos/MigracionBaseDatosTests.cs` |
| CA-04 | `FalloCreacionCopiaPrevia_NoIniciaMigracionYDejaBaseIntacta`: copia forzada a fallar (y copia parcial); base con hash intacto, versión anterior, sin cambios; resultado `BackupFailed` con reintento; `StartupService` devuelve bloqueo y `StartupOutcomeRouter` no abre `MainWindow` (acción Reintentar/Cerrar). | Integración + unitaria UI | `tests/UPlay.Infrastructure.Tests/BaseDatos/MigracionBaseDatosTests.cs`; `tests/UPlay.Application.Tests/Arranque/StartupServiceTests.cs`; `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs` |
| CA-05 | `FalloMigracion_RevierteTodoYConservaCopia_YSegundoArranqueReintenta`: fallo SQL a mitad del script y fallo antes de confirmar; base en versión anterior completa (sin tablas parciales), copia previa conservada, siguiente arranque migra; prueba `UserVersionSeRevierteConRollback` [H]; variante de interrupción con `CrashHelper` durante migración. | Integración/persistencia | `tests/UPlay.Infrastructure.Tests/BaseDatos/MigracionBaseDatosTests.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionTrasCierreTests.cs` |
| CA-06 | `VersionFutura_NoModificaNadaYBloqueaSinAbrirVentanaPrincipal`: `user_version` mayor; hash de base y copias sin cambios, sin archivos nuevos; resultado `FutureVersion` sin reintento; router no abre `MainWindow`; texto de versión más reciente. | Integración + unitaria UI | `tests/UPlay.Infrastructure.Tests/BaseDatos/AperturaBaseDatosTests.cs`; `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs` |
| CA-07 | `BaseDanada_UsuarioNoConfirma_ConservaTodoSinCrearNiSobrescribir`: teoría con archivo corrupto, truncado, tamaño cero, `application_id` ajeno, versión desconocida y versión anterior sin migración; se devuelve oferta de recuperación, no se crea ni modifica nada; router no abre `MainWindow`. | Integración + unitaria UI | `tests/UPlay.Infrastructure.Tests/BaseDatos/CorrupcionYFormatoTests.cs`; `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs` |
| CA-08 | `RecuperacionConCopiaValida_ConfirmacionInformaYRestauraConPreservacion`: oferta con antigüedad, versión y nombre relativo; textos de confirmación contienen antigüedad, reemplazo, posible pérdida y conservación del dañado; tras confirmar, `gamehub.db` es la copia, existe `backups\damaged\...` con el archivo previo y la copia original sigue intacta; si la copia es de versión anterior se aplica CU-03 con nueva copia previa. | Integración + unitaria de textos | `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionBaseDatosTests.cs`; `tests/UPlay.Application.Tests/Textos/UiTextTests.cs` |
| CA-09 | `FalloPreservacionDañado_AbortaSinTocarBaseActiva` y `FalloRestauracion_DejaBaseActivaSinEstadoParcialYPermiteReintentar`: fallo simulado al copiar dañado y al validar/mover staging; archivo activo intacto o reemplazo no parcial; copia válida y dañado conservados; siguiente apertura permite reintentar. | Integración | `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionBaseDatosTests.cs` |
| CA-10 | `DanadaSinCopiaValida_SoloCreaNuevaConConfirmacionYPreservaDañado`: oferta solo creación nueva; sin confirmación no cambia nada; confirmación con fallo de preservación aborta; confirmación correcta preserva dañado y crea v1; todas las copias siguen; router muestra diálogo de confirmación explícita. | Integración + unitaria UI | `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionBaseDatosTests.cs`; `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs` |
| CA-11 | `ValidezDeCopias_SoloCompletaAbribleIntegraYVersionReconocida`: copias válida, truncada, corrupta, tamaño cero, `application_id` ajeno, versión futura y versión anterior sin migración; oferta solo válidas; la más reciente válida gana aunque haya inválidas más nuevas; todas se conservan; sin válidas se ofrece crear nueva con confirmación. | Integración | `tests/UPlay.Infrastructure.Tests/BaseDatos/CopiasBaseDatosTests.cs` |
| CA-12 | `BaseAusenteConCopias_OfreceRestaurarOCrear` (con válidas y sin válidas), `BaseAusenteSinCopias_CreaBaseV1` y `CreacionInicialInterrumpida_SeConservaComoDanada`: restauración/creación solo con confirmación, conservación de copias y flujo RF-07/RF-08 tras archivo incompleto. | Integración | `tests/UPlay.Infrastructure.Tests/BaseDatos/AperturaBaseDatosTests.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionTrasCierreTests.cs` |
| CA-13 | `FalloEnTransaccion_RevierteTodoYConservaLoConfirmado` y `CancelacionAntesDeConfirmar_NoDejaEstadosParciales`: varias inserciones dentro de `IDatabaseWriteScope`; fallo SQL/E/S y `CancellationToken`; recuentos y contenido previos intactos. | Integración/persistencia | `tests/UPlay.Infrastructure.Tests/BaseDatos/TransaccionesBaseDatosTests.cs` |
| CA-14 | `TerminacionForzada_RecuperaBaseCoherenteConOperacionesConfirmadas`: `CrashHelper` confirma filas, abre transacción con filas sin confirmar, señala y el proceso es terminado; al reabrir, `integrity_check=ok`, filas confirmadas presentes y no confirmadas ausentes; variante durante creación/migración. | Integración de proceso | `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionTrasCierreTests.cs`; `tests/UPlay.CrashHelper/Program.cs` |
| CA-15 | `LecturasYEscriturasConcurrentes_SinPerdidaNiInconsistencia` (escritores/lectores en paralelo) y `EscrituraEnConflicto_EsperaMaximo5sYFallaConAviso` (bloqueo externo de más de 5 s; fallo cercano a 5 s, sin corrupción, reintento correcto); constante de timeout de producción = 5 s. | Integración/concurrencia | `tests/UPlay.Infrastructure.Tests/BaseDatos/ConcurrenciaBaseDatosTests.cs` |
| CA-16 | `BloqueoAlArrancar_EsperaMaximo5sYDevuelveBloqueo` y `BloqueoEnUso_FallaTras5sSinCorromper`: bloqueo por otra conexión/proceso y archivo sin permiso de lectura simulado; resultado `Locked`/`AccessDenied` en ≤ 5 s + margen, router no abre `MainWindow`, aviso con Reintentar/Cerrar; base intacta. | Integración + unitaria UI | `tests/UPlay.Infrastructure.Tests/BaseDatos/BloqueoBaseDatosTests.cs`; `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs` |
| CA-17 | `FalloEspacioOPermisosEnEscritura_CancelaOperacionYConservaEstado`: fallo simulado de disco lleno (`IOException`), permiso denegado y base/file readonly; operación completa revertida, estado previo íntegro, evento `DatabaseWriteFailed`, mensaje comprensible; sin pérdida de datos. | Integración | `tests/UPlay.Infrastructure.Tests/BaseDatos/FallosEscrituraTests.cs` |
| CA-18 | `CarpetaNoEscribibleConBaseLegible_AbreSoloLecturaSinModificarNada` (consulta devuelve datos; instantánea de archivos/tamaños/hashes sin cambios, sin backups nuevos) y `SinBaseLegible_NoCreaYDevuelveSoloLecturaSpec001`; variante de versión anterior en solo lectura → bloqueo `WritableRequiredForMigration`. | Integración/permisos | `tests/UPlay.Infrastructure.Tests/BaseDatos/SoloLecturaBaseDatosTests.cs` |
| CA-19 | `ConvencionesModelo_*` (validador acepta el esquema representativo y rechaza UUID ausente, fechas sin UTC, duración no entera, FK no restrictiva, imagen binaria/BLOB, estadística externa sin procedencia) y `Persistencia_*` (UUID estable tras renombrar, UTC de ida y vuelta, segundos enteros, FK violada falla con `Foreign Keys=True`, estadísticas externas separadas con `source`/`retrieved_utc`, imagen solo ruta de caché). | Persistencia/unitaria | `tests/UPlay.Infrastructure.Tests/BaseDatos/ConvencionesModeloTests.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/TestSupport/RepresentativeSchema.cs` |
| CA-20 | `Credenciales_*`: guardar/leer/eliminar secreto ficticio con adaptador nativo falso + DPAPI real; escanear bytes de base, copias, logs, configuración y paquete de diagnósticos y afirmar que el secreto ficticio no aparece; errores sin secreto; revisión de código sin escritura de secretos en BD (lista de verificación de T-034). | Integración/seguridad | `tests/UPlay.Infrastructure.Tests/BaseDatos/CredencialesTests.cs`; revisión de código |
| CA-21 | `CredencialAusenteOBlobDañado_DevuelveNoConfiguradaSinTextoPlano`: destino inexistente, blob corrupto y ProtectedData que no descifra (datos ficticios); `ReadAsync` devuelve `NotConfigured`/`Unreadable` con `Secret=null`; texto de UI pide volver a introducir; nunca devuelve texto plano. | Unitaria/integración | `tests/UPlay.Infrastructure.Tests/BaseDatos/CredencialesTests.cs`; `tests/UPlay.Application.Tests/Textos/UiTextTests.cs` |
| CA-22 | `RestaurarConservaDañadoAntesDeSustituirYSinEliminarCopias`: comprobar que tras restaurar y crear nueva siguen todas las copias y existe la copia identificable del dañado; prueba estática/revisión de que no se usa `File.Delete` sobre bases/copias. | Integración + revisión | `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionBaseDatosTests.cs`; revisión de código |
| CA-23 | `Fallos_SeRegistranConCodigoSinSecretosRutasNiContenido`: inyectar fallos de apertura, migración, integridad, bloqueo y recuperación; comprobar códigos nuevos en logs, ausencia de rutas absolutas/nombre de cuenta/contenido/secretos, y `LogWriter.CodeText` mapea todos los códigos; `RegistroNoEscribible_AplicaAvisoSpec001`. | Unitaria/integración | `tests/UPlay.Infrastructure.Tests/BaseDatos/RegistroBaseDatosTests.cs`; `tests/UPlay.Infrastructure.Tests/Registro/EventosObligatoriosTests.cs` |
| CA-24 | `FalloIntegridadTrasAbrir_DetieneEscriturasAvisaYOfreceRecuperacion`: sesión abierta, se simula corrupción/falso fallo de `VerifyIntegrityAsync`; `WritesAllowed=false`, siguiente escritura rechazada, evento una vez, log `DATABASE_INTEGRITY_FAILURE`, router ofrece recuperación y archivos/copias se conservan. | Integración + unitaria UI | `tests/UPlay.Infrastructure.Tests/BaseDatos/IntegridadEnEjecucionTests.cs`; `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs` |
| CA-25 | `BaseCon5000Juegos_AbreYOperaNormalmente`: esquema representativo v2 con 5.000 juegos, plataformas, géneros, estadísticas externas, imágenes referenciadas y sesiones; abrir con versión actual, contar 5.000, consultar, escribir y volver a abrir; sin errores. | Capacidad/persistencia | `tests/UPlay.Infrastructure.Tests/BaseDatos/CapacidadBaseDatosTests.cs` |
| CA-26 | `MedicionRendimientoBaseDatos`: protocolo manual con 5.000 juegos en el equipo de referencia (SPEC-001 RNF-01): 5 calentamientos y 30 repeticiones por consulta; consultas: prefijo de título con `COLLATE NOCASE`, subcadena, filtro plataforma+instalado, filtro por género con join, orden por última sesión con límite, recuento por plataforma, filtro combinado con orden y paginación. Se registran mediana/p95/máximo, entorno, fecha y build en `docs/specs/002-base-de-datos/medicion-rendimiento.md`; cada consulta debe ser < 300 ms. Prueba funcional automática aparte sin umbral de tiempo. | Manual + integración | `tests/UPlay.Infrastructure.Tests/BaseDatos/RendimientoBaseDatosTests.cs`; registro manual en `docs/specs/002-base-de-datos/medicion-rendimiento.md` |
| CA-27 | Pruebas de `StartupViewModel` (estado de carga inicial, texto claro, aviso de carga lenta), `StartupOutcomeRouter` (nunca `MainWindow` antes de estar listo o en bloqueo) y estados de carga de secciones en `MainWindowViewModel`; medición manual en equipo de referencia: temporizador del hilo de interfaz durante apertura/migración y consultas en segundo plano de carga representativa (arnés de 5.000 juegos o base de prueba) con hueco máximo < 100 ms; registrar metodología y resultado. | Unitaria + manual | `tests/UPlay.App.Tests/Arranque/StartupViewModelTests.cs`; `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs`; registro manual en `docs/specs/002-base-de-datos/verificacion-manual.md` |
| CA-28 | `SinRedTests` ampliado a `UPlay.Infrastructure.BaseDatos`, `UPlay.Infrastructure.Credenciales` y `UPlay.Application.BaseDatos`/`Credenciales` (sin `System.Net`, `HttpClient`, sockets); verificación manual con adaptadores de red desactivados: crear, abrir, migrar y consultar con normalidad; registrar resultado. | Unitaria/arquitectura + manual | `tests/UPlay.Infrastructure.Tests/Arquitectura/SinRedTests.cs`; registro manual |
| CA-29 | `PermisosTrasCrearCopiarYRestaurar_IgualesAlPerfil`: comparar ACL heredadas de `gamehub.db`, copias previas, archivo dañado y staging creado con las de la carpeta de datos (patrón de `PermisosTests`); revisión de código sin APIs de modificación de ACL ni elevación. | Integración/permisos + revisión | `tests/UPlay.Infrastructure.Tests/BaseDatos/PermisosBaseDatosTests.cs`; revisión de código |
| CA-30 | `UiTextTests.TextosBaseDatos_*` (claves presentes, no vacías, en español, sin nombres de excepciones), `EscaneoTextosTests` con `StartupWindow.xaml` y los diálogos nuevos, prueba del formateo de antigüedad; revisión manual de todos los avisos en la aplicación en español. | Unitaria + manual | `tests/UPlay.Application.Tests/Textos/UiTextTests.cs`; `tests/UPlay.App.Tests/Textos/EscaneoTextosTests.cs`; revisión manual |

## 9. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| La versión de SQLite incluida en `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 no cumple el mínimo 3.46.1 del proveedor EF Core 10 [H] | Baja | Medio | Comprobar `SELECT sqlite_version()` en T-003 antes de escribir el resto; si no cumple, detener la implementación y plantear ajuste de versión al usuario (no se cambia el paquete sin aprobación). |
| EF Core 10 no genera un script adecuado para transacción única o `PRAGMA user_version` no se revierte con el rollback [H] | Media | Alto | Verificar en T-010/T-012 con pruebas CA-03/CA-05 y `UserVersionSeRevierteConRollback`; si falla, detenerse y replantear antes de tareas dependientes (máximo tres intentos; no inventar mecanismo de versión fuera de la spec). |
| El script de migración contiene `PRAGMA foreign_keys` o DDL que no se comporta en transacción única en futuros módulos | Media | Medio | Probar el runner con migraciones v1→v2 representativas y documentar la restricción para los planes de módulos; los scripts son código compilado y revisado. |
| Regresión de SPEC-001 al introducir `StartupWindow` y ampliar `StartupService` | Media | Alto | Mantener los constructores/resultados existentes, conservar los 241 tests de SPEC-001 en verde, añadir pruebas de router y verificación manual del flujo de primer arranque, solo lectura y diálogos. |
| Pruebas de bloqueo de 5 s y concurrencia lentas o inestables | Media | Medio | Un único test de tiempo por caso con tolerancia razonable, carpetas temporales aisladas, sin ejecutar dos procesos de prueba a la vez (restricción conocida del repo) y timeout configurable en pruebas; constante de producción verificada aparte. |
| Antivirus, indexador o copia de seguridad de Windows mantiene el archivo abierto y provoca `Locked` o fallo de `File.Replace` | Media | Medio | Espera de 5 s y aviso con Reintentar/Cerrar; preservar staging y no borrar nada; documentar el caso en pruebas con bloqueo simulado; reintento manual seguro. |
| `File.Replace`/`File.Move` no atómico por uso de volúmenes distintos o permisos | Baja | Alto | Staging siempre en `tmp\` de la misma carpeta de datos; verificar mismo volumen; fallo antes del reemplazo deja base intacta; pruebas CA-08/CA-09/CA-29. |
| Pérdida de datos en migraciones futures por migración destructiva | Baja | Alto | Copia previa validada antes de migrar, transacción única, pruebas de conservación de datos v1→v2 y revisión de cada migración de módulo. |
| Búsqueda por subcadena supera 300 ms con más de 5.000 juegos o en equipo lento | Media | Medio | Medición real en equipo de referencia (CA-26), índices para prefijo/filtros/orden, registro del resultado; si falla, documentar y proponer índice/estrategia en la spec de biblioteca sin cambiar el umbral. |
| P-006 (límite superior de biblioteca) sigue abierto | Alta | Medio | Diseño y pruebas al mínimo confirmado de 5.000; índices escalables y protocolo de medición reutilizable; no se fija un límite superior no aprobado. |
| Usuario elige EF Core 11 en P-005 | Baja | Medio | El plan asume 10.0.16; si el usuario elige 11 al aprobar, revisar APIs y restore en T-002/T-003 antes de continuar. |
| Pruebas de ACL fallan en entornos sin permisos para cambiar ACL o con herencia distinta | Baja | Medio | Reutilizar el patrón de `PermisosTests` de SPEC-001; combinar con inyección de fallos para CA-17/CA-18 y registrar la limitación si el entorno no permite la prueba. |
| Escritura de entradas ficticias en Windows Credential Manager contamina el perfil real | Baja | Bajo | Pruebas con adaptador nativo falso; comprobación manual opcional con prefijo `GAME HUB/credential/test-...` y limpieza explícita; DPAPI se prueba sin Credential Manager. |
| El registro técnico o los diagnósticos filtran secretos, rutas o contenido | Baja | Alto | Detalles solo con nombres relativos/marcadores, `RegexSecretRedactor` y pruebas CA-20/CA-23 que escanean logs, diagnósticos y copias. |
| Coste de `PRAGMA integrity_check` al abrir con 5.000 juegos o bibliotecas mayores | Baja | Medio | Medir en CA-25/CA-26; la apertura ocurre en segundo plano con indicador de carga; si el coste es alto, se documenta para la spec de rendimiento futura sin omitir la comprobación exigida. |

## 10. Orden de implementación

El detalle de tareas está en `tasks.md` (T-001 a T-037). Secuencia y paralelismo:

1. **Preparación (T-001 a T-003)**: crear `context.md` (nivel C), fijar paquetes en `Directory.Packages.props` y verificar en una prueba mínima que el restore, `SELECT sqlite_version()` y `PRAGMA` funcionan. Debe ir primero; T-002/T-003 bloquean cualquier código de base de datos.
2. **Contratos y textos (T-004 a T-008)** en `UPlay.Application`: modelos y puertos de base de datos y credenciales, ampliación de `StartupOutcome`, `StartupService`, `UiText` y `AppEventCode`. Puede avanzar en paralelo con T-009/T-010 mientras no se toquen los mismos archivos.
3. **Núcleo Infrastructure (T-009 a T-016)**: constantes/fábrica SQLite, `GameHubDbContext` + convenciones + línea base, clasificador, copias, migrador, recuperación, bootstrapper, sesión/guardia de integridad, operaciones de archivo, traductor de errores. Dependencia secuencial: T-009 → T-010/T-011 → T-012/T-013 → T-014; T-016 (sesión) → T-015 (bootstrapper). T-016 solo depende de T-009 y puede desarrollarse en paralelo con T-010 a T-014. Las pruebas unitarias de convenciones y clasificador pueden escribirse junto a cada componente (T-017 en adelante).
4. **Pruebas de infraestructura (T-017 a T-027)** por bloques: transacciones/concurrencia/bloqueo/escritura, integridad y registro; apertura/migración/copias/recuperación; convenciones del modelo; proceso de cierre y terminación forzada; capacidad 5.000 juegos y arnés de rendimiento; medición manual CA-26 (T-026, en equipo de referencia); solo lectura/permisos/red. Se pueden paralelizar entre sí una vez disponibles T-010 a T-016, sin dos ejecuciones de prueba simultáneas en el mismo repo.
5. **Credenciales (T-028)** puede desarrollarse en paralelo con el núcleo de BD; solo depende de T-005 y de los paquetes T-002.
6. **Integración con la aplicación (T-029 a T-033)**: `StartupOutcomeRouter`, `StartupWindow`/`StartupViewModel`, `App.xaml.cs`, `AppServices`, avisos de integridad y textos XAML. Depende de T-006, T-007, T-015, T-018 y T-028; no puede ejecutarse antes de que el bootstrapper, la sesión y la bóveda compilen.
7. **Cierre (T-034 a T-037)**: revisión de código y de seguridad (CA-20/22/29/30), verificaciones manuales en el equipo de referencia, ejecución de la suite completa y actualización de la documentación y del estado según corresponda.

Qué puede hacerse en paralelo: contratos/textos (T-004..T-008) con núcleo de infrastructure (T-009..T-016) solo en archivos distintos; pruebas de infraestructura por áreas; credenciales con núcleo. No pueden ejecutarse en paralelo dos agentes sobre los mismos archivos (`StartupService`, `App.xaml.cs`, `UiText`, `AppEventCodes`, `Directory.Packages.props`) ni dos procesos `dotnet test` a la vez.

## 11. Criterios de verificación

La SPEC-002 podrá considerarse **Verificada** solo cuando se cumplan todas estas condiciones (el cambio de estado lo gestiona el usuario según el workflow):

1. Están implementadas todas las tareas de `tasks.md` sin cambios de alcance, arquitectura, stack ni dependencias no aprobados.
2. La suite completa pasa: pruebas existentes de SPEC-001 (sin regresiones, incluidas las 241 actuales) y nuevas pruebas de las secciones 4 y 8; no hay pruebas omitidas sin registrar el motivo.
3. CA-01 a CA-30 tienen evidencia de prueba ejecutada y aprobada; las verificaciones manuales (CA-26, CA-27, CA-28, CA-30 y cualquier comprobación de entorno de CA-29) están registradas con fecha, equipo de referencia, build y resultado en el lugar indicado por `tasks.md`; CA-26 no se declara cumplida sin la medición registrada en el equipo de referencia.
4. La revisión de código (`code-reviewer`) y la revisión de seguridad/privacidad confirman: sin secretos en BD, copias, logs, configuración ni diagnósticos; sin rutas absolutas con nombre de cuenta; sin APIs de modificación de ACL ni elevación; sin eliminación automática de datos/copias; sin red; sin cifrado total del archivo (PQ-03); sin nombres técnicos de excepciones en la interfaz.
5. La revisión de arquitectura confirma las reglas de dependencia (Application sin EF Core/SQLite/ProtectedData; Infrastructure sin App; App solo WinUI) y `SinRedTests`/`ReglasDependenciaTests` en verde.
6. Las hipótesis [H] de este plan (versión SQLite nativa, rollback de `user_version`, formato de historial de EF Core 10, coste de `integrity_check`) están verificadas o resueltas y documentadas; no queda ninguna [H] que afecte al comportamiento.
7. `docs/agent-context/project-map.md` y la documentación afectada reflejan los módulos y contratos nuevos; la limitación de cifrado de PQ-03 queda anotada para la futura documentación de privacidad.
8. Las preguntas P-005 y P-006 tienen respuesta del usuario o consta su decisión de dejarlas abiertas sin bloqueo; P-006 no impide verificar el mínimo de 5.000 juegos.

## 12. Preguntas abiertas

| ID | Pregunta | Bloquea |
|---|---|---|
| P-005 (PQ-01) | **Confirmada (2026-12-31):** EF Core 10.0.16, `Microsoft.Data.Sqlite` 10.0.16, `System.Security.Cryptography.ProtectedData` 10.0.16 y `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 transitivo. | No bloquea. |
| P-006 (PQ-02) | ¿Cuál es el límite superior de tamaño de biblioteca? El mínimo confirmado de 5.000 juegos se cubre con CA-25/CA-26; no se fija límite superior ni se bloquean tareas. | No bloquea ninguna tarea. |
| Q-03 | **Confirmada (2026-12-31), opción A:** con carpeta no escribible y base de versión anterior que requiere migración, no abrirla en solo lectura (no se puede migrar ni copiar); mostrar aviso con Reintentar/Cerrar y no abrir la ventana principal. RF-01 y CA-18 revisados. | No bloquea. |
| Q-04 (verificación) | **Confirmada (2026-12-31):** el equipo de referencia está disponible para las mediciones manuales de CA-26 y CA-27 y las comprobaciones manuales de CA-28 y CA-30. | No bloquea el desarrollo; las mediciones deben registrarse antes de declarar la spec Verificada. |

---

## Anexo A — Fuentes, versiones y certeza (consultadas el 2026-12-30)

Todas las consultas se realizaron el **2026-12-30**. Las versiones de paquetes se verificaron en NuGet (página del paquete publicada por Microsoft) y las capacidades en documentación de Microsoft Learn o sqlite.org; lo no verificado se marca [H] y se comprueba en la tarea indicada.

| Tema | Fuente oficial (URL) | Fecha consulta | Certeza y uso |
|---|---|---|---|
| Cambios de EF Core 9 en migraciones (transacción única) | https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-9.0/breaking-changes | 2026-12-30 | [V] Contexto de la decisión de no usar `MigrateAsync` con transacción externa. |
| Cambios de EF Core 10 (transacciones por migración, migraciones simultáneas) | https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/breaking-changes | 2026-12-30 | [V] En EF Core 10 cada migración se ejecuta en su propia transacción y no se admite transacción explícita con `Migrate`/`MigrateAsync`; bloqueos abandonados de migración. |
| Aplicación de migraciones EF Core | https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying | 2026-12-30 | [V] Confirma el comportamiento de transacciones y migraciones; guía para generar scripts. |
| `IMigrator.GenerateScript` | https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.migrations.imigrator.generatescript?view=efcore-10.0 | 2026-12-30 | [V] Sobrecargas `GenerateScript(from, to, MigrationsSqlGenerationOptions)` y `GenerateScript(from, to, bool)`. |
| `MigrationsSqlGenerationOptions` | https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.migrations.migrationssqlgenerationoptions | 2026-12-30 | [V] Opciones de generación de SQL; `NoTransactions` disponible. |
| Proveedor EF Core SQLite | https://learn.microsoft.com/en-us/ef/core/providers/sqlite/ | 2026-12-30 | [V] Proveedor SQLite de EF Core; requisito mínimo de SQLite 3.46.1. |
| `Microsoft.EntityFrameworkCore.Sqlite` 10.0.16 | https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite/10.0.16 | 2026-12-30 | [V] Versión, dependencias y licencia MIT; publicada el 2026-12-08. |
| `Microsoft.Data.Sqlite` 10.0.16 | https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.16 | 2026-12-30 | [V] Versión, licencia MIT; publicada el 2026-12-08. |
| `System.Security.Cryptography.ProtectedData` 10.0.16 | https://www.nuget.org/packages/System.Security.Cryptography.ProtectedData/10.0.16 | 2026-12-30 | [V] Versión y licencia MIT. |
| `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 | https://www.nuget.org/packages/SQLitePCLRaw.bundle_e_sqlite3/2.1.14 | 2026-12-30 | [V] Versión publicada el 2026-10-13 y licencia Apache-2.0; [H] versión de SQLite nativa incluida (se comprueba en T-003). |
| `Microsoft.Data.Sqlite` cadenas de conexión | https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/connection-strings | 2026-12-30 | [V] `Mode=ReadOnly`, `Foreign Keys`, `Default Timeout` (por defecto 30 s; se fija 5), `Pooling` (por defecto true; se desactiva), alias de claves. |
| Copia de seguridad online de SQLite | https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/backup | 2026-12-30 | [V] `BackupDatabase` copia la base; bloquea escrituras mientras dura y no es cancelable actualmente. |
| `SqliteConnection.BackupDatabase` | https://learn.microsoft.com/en-us/dotnet/api/microsoft.data.sqlite.sqliteconnection.backupdatabase | 2026-12-30 | [V] Firma y disponibilidad en `Microsoft.Data.Sqlite.Core` 10.x. |
| `PRAGMA` de SQLite | https://www.sqlite.org/pragma.html | 2026-12-30 | [V] `integrity_check`, `application_id`, `user_version`, `foreign_keys` (por conexión), `journal_mode` (valor por defecto `delete`). |
| Formato de archivo SQLite | https://www.sqlite.org/fileformat2.html | 2026-12-30 | [V] Cabecera, offset de `user_version` (60) y `application_id` (68). |
| `ProtectedData` (DPAPI) | https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata | 2026-12-30 | [V] `Protect`/`Unprotect` con `DataProtectionScope.CurrentUser`; solo Windows. |
| `CredWriteW` (wincred.h) | https://learn.microsoft.com/en-us/windows/win32/api/wincred/nf-wincred-credwritew | 2026-12-30 | [V] Crea o modifica una credencial del usuario; requiere token con SID activo. |
| `CredReadW` (wincred.h) | https://learn.microsoft.com/en-us/windows/win32/api/wincred/nf-wincred-credreadw | 2026-12-30 | [V] Lee una credencial y devuelve memoria que se libera con `CredFree`. |
| Estructura `CREDENTIALW` (wincred.h) | https://learn.microsoft.com/en-us/windows/win32/api/wincred/ns-wincred-credentialw | 2026-12-30 | [V] `CRED_TYPE_GENERIC`, límites `CRED_MAX_CREDENTIAL_BLOB_SIZE` (2560 bytes) y `CRED_MAX_STRING_LENGTH` (256 caracteres). |
| `File.Replace` | https://learn.microsoft.com/en-us/dotnet/api/system.io.file.replace?view=net-10.0 | 2026-12-30 | [V] Reemplaza un archivo y crea copia de seguridad del reemplazado. |
| `File.Move` | https://learn.microsoft.com/en-us/dotnet/api/system.io.file.move?view=net-10.0 | 2026-12-30 | [V] Mueve archivos; `overwrite:false` falla si el destino existe. |
| `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1 (referencia para P-005) | https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite/11.0.1 | 2026-12-30 | [V] Versión publicada el 2026-12-08; no se adopta por la recomendación de alineación con .NET 10 LTS (P-005), pendiente de confirmación del usuario. |
| Rollback de `PRAGMA user_version` | Sin documentación oficial localizada; demostración comunitaria en foro de SQLite | 2026-12-30 | [H] Se verifica en T-010/T-012 mediante `UserVersionSeRevierteConRollback` y CA-05. |
| Versión de SQLite dentro del bundle 2.1.14 | No expuesta en la página del paquete | 2026-12-30 | [H] Se verifica con `SELECT sqlite_version()` en T-003. |
| Formato de filas de `__EFMigrationsHistory` y sincronización con `user_version` | Documentación de EF Core y prueba con `GenerateScript` | 2026-12-30 | [H] Se verifica en T-010/T-012 con la generación real de EF Core 10.0.16. |


