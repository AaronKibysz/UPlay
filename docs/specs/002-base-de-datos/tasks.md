# Tareas — SPEC-002: Base de datos

| Campo | Valor |
|---|---|
| Estado del plan | Plan aprobado (`plan.md`) |
| Nivel de trabajo | C |
| Spec aprobada | 2026-12-30; revisión Q-03 aprobada el 2026-12-31 |
| Plan aprobado por el usuario | Sí, 2026-12-31, mensaje «todo aprobado, inicia» |
| Estado de implementación | En curso: T-001 a T-010 hechas (2026-12-31); T-011 a T-037 pendientes |

> Documento preparado por `planner`. Plan aprobado por el usuario el 2026-12-31, incluidas P-005 (**EF Core 10.0.16**), Q-03 (opción A) y Q-04 (equipo de referencia disponible). Ninguna tarea queda bloqueada por P-006 (límite superior de biblioteca).
>
> **Nota de roles (2026-12-31):** los perfiles `planner`, `documenter`, `tester` y `code-reviewer` se han integrado en `researcher`, `implementer`, `quality-engineer` y `documentation` (`docs/workflow.md` §1). En las asignaciones de abajo, `documenter` → `documentation`, `tester` y `code-reviewer` → `quality-engineer`. Las notas de cierre que citan perfiles antiguos son históricas y no se modifican.
>
> **Estado (2026-12-31):** T-001 a T-010 completadas. T-011 siguiente. Cambios sin confirmar en el árbol de trabajo (pendientes de commit por el usuario). Las tareas T-002 a T-010 las ejecutó el agente principal porque el subagente `implementer` no tenía permisos de escritura en su sesión.
>
> **Provisional:** `src/UPlay.App/Hosting/AppServices.cs` contiene `PendingDatabaseBootstrapper` y `PendingDatabaseSession` (marcadores, `WritesAllowed=false`). T-031 debe sustituirlos por el bootstrapper real y eliminarlos.
>
> **Registro T-010:** `GameHubDbContext` vacío, `DatabaseConventions` (aplicación y validación), migración `20261230000000_InitialBaseline`, instantánea y `DatabaseMigrationCatalog`. Verificado [H]: `IMigrator.GenerateScript(..., NoTransactions)` no incluye `BEGIN`/`COMMIT`/`ROLLBACK`; ejecutado dentro de una transacción propia crea `__EFMigrationsHistory` coherente, `application_id` = 1195922754 (`0x47485542`), `user_version` = 1 e `integrity_check` = `ok`; el modelo de producción no tiene entidades. Infrastructure.Tests: 187 en verde.
>
> **Registro T-003:** SQLite 3.54.0 (bundle `SQLitePCLRaw` 2.1.14) ≥ 3.46.1; `PRAGMA application_id`/`user_version` legibles y escribibles; `integrity_check` = `ok`; `user_version` se revierte con `ROLLBACK` dentro de transacción [H confirmada]; 136 pruebas en verde en `UPlay.Infrastructure.Tests`; build 0 errores/0 advertencias.
>
> **Registro T-004 a T-009:** contratos `BaseDatos` y `Credenciales` en `UPlay.Application`; `StartupOutcome`/`StartupService` ampliados con `IDatabaseBootstrapper` (AppServices usa un bootstrapper provisional hasta T-031); grupo `UiText.BaseDatos`; 28 códigos de evento con mapeo en `LogWriter`; constantes, fábrica SQLite, operaciones de archivo y traductor de errores. Pruebas: Application 99 en verde; Infrastructure 183 en verde; build 0 errores/0 advertencias. `DatabaseProblem` incluye `Unknown` para errores no clasificables.

## 1. Convenciones

- **Agente responsable:** `implementer` para código y pruebas de cada tarea; `tester` ejecuta la suite de un bloque y las verificaciones manuales en el equipo de referencia; `documenter` mantiene documentación e índices; `code-reviewer` revisa al cierre. Los informes de subagentes no aprueban nada.
- **Límite de implementadores:** dos implementadores no modifican los mismos archivos a la vez. No se ejecutan dos procesos `dotnet test` simultáneamente (restricción conocida del repositorio con Microsoft.Testing.Platform). Se usa `dotnet test --project <ruta>` por proyecto.
- **Pruebas:** toda prueba se ejecuta y se registra; no se declara superada sin ejecución. Los resultados de las verificaciones manuales se registran en `docs/specs/002-base-de-datos/medicion-rendimiento.md` (CA-26) y `docs/specs/002-base-de-datos/verificacion-manual.md` (resto de manuales), con fecha, equipo de referencia, build y resultado.
- **Datos y seguridad:** solo datos ficticios en pruebas; nunca secretos reales de plataformas ni cuentas reales; no se modifican permisos ni se eleva privilegios; no se borran bases, copias ni archivos dañados; no se ejecutan operaciones Git que modifiquen el repositorio.
- **Cada tarea** termina con el informe de cierre de `docs/workflow.md`, sección 8, y registra sus pruebas y archivos tocados.

## 2. Tareas emitidas

| ID | Título | Dependencias | Agente | Pruebas (CA) |
|---|---|---|---|---|
| T-001 | Documento de contexto de nivel C (`context.md`) | Aprobación del plan | documenter | Revisión documental |
| T-002 | Paquetes NuGet fijados y referencias de Infrastructure | Aprobación del plan, T-001 | implementer | Build/restore; revisión de dependencias |
| T-003 | Verificación de SQLite, EF Core 10 y `PRAGMA` en pruebas | T-002 | implementer | Prueba de plataforma (versión SQLite ≥3.46.1, `user_version`/`application_id`); bloqueo de tareas posteriores si falla |
| T-004 | Contratos de base de datos en `UPlay.Application` | T-002 | implementer | Compilación y pruebas unitarias de modelos/contratos |
| T-005 | Contratos de credenciales y validación de claves en `UPlay.Application` | T-002 | implementer | Pruebas unitarias de claves y resultados |
| T-006 | Ampliación de `StartupOutcome` y `StartupService` con el puerto de base de datos | T-004, T-005 | implementer | CA-04, CA-05, CA-06, CA-07, CA-16 (resultados de arranque con dobles) |
| T-007 | Textos de base de datos en `UiText` | T-004 | implementer | CA-30 (parte), CA-08 (plantillas de confirmación) |
| T-008 | Códigos de evento de base de datos y mapeo en `LogWriter` | T-004, T-007 | implementer | CA-23 (parte) |
| T-009 | Constantes, fábrica SQLite, operaciones de archivo y traductor de errores | T-003, T-004 | implementer | Pruebas unitarias de cadena de conexión, timeout 5 s y traducción de errores |
| T-010 | `GameHubDbContext`, `DatabaseConventions` y línea base v1 (con prueba de rollback de `user_version`) | T-002, T-009 | implementer | CA-19 (convenciones), CA-03 (esquema v1), verificación de [H] `user_version` |
| T-011 | Clasificador de apertura y lectura en solo lectura | T-009, T-010 | implementer | CA-02, CA-06, CA-07, CA-18 (clasificación) |
| T-012 | Catálogo de migraciones y migrador atómico | T-010, T-011 | implementer | CA-03, CA-05 (parte), CA-07 |
| T-013 | Copias previas, validación y selección de copia válida | T-009, T-011 | implementer | CA-04 (parte), CA-11 |
| T-014 | Servicio de recuperación: preservación del dañado, restauración y creación nueva | T-011, T-012, T-013 | implementer | CA-08, CA-09, CA-10, CA-12, CA-22 |
| T-015 | `DatabaseBootstrapper`: flujos CU-01 a CU-05 y RF-01 a RF-13 | T-011, T-012, T-013, T-014, T-016 | implementer | CA-01 a CA-12 (integración) |
| T-016 | Sesión de base de datos, escritura exclusiva y guardia de integridad | T-009 | implementer | CA-13, CA-15, CA-17, CA-24 (base) |
| T-017 | Pruebas de transacciones, concurrencia, bloqueo 5 s y fallos de escritura | T-015, T-016 | implementer | CA-13, CA-15, CA-16, CA-17 |
| T-018 | Integridad en ejecución: detección, evento y bloqueo de escrituras | T-016 | implementer | CA-24 |
| T-019 | Registro técnico de fallos de base de datos y sanitización | T-008, T-015, T-018 | implementer | CA-23 |
| T-020 | Esquema representativo de pruebas y pruebas de convenciones del modelo | T-010, T-012 | implementer | CA-19 |
| T-021 | Pruebas de apertura, creación, versión futura, daño y base ausente | T-006, T-011, T-015, T-023 | implementer | CA-01, CA-02, CA-06, CA-07, CA-12 |
| T-022 | Pruebas de migración, copia previa fallida y reintento | T-012, T-013, T-015 | implementer | CA-03, CA-04, CA-05, CA-11 |
| T-023 | Pruebas de recuperación, preservación y no eliminación | T-007, T-014, T-015 | implementer | CA-08, CA-09, CA-10, CA-12, CA-22 |
| T-024 | Proceso auxiliar `UPlay.CrashHelper` y pruebas de terminación forzada | T-015, T-022, T-023 | implementer | CA-14, CA-05/CA-12 (interrupción) |
| T-025 | Capacidad con 5.000 juegos y arnés de medición de consultas | T-020, T-021, T-022 | implementer | CA-25, preparación de CA-26 |
| T-026 | Medición manual de rendimiento CA-26 en equipo de referencia | T-025 | tester | CA-26 |
| T-027 | Pruebas de solo lectura, permisos heredados y ausencia de red | T-015, T-016, T-020 | implementer | CA-18, CA-28 (automatizada), CA-29 |
| T-028 | Bóveda de credenciales DPAPI + Windows Credential Manager | T-005 | implementer | CA-20, CA-21 |
| T-029 | Router de resultados de arranque en `UPlay.App` | T-006, T-007 | implementer | CA-04, CA-05, CA-06, CA-07, CA-16, CA-24 (parte UI) |
| T-030 | Ventana de carga `StartupWindow` y `StartupViewModel` | T-007, T-029 | implementer | CA-27 (estado de carga inicial), CA-30 (XAML) |
| T-031 | Integración del arranque de base de datos en `App.xaml.cs` y `AppServices` | T-015, T-018, T-028, T-029, T-030 | implementer | CA-04, CA-05, CA-06, CA-07, CA-16, CA-21, CA-24, CA-27 (host) |
| T-032 | Avisos de solo lectura/integridad y estados de carga de secciones | T-031 | implementer | CA-24, CA-27 |
| T-033 | Pruebas de textos y escaneo XAML | T-030, T-031, T-032 | implementer | CA-30 (automatizada) |
| T-034 | Revisión de código, seguridad y privacidad | T-019, T-024, T-027, T-028, T-033 | code-reviewer | CA-20, CA-22, CA-29, CA-30 (revisión) |
| T-035 | Verificaciones manuales en host y equipo de referencia (CA-27, CA-28, CA-30) | T-031, T-032, T-033 | tester | CA-27, CA-28, CA-30 (manual) |
| T-036 | Ejecución final de la suite completa y verificación de criterios | T-017, T-019, T-021, T-022, T-023, T-024, T-025, T-026, T-027, T-028, T-031, T-032, T-034, T-035 | tester | Suite completa; registro de resultados |
| T-037 | Actualización de documentación, `MEMORY.md`, notas de cierre y estado | T-036 | documenter | Revisión documental; criterios de verificación del plan §11 |

## 3. Detalle de tareas

### T-001 — Documento de contexto de nivel C (`context.md`)

- **Objetivo:** dejar el contexto operativo de SPEC-002 para los agentes de implementación, sin implementar código.
- **Dependencias:** aprobación del plan por el usuario.
- **Agente:** `documenter`.
- **Archivos previstos:** crear `docs/specs/002-base-de-datos/context.md` (estructura similar a `docs/specs/001-fundacion-arquitectonica/context.md`), actualizar enlaces en `docs/agent-context/project-map.md` si corresponde.
- **Contenido:** resumen de la spec aprobada y del plan; decisiones D-01 a D-08 y PQ-03; estado de SPEC-001 (241 pruebas en verde, C-06/T-022 manual pendiente); puertos y archivos previstos; comandos de build/prueba; restricciones de seguridad, permisos y política de no borrado; registro de P-005/P-006/Q-03/Q-04; lista de verificación de cierre.
- **Pruebas:** revisión documental contra `plan.md` y `spec.md`; sin enlaces rotos.
- **Criterio de finalización:** `context.md` existe, está en español, no contradice la spec ni el plan y recoge todas las restricciones de seguridad y la política de permisos aplicable.

### T-002 — Paquetes NuGet fijados y referencias de Infrastructure

- **Objetivo:** fijar las dependencias del plan §6 y preparar `UPlay.Infrastructure` para EF Core/SQLite/ProtectedData sin añadir paquetes no aprobados.
- **Dependencias:** T-001.
- **Agente:** `implementer`.
- **Archivos previstos:** modificar `Directory.Packages.props` (añadir `PackageVersion` de `Microsoft.EntityFrameworkCore.Sqlite` 10.0.16, `Microsoft.Data.Sqlite` 10.0.16, `System.Security.Cryptography.ProtectedData` 10.0.16 y `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 como transitiva fijada); modificar `src/UPlay.Infrastructure/UPlay.Infrastructure.csproj` (referencias a los tres primeros paquetes; no referenciar `Microsoft.Data.Sqlite.Core` ni proveedores alternativos).
- **Pruebas:** `dotnet restore` y `dotnet build UPlay.sln` sin errores ni advertencias; inspección de `project.assets.json`/árbol de paquetes para confirmar ausencia de proveedores SQLite alternativos y de paquetes de red; registrar versiones resueltas.
- **Criterio de finalización:** versiones exactas fijadas centralmente; restore/build correctos; ninguna dependencia distinta de las aprobadas en el plan §6.

### T-003 — Verificación de SQLite, EF Core 10 y `PRAGMA` en pruebas

- **Objetivo:** comprobar empíricamente las hipótesis de plataforma antes de escribir el resto de código.
- **Dependencias:** T-002.
- **Agente:** `implementer`.
- **Archivos previstos:** crear `tests/UPlay.Infrastructure.Tests/BaseDatos/TestSupport/PlataformaTests.cs` (o carpeta equivalente) y, si hace falta, un `DbConnection` mínimo de prueba.
- **Pruebas:**
  - `Microsoft.Data.Sqlite` abre una base temporal y `SELECT sqlite_version()` devuelve una versión ≥ 3.46.1 (requisito del proveedor EF Core SQLite); registrar la versión exacta y la del bundle.
  - `PRAGMA application_id` y `PRAGMA user_version` se leen y escriben; `PRAGMA integrity_check` devuelve `ok`.
  - `PRAGMA user_version` escrito dentro de una transacción se revierte con `ROLLBACK` [H]; si no se revierte, detener y reportar al agente principal antes de continuar.
  - Ejecutar un script generado con `MigrationsSqlGenerationOptions.NoTransactions` dentro de una transacción SQLite propia (se completa en T-010/T-012; aquí basta la prueba de plataforma).
- **Criterio de finalización:** pruebas ejecutadas y registradas; versión SQLite exacta documentada en el informe; si alguna hipótesis falla, se detiene y se informa sin inventar solución ni continuar tareas dependientes (máximo tres intentos).

### T-004 — Contratos de base de datos en `UPlay.Application`

- **Objetivo:** definir los tipos y puertos públicos de `plan.md` §4.2 y §4.3 sin dependencias de infraestructura.
- **Dependencias:** T-002.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Application/BaseDatos/DatabaseEnums.cs`, `DatabaseModels.cs`, `IDatabaseBootstrapper.cs`, `IDatabaseRecoveryService.cs`, `IDatabaseSession.cs`; `tests/UPlay.Application.Tests/BaseDatos/ContratosBaseDatosTests.cs`.
- **Pruebas:** compilación con `Nullable` y advertencias como errores; pruebas unitarias de valores por defecto e invariantes de registros (`DatabaseRecoveryOffer`, `DatabaseOpened`, resultados); comprobar que `UPlay.Application` no referencia EF Core/SQLite/`ProtectedData`/WinUI (se amplía en T-027/T-034).
- **Criterio de finalización:** contratos compilan, están documentados con XML doc y permiten representar todos los resultados de plan §4; sin E/S ni dependencias externas.

### T-005 — Contratos de credenciales y validación de claves en `UPlay.Application`

- **Objetivo:** definir `ICredentialVault` y resultados de lectura/escritura/eliminación (plan §4.5) con validación de identificadores lógicos.
- **Dependencias:** T-002.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Application/Credenciales/ICredentialVault.cs`, `CredentialModels.cs` (incluye validación de `key` con `^[a-z0-9][a-z0-9._-]{0,63}$` y límites); `tests/UPlay.Application.Tests/Credenciales/CredentialKeyTests.cs`.
- **Pruebas:** claves válidas e inválidas (vacías, mayúsculas, espacios, separadores, longitud > 64, caracteres de control); `Secret` nunca viaja en resultados de error; no se registra el secreto en `ToString()` (revisar que los registros no lo impriman).
- **Criterio de finalización:** contratos compilan y pruebas unitarias pasan; ningún método devuelve texto plano de respaldo ni expone el secreto en errores.

### T-006 — Ampliación de `StartupOutcome` y `StartupService` con el puerto de base de datos

- **Objetivo:** integrar `IDatabaseBootstrapper` en el orden de arranque (plan §2 y §4.3) conservando el comportamiento de SPEC-001.
- **Dependencias:** T-004, T-005.
- **Agente:** `implementer`.
- **Archivos previstos (modificar):** `src/UPlay.Application/Arranque/StartupOutcome.cs`, `StartupService.cs`; (crear/modificar pruebas) `tests/UPlay.Application.Tests/Arranque/StartupServiceTests.cs` y nuevos dobles de `IDatabaseBootstrapper` en `tests/UPlay.Application.Tests/Arranque/Fakes/` o similar.
- **Contenido:** añadir `StartupDatabaseNeedsRecovery`, `StartupDatabaseBlocked` y propiedades `init` opcionales `Database`/`DatabaseSession` en `StartupReady`/`StartupReadOnly`; invocar el bootstrapper tras el estado de carpeta y antes de constancia/configuración cuando corresponda; aplicar reglas 1–7 de plan §4.3; no registrar `APP_START` en bloqueos; conservar constructores posicionales existentes y pruebas de SPEC-001.
- **Pruebas:** casos con dobles: base lista → `StartupReady` con sesión; solo lectura con base → `StartupReadOnly` con sesión; recuperación → `StartupDatabaseNeedsRecovery`; bloqueos por cada `DatabaseProblem` → `StartupDatabaseBlocked` con `CanRetry`; carpeta no escribible sin base → `StartupReadOnly` de SPEC-001; `APP_START` no se registra en bloqueo; segunda instancia no prepara base.
- **Criterio de finalización:** todas las pruebas de `StartupServiceTests` (antiguas adaptadas y nuevas) pasan; no se rompen los contratos de SPEC-001.

### T-007 — Textos de base de datos en `UiText`

- **Objetivo:** centralizar todos los textos visibles nuevos en el grupo `BaseDatos` de `UiText` (plan §4.6), en español y sin nombres técnicos.
- **Dependencias:** T-004.
- **Agente:** `implementer`.
- **Archivos previstos (modificar):** `src/UPlay.Application/Textos/UiText.cs` (grupo `BaseDatos` y alta en `All`/`CreateEntries`); `tests/UPlay.Application.Tests/Textos/UiTextTests.cs`.
- **Pruebas:** claves de carga, errores, títulos, acciones, confirmaciones (antigüedad, reemplazo, pérdida, conservación del dañado), solo lectura, integridad y credenciales; formato de antigüedad con días/horas/minutos y sin exponer tipos de excepción ni rutas absolutas; todas las claves presentes en `All`.
- **Criterio de finalización:** pruebas de `UiTextTests` pasan; no hay literales visibles nuevos fuera de `UiText` en Application.

### T-008 — Códigos de evento de base de datos y mapeo en `LogWriter`

- **Objetivo:** añadir los códigos de evento de plan §4.6 y su mapeo explícito en `LogWriter.CodeText`.
- **Dependencias:** T-004, T-007.
- **Agente:** `implementer`.
- **Archivos previstos (modificar):** `src/UPlay.Application/Eventos/AppEventCode.cs`, `src/UPlay.Infrastructure/Registro/LogWriter.cs`; `tests/UPlay.Infrastructure.Tests/Registro/EventosObligatoriosTests.cs` (ampliar) y/o `LogWriterTests.cs`.
- **Pruebas:** todos los códigos nuevos se escriben y leen con su texto `DATABASE_*`/`CREDENTIAL_*` esperado (sin depender del fallback `ToString().ToUpperInvariant()`); eventos antiguos de SPEC-001 sin cambios.
- **Criterio de finalización:** mapeo explícito completo; pruebas de eventos pasan; build sin advertencias.

### T-009 — Constantes, fábrica SQLite, operaciones de archivo y traductor de errores

- **Objetivo:** crear la base técnica de infraestructura para abrir conexiones y manipular archivos de forma controlada y testeable.
- **Dependencias:** T-003, T-004.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/BaseDatos/DatabaseConstants.cs`, `SqliteConnectionFactory.cs`, `DatabaseFileOperations.cs` (con interfaz interna de operaciones), `SqliteErrorTranslator.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/TestSupport/SqliteConnectionFactoryTests.cs`, `SqliteErrorTranslatorTests.cs`, `DatabaseFileOperationsTests.cs`.
- **Contenido:** constantes de nombres/rutas relativas, `ApplicationId` `0x47485542`, versión 1, formatos de nombre con UTC y nonce; cadenas de conexión con `Default Timeout=5`, `Pooling=False`, `Foreign Keys=True`, `Mode=ReadOnly` según uso; comandos con cancelación de 5 s; operaciones de archivo sin modificaciones de ACL y con validación de rutas dentro de la carpeta de datos; traducción de `SqliteException` (busy/locked, corrupt/notadb, full/ioerr, cantopen/perm), `IOException`, `UnauthorizedAccessException` a `DatabaseProblem`.
- **Pruebas:** composición exacta de cadenas de conexión; timeout constante de 5 s; traducción de códigos SQLite conocidos y desconocidos; nombres únicos de copia con UTC/nonce; operaciones de archivo no salen de la carpeta; sin APIs de ACL.
- **Criterio de finalización:** pruebas unitarias pasan; no hay conexiones agrupadas ni `Mode` incorrecto en ninguna ruta; sin dependencias de `UPlay.App`.

### T-010 — `GameHubDbContext`, `DatabaseConventions` y línea base v1

- **Objetivo:** crear el modelo EF Core de producción vacío (v1) con las convenciones comunes verificables y la migración línea base.
- **Dependencias:** T-002, T-009.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/BaseDatos/GameHubDbContext.cs`, `DatabaseConventions.cs`, `Migrations/20261230000000_InitialBaseline.cs`, `Migrations/GameHubDbContextModelSnapshot.cs`, `DatabaseMigrationCatalog.cs` (o parte de `DatabaseConstants.cs`); `tests/UPlay.Infrastructure.Tests/BaseDatos/ConvencionesModeloTests.cs` (parte), `PragmaPruebasTests.cs`.
- **Contenido:** `GameHubDbContext` sin entidades de negocio en producción; `DatabaseConventions` con reglas de plan §5.3 (UUID `Guid` no generado por BD, fechas UTC con sufijos `Utc`, duraciones `Seconds` enteras con `CHECK >= 0`, FK `Restrict`, estadísticas externas separadas con procedencia, imágenes por ruta sin `byte[]`/BLOB); migración v1 vacía; catálogo `1 -> InitialBaseline` inyectable; prueba de `PRAGMA user_version` con rollback [H] y de `application_id`.
- **Pruebas:** el validador de convenciones acepta un modelo representativo correcto y rechaza cada violación (se completa en T-020); `GenerateScript` de la línea base se ejecuta en base temporal y deja `__EFMigrationsHistory` coherente [H a verificar]; `integrity_check=ok`; `user_version=1`; `application_id` GHUB.
- **Criterio de finalización:** pruebas pasan; línea base no crea tablas de negocio; resultados de las hipótesis [H] documentados en el informe de cierre.

### T-011 — Clasificador de apertura y lectura en solo lectura

- **Objetivo:** implementar la clasificación exacta de plan §5.4 (ausente, dañada, truncada, formato/versión desconocida, futura, actual, anterior migrable o sin migración, bloqueo, permiso, solo lectura).
- **Dependencias:** T-009, T-010.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/BaseDatos/DatabaseOpenClassifier.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/ClasificadorAperturaTests.cs` (o dentro de `AperturaBaseDatosTests.cs`).
- **Contenido:** inspección de archivo (tamaño, cabecera, sidecars), apertura con espera máxima 5 s, `PRAGMA application_id`/`integrity_check`/`user_version`, coherencia con `__EFMigrationsHistory`, modo `Mode=ReadOnly`, rechazo de rutas/nombres ajenos; nunca crea ni modifica archivos; no lanza excepciones de E/S hacia fuera.
- **Pruebas:** teoría con archivo ausente, tamaño cero, basura/truncado, `application_id` ajeno, `integrity_check` fallido (página corrupta), versión futura, versión actual, versión anterior migrable, versión 0/desconocida, bloqueo y permiso; verifica que un archivo sin permisos de escritura se clasifica en solo lectura si la carpeta no es escribible; duración de espera de bloqueo ≤ 5 s + margen.
- **Criterio de finalización:** pruebas de clasificación pasan en carpeta temporal; ningún caso modifica el archivo inspeccionado (hash antes/después).

### T-012 — Catálogo de migraciones y migrador atómico

- **Objetivo:** implementar la migración EF Core en transacción SQLite única (plan §5.5.3) con catálogo inyectable.
- **Dependencias:** T-010, T-011.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/BaseDatos/DatabaseMigrationRunner.cs`, ampliación de `DatabaseMigrationCatalog.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/TestSupport/MigracionesPrueba.cs` (versión 2 representativa), `tests/UPlay.Infrastructure.Tests/BaseDatos/MigracionBaseDatosTests.cs` (parte).
- **Contenido:** validación de ruta de migraciones `from → to`; generación con `IMigrator.GenerateScript(from, to, MigrationsSqlGenerationOptions.NoTransactions)`; ejecución de script + `PRAGMA user_version = to` dentro de `BEGIN IMMEDIATE`/`COMMIT`; rollback y mapeo de errores; verificación posterior de versión, historial, integridad y datos; nunca usa `Migrate`/`MigrateAsync`; admite catálogo de producción (v1) y de prueba (v1→v2).
- **Pruebas:** migración v1→v2 correcta con datos conservados; fallo SQL a mitad revierte todo y deja versión anterior; fallo antes de commit; `user_version` revierte con rollback; migración encadenada hipotética v1→v2→v3 (si el catálogo de prueba lo permite) o al menos validación de ruta; segunda ejecución es idempotente/no migra si ya está en versión actual.
- **Criterio de finalización:** pruebas CA-03/CA-05 (parte) pasan; el script generado no contiene transacciones propias conflictivas (verificado en el informe); sin uso de `MigrateAsync`.

### T-013 — Copias previas, validación y selección de copia válida

- **Objetivo:** implementar creación de copias previas con `BackupDatabase`, validación y elección de la copia válida más reciente (plan §5.5.3 y §5.5.4).
- **Dependencias:** T-009, T-011.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/BaseDatos/DatabaseBackupManager.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/CopiasBaseDatosTests.cs` (parte).
- **Contenido:** creación de `backups\` solo al escribir; nombre único UTC+nonce; `BackupDatabase` hacia archivo destino; `Flush(flushToDisk:true)` cuando aplique; validación de copia en solo lectura (tamaño > 0, apertura, `application_id`, `integrity_check`, versión reconocida); enumeración de `backups\` con regex estricta (sin `backups\damaged`), ordenación por marca UTC descendente y `LastWriteTimeUtc`; nunca borra ni sobrescribe copias; copia parcial se conserva.
- **Pruebas:** copia válida creada y validada; detección de copia parcial/truncada/corrupta/versión futura/versión antigua sin migración/application_id ajeno; selección de la más reciente válida saltando inválidas más nuevas; nombre nuevo no colisiona; fallo inyectado de creación deja base intacta y copia parcial conservada; sin crear `backups\` en solo lectura.
- **Criterio de finalización:** pruebas de copias y validación pasan; no hay ningún `File.Delete` sobre copias; nombres válidos conforme a plan §5.1.

### T-014 — Servicio de recuperación: preservación del dañado, restauración y creación nueva

- **Objetivo:** implementar `IDatabaseRecoveryService` según plan §5.5.5 y §5.5.4.
- **Dependencias:** T-011, T-012, T-013.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/BaseDatos/DatabaseRecoveryService.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionBaseDatosTests.cs` (parte).
- **Contenido:** preservación del archivo dañado y sidecars en `backups\damaged\damaged-{utc}-{nonce}.db` con verificación de tamaño; aborto si falla la preservación; staging de restauración en `tmp\restore-{guid}.db` verificado; reemplazo con `File.Replace`/`File.Move` e `ClearAllPools`; revalidación de la copia elegida; restauración de copia de versión anterior deja que el siguiente `PrepareAsync` migre; creación nueva en `tmp\create-{guid}.db` verificada y reemplazo atómico con preservación previa; nunca crea base nueva sin que el usuario haya invocado la acción; nunca borra archivos/copias.
- **Pruebas:** restauración con base dañada y con base ausente; preservación del dañado presente; fallo de preservación aborta sin tocar base activa; fallo de staging/validación/reemplazo deja base sin cambios o recuperable y copia válida intacta; creación nueva con y sin base dañada; copia de versión anterior se migra después con nueva copia previa; nombres libres sin sobrescribir.
- **Criterio de finalización:** pruebas CA-08/CA-09/CA-10/CA-12/CA-22 (parte) pasan; ninguna ruta de código elimina bases, copias o dañados.

### T-015 — `DatabaseBootstrapper`: flujos CU-01 a CU-05 y RF-01 a RF-13

- **Objetivo:** orquestar clasificador, creación, migrador, copias, recuperación y sesión en `IDatabaseBootstrapper.PrepareAsync`.
- **Dependencias:** T-011, T-012, T-013, T-014, T-016.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/BaseDatos/DatabaseBootstrapper.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/AperturaBaseDatosTests.cs`, `IntegracionBootstrapperTests.cs`.
- **Contenido:** aplicar exactamente el orden de plan §5.4/§5.5: estado de carpeta (no escribible → solo lectura/no crear), ausencia con/sin copias, base existente, versión actual, futura, anterior migrable, daño; crear v1 en transacción; copiar antes de migrar y abortar si falla; migrar en transacción única; devolver `DatabaseOpened`/`DatabaseRecoveryRequired`/`DatabaseBlocked`; respetar `DataFolderStatus` recibido sin volver a crear carpetas; traducir todas las excepciones; registrar eventos mediante `IAppLog` (sanitizados).
- **Pruebas de integración:** primera apertura crea v1 vacía; apertura actual no modifica; versión futura bloquea sin tocar nada; daño y formato desconocido devuelven oferta; base ausente con copias válidas/no válidas; migración completa con copia; fallo de copia no migra; fallo de migración revierte y segundo arranque reintenta; carpeta no escribible con y sin base; ruta con acentos/eñe; reapertura tras cada flujo.
- **Criterio de finalización:** pruebas de bootstrapper para CA-01..CA-12 (parte de integración) pasan; cada flujo deja los archivos esperados y no crea/modifica nada fuera de lo permitido.

### T-016 — Sesión de base de datos, escritura exclusiva y guardia de integridad

- **Objetivo:** implementar `IDatabaseSession`, `IDatabaseWriteScope`, `IDatabaseConnection` y la fábrica de conexiones de sesión.
- **Dependencias:** T-009.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/BaseDatos/DatabaseSession.cs`, ampliaciones de `SqliteConnectionFactory.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/SesionBaseDatosTests.cs`.
- **Contenido:** `WritesAllowed` según modo y salud; semáforo por sesión + `BEGIN IMMEDIATE`; timeout de 5 s en espera y comandos; rollback al liberar con error; conexiones `Pooling=False`; `VerifyIntegrityAsync` con `PRAGMA integrity_check`; detección de errores de corrupción (`SQLITE_CORRUPT`/`SQLITE_NOTADB`) en cualquier comando/lectura; transición a fallo de integridad y evento único; `DisposeAsync` cierra y libera sin borrar archivos.
- **Pruebas:** escritura confirmada y lectura posterior; dos escrituras concurrentes serializan; cancelación provoca rollback; fallo de integridad simulado bloquea escrituras posteriores; `VerifyIntegrityAsync` devuelve false y eleva evento al corromper archivo; liberar sesión antes de reemplazar archivos.
- **Criterio de finalización:** pruebas de sesión pasan; no queda ninguna conexión abierta tras `DisposeAsync`; API cumple plan §4.2/§5.6.

### T-017 — Pruebas de transacciones, concurrencia, bloqueo 5 s y fallos de escritura

- **Objetivo:** cubrir CA-13, CA-15, CA-16 y CA-17 con pruebas de integración y ajustar la implementación si hace falta dentro del alcance del plan.
- **Dependencias:** T-015, T-016.
- **Agente:** `implementer` (ejecución y registro pueden apoyarse en `tester`).
- **Archivos previstos (crear):** `tests/UPlay.Infrastructure.Tests/BaseDatos/TransaccionesBaseDatosTests.cs`, `ConcurrenciaBaseDatosTests.cs`, `BloqueoBaseDatosTests.cs`, `FallosEscrituraTests.cs`; ampliaciones de `SqliteConnectionFactory.cs`/`DatabaseSession.cs`/`DatabaseFileOperations.cs` solo si una prueba descubre un fallo dentro del plan.
- **Pruebas:**
  - CA-13: fallo SQL/E/S a mitad de transacción revierte todo; cancelación revierte; lo confirmado antes permanece.
  - CA-15: varios escritores y lectores concurrentes sin pérdida ni inconsistencias; bloqueo externo de > 5 s hace fallar la escritura en ~5 s con `Locked`; liberado el bloqueo, reintento correcto; constante de producción de 5 s comprobada.
  - CA-16: bloqueo al arrancar agota 5 s y devuelve bloqueo; archivo sin permiso de lectura simulado devuelve `AccessDenied`; base intacta.
  - CA-17: fallo de espacio/permisos/readonly inyectado en operación y en archivo; operación completa cancelada, estado anterior conservado, evento y traducción de dominio.
- **Criterio de finalización:** las cuatro pruebas de CA-13/15/16/17 pasan en ejecución individual (sin dos procesos `dotnet test` a la vez) y sus duraciones se registran; ninguna se marca superada si no se ejecutó.

### T-018 — Integridad en ejecución: detección, evento y bloqueo de escrituras

- **Objetivo:** cerrar CA-24/RF-18 en infraestructura (detección tras apertura, bloqueo de escrituras, evento y conservación de archivos).
- **Dependencias:** T-016.
- **Agente:** `implementer`.
- **Archivos previstos (crear/modificar):** `tests/UPlay.Infrastructure.Tests/BaseDatos/IntegridadEnEjecucionTests.cs`; ajustes en `DatabaseSession.cs`/`SqliteErrorTranslator.cs` si hacen falta.
- **Pruebas:** con sesión abierta se simula corrupción o fallo de `VerifyIntegrityAsync`; `WritesAllowed` pasa a false; siguiente `AcquireWriteAsync` falla con `IntegrityFailureDuringUse`; evento se eleva una sola vez; no se modifica ni elimina la base ni copias; el archivo/copia se conservan para recuperación; el logger recibe `DATABASE_INTEGRITY_FAILURE` (se coordina con T-019).
- **Criterio de finalización:** prueba CA-24 de infraestructura pasa; integración con UI queda en T-032.

### T-019 — Registro técnico de fallos de base de datos y sanitización

- **Objetivo:** asegurar que todos los fallos de apertura, migración, integridad, bloqueo y recuperación se registran sin secretos, rutas absolutas con nombre de cuenta, contenido de la base ni datos personales (CA-23/RF-17).
- **Dependencias:** T-008, T-015, T-018.
- **Agente:** `implementer`.
- **Archivos previstos (crear/modificar):** ajustes de mensajes/detalles en `DatabaseBootstrapper.cs`, `DatabaseRecoveryService.cs`, `DatabaseSession.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/RegistroBaseDatosTests.cs`; ampliación de `EventosObligatoriosTests.cs` si aplica.
- **Contenido:** usar solo nombres relativos (`gamehub.db`, `backups\...`), marcador `%LOCALAPPDATA%\GAME HUB`, versiones y códigos numéricos; pasar todo por `RegexSecretRedactor`; no registrar cadenas de conexión ni rutas absolutas; si el registro no es escribible, comportamiento de SPEC-001 (aviso, sin bloquear).
- **Pruebas:** capturar `LogWriter` real en carpeta temporal; provocar fallos con rutas que contienen un nombre de usuario ficticio y secretos ficticios; afirmar que los eventos nuevos aparecen con el código correcto y sin ruta absoluta/usuario/secreto/contenido; `LogWriter` con carpeta no escribible mantiene `HasWriteFailure` y no lanza; todas las claves de `LogWriter.CodeText` nuevas tienen prueba.
- **Criterio de finalización:** pruebas CA-23 pasan; revisión de los formatos de detalle registrada; ningún log de base de datos contiene la ruta absoluta de la carpeta de datos real.

### T-020 — Esquema representativo de pruebas y pruebas de convenciones del modelo

- **Objetivo:** crear el esquema representativo de pruebas de plan §5.7 y validar CA-19.
- **Dependencias:** T-010, T-012.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `tests/UPlay.Infrastructure.Tests/BaseDatos/TestSupport/RepresentativeSchema.cs` (contexto, migración de prueba v2 y datos ficticios), `tests/UPlay.Infrastructure.Tests/BaseDatos/ConvencionesModeloTests.cs` (ampliar).
- **Contenido:** versión 1 vacía + versión 2 con tablas `platforms`, `games`, `genres`, `game_genres`, `external_stats`, `local_sessions`, `game_images` e índices de plan §5.7; `DatabaseConventions` aplicado al contexto de prueba.
- **Pruebas CA-19:** persistencia de UUID estables tras cambiar título/ruta/nombre; fechas UTC de ida y vuelta (incluida entrada con offset distinto); duraciones enteras en segundos con `CHECK` que rechaza negativos; FK violada falla con `Foreign Keys=True`; borrar padre con hijos falla (`Restrict`); estadísticas externas en tabla separada con `source`/`retrieved_utc`; imágenes como ruta `TEXT` sin columnas BLOB; validador rechaza cada violación de convención; inspección de `PRAGMA table_info` sin BLOB de imagen.
- **Criterio de finalización:** pruebas CA-19 pasan; el esquema representativo no se usa en producción (`GameHubDbContext` sigue vacío en v1).

### T-021 — Pruebas de apertura, creación, versión futura, daño y base ausente

- **Objetivo:** completar la evidencia automatizada de CA-01, CA-02, CA-06, CA-07 y CA-12 (apertura/creación/clasificación).
- **Dependencias:** T-006, T-011, T-015, T-023.
- **Agente:** `implementer`.
- **Archivos previstos:** `tests/UPlay.Infrastructure.Tests/BaseDatos/AperturaBaseDatosTests.cs`, `CorrupcionYFormatoTests.cs`, `RecuperacionBaseDatosTests.cs` (parte de oferta y ausencia), `tests/UPlay.Application.Tests/Arranque/StartupServiceTests.cs` (resultados), `tests/UPlay.Infrastructure.Tests/Arranque/StartupServiceIntegracionTests.cs`.
- **Pruebas:**
  - CA-01: primera apertura sin base ni copias crea `gamehub.db` v1 vacía, `application_id`, `user_version=1`, integridad; sin backups; `DatabaseOpened.CreatedNew=true`.
  - CA-02: apertura con versión actual con datos representativos (catálogo inyectable) no modifica contenido/hash; v1 vacía abre correctamente.
  - CA-06: versión futura no modifica archivos ni copias, sin archivos nuevos; `StartupDatabaseBlocked(FutureVersion, CanRetry:false)`.
  - CA-07: daño, truncado, tamaño cero, `application_id` ajeno, versión desconocida y versión anterior sin migración devuelven oferta sin crear ni sobrescribir; sin confirmación de recuperación todo queda igual.
  - CA-12: base ausente con copias válidas/no válidas/sin copias; cada acción confirmada/explicitada; archivo de creación interrumpida (simulado con archivo vacío/parcial) se clasifica como dañado y no se recrea en silencio.
- **Criterio de finalización:** las cinco filas de CA pasan con resultados de `StartupService` y del bootstrapper registrados; no queda ningún caso de CA-01/02/06/07/12 sin prueba o sin ejecutar.

### T-022 — Pruebas de migración, copia previa fallida y reintento

- **Objetivo:** completar la evidencia automatizada de CA-03, CA-04, CA-05 y CA-11.
- **Dependencias:** T-012, T-013, T-015.
- **Agente:** `implementer`.
- **Archivos previstos:** `tests/UPlay.Infrastructure.Tests/BaseDatos/MigracionBaseDatosTests.cs`, `CopiasBaseDatosTests.cs`, `RecuperacionTrasCierreTests.cs` (parte de interrupción de migración).
- **Pruebas:**
  - CA-03: v1→v2 con datos conservados; copia previa válida en `backups\`; versión 2 e historial coherentes; solo se actualiza versión si todo termina.
  - CA-04: fallo de creación de copia (inyectado y con copia parcial) no inicia migración; base intacta; copia parcial conservada y no ofrecida; resultado `BackupFailed`; `StartupOutcomeRouter`/`StartupService` no abren ventana principal (la parte de router en T-029).
  - CA-05: fallo de instrucción SQL a mitad del script y fallo antes del commit revierten todo; versión anterior completa; copia previa conservada; segundo arranque con fallo desactivado migra correctamente; interrupción por proceso con `CrashHelper` (T-024) deja versión anterior completa.
  - CA-11: validación de copias válidas, truncadas, corruptas, tamaño cero, `application_id` ajeno, versión futura y versión anterior sin migración; solo las válidas se ofrecen; la más reciente válida se propone; todas se conservan; sin válidas → creación nueva con confirmación (`CanCreateNewEmpty=true`).
- **Criterio de finalización:** las cuatro filas de CA pasan; evidencia de ejecución registrada; ninguna copia o archivo es eliminado durante las pruebas.

### T-023 — Pruebas de recuperación, preservación y no eliminación

- **Objetivo:** completar la evidencia automatizada de CA-08, CA-09, CA-10, CA-12 (recuperación) y CA-22.
- **Dependencias:** T-007, T-014, T-015.
- **Agente:** `implementer`.
- **Archivos previstos:** `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionBaseDatosTests.cs`; `tests/UPlay.Application.Tests/Textos/UiTextTests.cs` (textos de confirmación).
- **Pruebas:**
  - CA-08: confirmación contiene antigüedad, reemplazo, posible pérdida y conservación del dañado; restauración deja la base igual a la copia, `backups\damaged\...` con el archivo dañado y la copia original intacta; copia de versión anterior desencadena migración con nueva copia previa.
  - CA-09: fallo de preservación del dañado aborta sin tocar la base; fallo de staging/reemplazo mantiene la base activa sin estado parcial y permite reintentar en el siguiente arranque; copia válida y dañado conservados.
  - CA-10: dañada sin copia válida; sin llamada del usuario no se crea nada; con confirmación y fallo de preservación se aborta; con confirmación correcta se preserva el dañado y se crea v1; todas las copias previas y dañadas siguen existiendo.
  - CA-12 (parte recuperación): base ausente con copias válidas restaura la más reciente o crea nueva con confirmación; con copias no válidas avisa y conserva todas; confirmación explícita en cada creación.
  - CA-22: comprobar que no existe eliminación automática de bases/copias/dañados en los flujos; revisar que las pruebas de restauración/creación conserven la evidencia.
- **Criterio de finalización:** las cinco filas/partes de CA pasan y la matriz de archivos conservados se registra en el informe.

### T-024 — Proceso auxiliar `UPlay.CrashHelper` y pruebas de terminación forzada

- **Objetivo:** cubrir CA-14 y las interrupciones de creación/migración con un proceso real terminado de forma forzada.
- **Dependencias:** T-015, T-022, T-023.
- **Agente:** `implementer`.
- **Archivos previstos:** crear `tests/UPlay.CrashHelper/UPlay.CrashHelper.csproj` y `Program.cs`; modificar `UPlay.sln`; crear/modificar `tests/UPlay.Infrastructure.Tests/BaseDatos/RecuperacionTrasCierreTests.cs` (prueba que lo lanza); referencia/compilación coordinada en el proyecto de pruebas (sin convertirlo en proyecto de pruebas).
- **Contenido:** el auxiliar abre una base en carpeta temporal indicada por argumento, ejecuta un modo (`commit-then-open-transaction`, `create-baseline-interrupted`, `migration-interrupted`), escribe un archivo/evento de «listo» y espera; el test lo termina con `Process.Kill()`; al reabrir se verifica integridad, filas confirmadas presentes y no confirmadas ausentes, versión anterior completa si aplica y que el archivo parcial no se borra.
- **Pruebas:** CA-14 (terminación forzada durante escritura confirmada + no confirmada), interrupción durante creación inicial (CA-12) e interrupción durante migración (CA-05); el proceso auxiliar no usa red ni datos reales.
- **Criterio de finalización:** pruebas de proceso pasan de forma repetible (al menos 3 ejecuciones registradas); `CrashHelper` compila y no se distribuye con la aplicación.

### T-025 — Capacidad con 5.000 juegos y arnés de medición de consultas

- **Objetivo:** cubrir CA-25 y preparar el arnés reproducible de CA-26.
- **Dependencias:** T-020, T-021, T-022.
- **Agente:** `implementer`.
- **Archivos previstos:** crear `tests/UPlay.Infrastructure.Tests/BaseDatos/CapacidadBaseDatosTests.cs`, `RendimientoBaseDatosTests.cs`, `TestSupport/Seed5000.cs` (datos ficticios deterministas).
- **Contenido:** generar 5.000 juegos con plataformas, géneros, estadísticas externas, imágenes referenciadas y sesiones; abrir la base con el catálogo de prueba como versión actual y operar (contar, consultar, escribir, cerrar y reabrir); definir consultas representativas de plan §8 (prefijo con `COLLATE NOCASE`, subcadena, filtro plataforma+instalado, join por género, orden por última sesión con límite, recuento por plataforma, filtro combinado con orden y paginación) con 5 calentamientos y 30 repeticiones, midiendo mediana/p95/máximo y número de filas.
- **Pruebas:** CA-25 pasa (apertura y operación con 5.000 juegos); la prueba funcional de CA-26 verifica resultados correctos de cada consulta; el arnés imprime/registra los tiempos y el entorno para la ejecución manual de T-026 (puede invocarse por filtro de prueba). No se declara CA-26 superada en entorno de desarrollo.
- **Criterio de finalización:** CA-25 pasa; el arnés produce salida reproducible de tiempos y resultados; el informe indica el comando exacto para ejecutarlo en el equipo de referencia.

### T-026 — Medición manual de rendimiento CA-26 en equipo de referencia

- **Objetivo:** medir y registrar CA-26/RNF-02 en el equipo de referencia de SPEC-001 RNF-01.
- **Dependencias:** T-025; disponibilidad del equipo de referencia.
- **Agente:** `tester`.
- **Archivos previstos:** crear `docs/specs/002-base-de-datos/medicion-rendimiento.md`; sin cambios de código salvo registrar en el informe el comando/build.
- **Pruebas/manual:** ejecutar el arnés de T-025 en el equipo de referencia (CPU ≥ 4 núcleos, 8 GB RAM, SSD, Windows 11 soportado), registrar fecha, especificaciones, build/commit, versión de SQLite, 5 calentamientos, 30 repeticiones por consulta, mediana/p95/máximo y resultado frente a 300 ms para cada consulta y para el peor caso.
- **Criterio de finalización:** `medicion-rendimiento.md` existe con datos completos; todas las consultas < 300 ms → CA-26 registrada como cumplida; si alguna supera 300 ms, se registra el fallo y no se declara cumplida (se informa al agente principal para decisión, sin cambiar el umbral).

### T-027 — Pruebas de solo lectura, permisos heredados y ausencia de red

- **Objetivo:** cubrir CA-18, CA-29 y la parte automatizada de CA-28.
- **Dependencias:** T-015, T-016, T-020.
- **Agente:** `implementer`.
- **Archivos previstos:** crear `tests/UPlay.Infrastructure.Tests/BaseDatos/SoloLecturaBaseDatosTests.cs`, `PermisosBaseDatosTests.cs`; modificar `tests/UPlay.Infrastructure.Tests/Arquitectura/SinRedTests.cs`; ampliar `tests/UPlay.Application.Tests`/archivos de arquitectura para los nuevos espacios de nombres.
- **Pruebas:**
  - CA-18: carpeta no escribible con base legible actual → abre en solo lectura, devuelve datos y no modifica ni crea archivos (instantánea antes/después, incluidos `backups\` y logs); carpeta no escribible sin base legible → no crea `gamehub.db` y mantiene solo lectura de SPEC-001; versión anterior en solo lectura → bloqueo `WritableRequiredForMigration` sin tocar el archivo.
  - CA-29: ACL heredadas de base, copias previas, archivo dañado y staging comparadas con las de la carpeta (patrón de `PermisosTests` de SPEC-001); revisión de código sin APIs de ACL/elevación.
  - CA-28 (automatizada): `SinRedTests` comprueba ausencia de `System.Net.*`/`System.Net.Http` en Application/Infrastructure y en los espacios de nombres nuevos; sin referencias a red en `CrashHelper`.
- **Criterio de finalización:** pruebas pasan en el entorno permitido; si el entorno no permite modificar ACL, se registra la limitación y se usa la inyección de permisos para CA-17/CA-18 sin declarar CA-29 superada sin evidencia.

### T-028 — Bóveda de credenciales DPAPI + Windows Credential Manager

- **Objetivo:** implementar `ICredentialVault` según plan §4.5 y §7.
- **Dependencias:** T-005.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.Infrastructure/Credenciales/WindowsCredentialVault.cs`, `NativeCredentialMethods.cs`; `tests/UPlay.Infrastructure.Tests/BaseDatos/CredencialesTests.cs`; adaptador nativo falso en `tests/UPlay.Infrastructure.Tests/BaseDatos/TestSupport/FakeCredentialNativeApi.cs`.
- **Contenido:** validación de clave; cifrado del secreto con `ProtectedData.Protect(..., DataProtectionScope.CurrentUser)`; escritura/lectura/borrado con `CredWriteW`/`CredReadW`/`CredDeleteW`, `CRED_TYPE_GENERIC`, destino `GAME HUB/credential/{key}`, `CRED_PERSIST_LOCAL_MACHINE`; límites de tamaño y nombres; liberación con `CredFree`; limpieza de buffers; traducción a resultados sin secreto; lectura inexistente/ilegible/descifrado fallido → `NotConfigured`/`Unreadable` sin texto plano; operaciones fuera del hilo de interfaz (`Task.Run` o asíncronas).
- **Pruebas:**
  - CA-20: guardar/leer/eliminar secreto ficticio con adaptador nativo falso y DPAPI real; el secreto no está en BD/copias/logs/config/diagnósticos (escaneo de bytes/texto con un secreto marcador único); errores sin secreto; revisión de código sin escritura de secretos en BD.
  - CA-21: destino inexistente, blob corrupto, blob que no descifra con DPAPI → `NotConfigured`/`Unreadable` con `Secret=null`; clave inválida y secreto demasiado grande; nunca texto plano de respaldo ni excepción con el secreto.
  - Comprobación manual opcional documentada con prefijo `GAME HUB/credential/test-...` y limpieza; no se usan claves reales.
- **Criterio de finalización:** pruebas CA-20/CA-21 pasan; no se usa Credential Manager real en la suite automática; la revisión confirma ausencia de secretos en logs/archivos.

### T-029 — Router de resultados de arranque en `UPlay.App`

- **Objetivo:** decidir de forma pura y testeable qué ventana/diálogo/acciones corresponden a cada `StartupOutcome` (plan §4.3).
- **Dependencias:** T-006, T-007.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.App/Arranque/StartupOutcomeRouter.cs`, `tests/UPlay.App.Tests/Arranque/StartupOutcomeRouterTests.cs`.
- **Contenido:** sin dependencias de WinUI en la lógica; mapear `StartupReady`, `StartupReadOnly` (con/sin base), `StartupDatabaseNeedsRecovery`, `StartupDatabaseBlocked` (cada `DatabaseProblem` con `CanRetry` y si ofrece recuperación), `StartupNeedsUserDecision`, `StartupSecondInstance` a: abrir `StartupWindow`/`MainWindow`, tipo de diálogo, botones y claves de `UiText`; resultados bloqueantes nunca abren `MainWindow`; `FutureVersion` solo «Cerrar»; `BackupFailed`/`MigrationFailed`/`Locked`/`AccessDenied`/`DiskFullOrIoError` → «Reintentar»/«Cerrar».
- **Pruebas:** matriz completa de resultados; ningún caso bloqueante/de recuperación/duda abre `MainWindow`; acciones coinciden con plan §4.3; textos desde `UiText` sin literales visibles.
- **Criterio de finalización:** pruebas del router pasan y cubren todos los resultados; el host (T-031) lo consume sin duplicar decisiones.

### T-030 — Ventana de carga `StartupWindow` y `StartupViewModel`

- **Objetivo:** sustituir la ventana principal durante la preparación inicial por una ventana mínima de carga con textos y estado de carga.
- **Dependencias:** T-007, T-029.
- **Agente:** `implementer`.
- **Archivos previstos (crear):** `src/UPlay.App/StartupWindow.xaml`, `StartupWindow.xaml.cs`, `src/UPlay.App/ViewModels/StartupViewModel.cs`, `tests/UPlay.App.Tests/Arranque/StartupViewModelTests.cs`; modificar `UPlay.App.csproj` si necesita incluir páginas XAML y `EscaneoTextosTests.cs` en T-033.
- **Contenido:** ventana con `ProgressRing` activo y texto de carga desde `UiText`; sin navegación ni datos; título de aplicación; `IsLoading` inicial true; aviso de carga lenta reutilizando patrón de SPEC-001; soporte de `XamlRoot` para diálogos; texto actualizable por fase (preparando/abriendo/migrando/restaurando); `StartupViewModel` sin WinUI para pruebas unitarias.
- **Pruebas:** estado inicial de carga, textos en español desde `UiText`, cambio de fase y aviso de carga lenta; verificación de que la ventana no contiene enlaces a `MainWindow` ni muestra datos.
- **Criterio de finalización:** proyecto compila con el XAML nuevo; pruebas de ViewModel pasan; escaneo de textos en T-033 sin literales visibles.

### T-031 — Integración del arranque de base de datos en `App.xaml.cs` y `AppServices`

- **Objetivo:** conectar la infraestructura de base de datos y credenciales con el host WinUI manteniendo `StartupWindow` hasta que la base está lista y creando `MainWindow` solo cuando procede.
- **Dependencias:** T-015, T-018, T-028, T-029, T-030.
- **Agente:** `implementer`.
- **Archivos previstos (modificar):** `src/UPlay.App/App.xaml.cs`, `src/UPlay.App/Hosting/AppServices.cs`; pruebas en `tests/UPlay.App.Tests/Arranque/` y `tests/UPlay.Infrastructure.Tests/Arranque/StartupServiceIntegracionTests.cs` (si hace falta); `src/UPlay.App/MainWindow.xaml.cs` solo si se requiere separar ventana de arranque de la principal.
- **Contenido:**
  - `AppServices.CreateDefault`: componer carpeta de datos, fábrica SQLite, contexto EF, catálogo v1, clasificador, migrador, copias, recuperación, bootstrapper, sesión, `WindowsCredentialVault` y `StartupService` con el nuevo puerto; exponer `IDatabaseSession?`/`ICredentialVault`/`IDatabaseRecoveryService` para el host y liberar la sesión al cerrar.
  - `App.LaunchAsync`: crear y activar `StartupWindow` (no `MainWindow`) antes de ejecutar el arranque; mostrar carga en `StartupWindow`; conservar la instancia única y la lógica de activación redirigida; los diálogos existentes de SPEC-001 y los nuevos de recuperación/bloqueo se muestran sobre `StartupWindow` con el mismo `_dialogGate`.
  - Con `StartupReady` o `StartupReadOnly` con sesión: crear, adjuntar ajustes y activar `MainWindow`; cerrar `StartupWindow` sin terminar la aplicación; mostrar avisos de configuración/solo lectura/log de SPEC-001.
  - `StartupDatabaseNeedsRecovery`: construir confirmación con `UiText` (antigüedad, reemplazo, posible pérdida, conservación del dañado) y acciones según `Offer`; al confirmar, ejecutar `IDatabaseRecoveryService.RecoverAsync` fuera del hilo de interfaz (mostrar carga) y repetir el intento de arranque; si falla, mostrar aviso con Reintentar/Cerrar sin tocar nada más.
  - `StartupDatabaseBlocked`: aplicar el router (T-029): versión futura solo Cerrar; fallos recuperables Reintentar/Cerrar; nunca crear `MainWindow`; al cerrar con `StartupWindow` sin `MainWindow`, finalizar la aplicación correctamente.
  - Integridad en ejecución: suscribir `IntegrityFailureDetected` de la sesión y pasar al flujo de aviso/recuperación de T-032.
  - No romper los flujos de SPEC-001: primer arranque, solo lectura, segunda instancia, `APP_START`/`APP_STOP`, cierre controlado.
- **Pruebas:** compilación y pruebas existentes de App; pruebas unitarias del router y ViewModels; prueba de que los servicios se liberan al cerrar; verificación manual de humo en T-035 (apertura, bloqueo simulado con archivo bloqueado, versión futura en carpeta temporal, recuperación con copia si es viable sin datos reales). No se usan datos reales del usuario para pruebas destructivas.
- **Criterio de finalización:** build y pruebas de la solución en verde; `MainWindow` no se instancia en resultados bloqueantes/de recuperación según el router; el flujo de recuperación reintenta el arranque; sesión y servicios se liberan sin borrar archivos.

### T-032 — Avisos de solo lectura/integridad y estados de carga de secciones

- **Objetivo:** mostrar los avisos de base de datos en la ventana principal y preparar los estados de carga de secciones posteriores a la apertura.
- **Dependencias:** T-031.
- **Agente:** `implementer`.
- **Archivos previstos (modificar):** `src/UPlay.App/ViewModels/MainWindowViewModel.cs`, `src/UPlay.App/MainWindow.xaml`, `src/UPlay.App/App.xaml.cs`; pruebas en `tests/UPlay.App.Tests/` (ampliar `StartupViewModelTests`/nuevas `MainWindowViewModelTests`).
- **Contenido:** nuevas propiedades de aviso (solo lectura de base de datos, fallo de integridad) con textos `UiText`; `MainWindow.xaml` muestra `InfoBar` correspondiente; en fallo de integridad, aviso comprensible con recuperación de RF-08 y bloqueo de acciones de escritura; estados de carga de sección reutilizables (`IsSectionLoading`/texto) sin bloquear el hilo de interfaz; las operaciones posteriores se ejecutan en segundo plano y las secciones implicadas muestran su carga.
- **Pruebas:** pruebas de `MainWindowViewModel` para avisos y estado de carga; prueba de que el aviso de integridad no borra archivos y ofrece recuperación; escaneo de textos en T-033; verificación visual manual en T-035.
- **Criterio de finalización:** pruebas de ViewModel pasan; el host muestra avisos desde `UiText`; no hay lógica de EF Core en `UPlay.App`.

### T-033 — Pruebas de textos y escaneo XAML

- **Objetivo:** cubrir CA-30 (parte automatizada) y asegurar que todo texto visible nuevo sale de `UiText`.
- **Dependencias:** T-030, T-031, T-032.
- **Agente:** `implementer` (la revisión manual de español se realiza en T-035 por `tester`).
- **Archivos previstos (modificar):** `tests/UPlay.Application.Tests/Textos/UiTextTests.cs`, `tests/UPlay.App.Tests/Textos/EscaneoTextosTests.cs`; nuevos textos en `UiText.cs` si faltan.
- **Pruebas:** todas las claves del grupo `BaseDatos` existen, no están vacías, están en español y no contienen nombres de tipos de excepción ni rutas de ejemplo; `EscaneoTextosTests` incluye `StartupWindow.xaml` y los diálogos nuevos sin literales visibles fuera de `UiText` (salvo literales técnicos justificados); prueba de formateo de antigüedad y de los textos de confirmación de recuperación; revisión manual de todos los avisos en T-035.
- **Criterio de finalización:** pruebas de textos y escaneo pasan; escaneo sin excepciones nuevas no documentadas; lista de claves de `BaseDatos` registrada en el informe.

### T-034 — Revisión de código, seguridad y privacidad

- **Objetivo:** revisar el código nuevo frente a la spec, el plan y la constitución antes del cierre.
- **Dependencias:** T-019, T-024, T-027, T-028, T-033.
- **Agente:** `code-reviewer` (solo lectura); las correcciones que derive se aplican por `implementer` y se vuelven a verificar antes de T-036.
- **Archivos previstos (leer):** todos los archivos nuevos/modificados de `src/UPlay.Application/BaseDatos`, `Credenciales`, `Arranque`, `UPlay.Infrastructure/BaseDatos`, `Credenciales`, `Registro`, `src/UPlay.App/StartupWindow.*`, `Arranque/`, `App.xaml.cs`, `Hosting/AppServices.cs`, pruebas y `Directory.Packages.props`; `plan.md`, `spec.md`, `docs/constitution.md`.
- **Comprobaciones obligatorias (CA-20, CA-22, CA-29, CA-30 y seguridad):**
  - Ningún secreto en base de datos, copias, configuración, logs, diagnósticos ni mensajes; sin texto plano de respaldo; bóveda solo DPAPI + Credential Manager.
  - Ninguna eliminación automática de bases, copias, dañados ni staging; restauración/creación preserva primero el dañado y aborta si no puede.
  - Sin modificación de ACL, sin elevación de privilegios, sin rutas fuera de la carpeta de datos, sin nombres de cuenta en logs, sin red.
  - Sin nombres técnicos de excepciones en textos visibles; todo texto visible en `UiText`; sin literales de secretos reales ni datos personales en pruebas.
  - Reglas de dependencia: Application sin EF Core/SQLite/ProtectedData; Infrastructure sin App; host sin SQLite/EF Core directo fuera de composición.
  - Sin `File.Delete` sobre datos del usuario; revisión de `File.Replace`/`File.Move` y manejadores de conexión.
- **Criterio de finalización:** informe del `code-reviewer` sin hallazgos bloqueantes (o con hallazgos corregidos y verificados); lista de comprobaciones de seguridad firmada en el informe de cierre.

### T-035 — Verificaciones manuales en host y equipo de referencia (CA-27, CA-28, CA-30)

- **Objetivo:** completar y registrar las verificaciones manuales que no se pueden declarar en entorno de desarrollo.
- **Dependencias:** T-031, T-032, T-033; equipo de referencia disponible; coordinación con el usuario si se usa el perfil real (usar preferentemente una cuenta de Windows de prueba desechable).
- **Agente:** `tester`.
- **Archivos previstos:** crear `docs/specs/002-base-de-datos/verificacion-manual.md` (fecha, equipo de referencia, cuenta/perfil usado, build, pasos, resultado); sin cambios de código.
- **Comprobaciones:**
  - **CA-27:** en el equipo de referencia, observar `StartupWindow` con indicador y texto antes de abrir `MainWindow` en primera apertura, apertura normal, migración (base de prueba v1→v2 con catálogo de prueba o prueba de integración con ventana) y recuperación; medir el hueco máximo del hilo de interfaz (< 100 ms) durante apertura/migración y durante operaciones de base de datos en segundo plano con el arnés de 5.000 juegos; registrar metodología y limitaciones si alguna operación no puede probarse desde el host de producción v1.
  - **CA-28:** con los adaptadores de red desactivados (o modo avión), ejecutar creación, apertura, migración de prueba y consulta con normalidad; registrar resultado.
  - **CA-30:** revisar visualmente todos los avisos y diálogos nuevos en español, sin nombres técnicos ni rutas absolutas; comprobar textos de confirmación de recuperación y de credencial no configurada.
  - **Humo del host:** apertura normal con base v1, solo lectura con carpeta no escribible (si el entorno lo permite), versión futura simulada en carpeta temporal/cuenta de prueba, bloqueo de archivo con aviso Reintentar/Cerrar, recuperación con copia y cierre limpio; no borrar ni mover datos del usuario real.
  - Registrar cualquier fallo sin declarar CA superada; si no hay equipo de referencia o no se puede ejecutar una comprobación, dejarla pendiente y no marcar la spec como Verificada.
- **Criterio de finalización:** `verificacion-manual.md` contiene evidencia de CA-27, CA-28 y CA-30 y del humo del host; los resultados son concluyentes o se informa el motivo por el que quedan pendientes.

### T-036 — Ejecución final de la suite completa y verificación de criterios

- **Objetivo:** ejecutar toda la suite, verificar la matriz CA-01..CA-30 y los criterios de verificación de `plan.md` §11.
- **Dependencias:** T-017, T-019, T-021, T-022, T-023, T-024, T-025, T-026, T-027, T-028, T-031, T-032, T-034, T-035.
- **Agente:** `tester` (con apoyo de `implementer` si aparece un fallo dentro del alcance del plan).
- **Archivos previstos:** crear/actualizar informe de pruebas de cierre en `docs/specs/002-base-de-datos/verificacion-manual.md` (sección de resultados finales) o `docs/specs/002-base-de-datos/context.md` según indique el flujo; no modificar código salvo correcciones dentro del alcance aprobado.
- **Pruebas:** `dotnet build UPlay.sln` con 0 errores/advertencias; ejecutar secuencialmente `dotnet test --project tests/UPlay.Application.Tests`, `tests/UPlay.Infrastructure.Tests` y `tests/UPlay.App.Tests` (nunca dos procesos a la vez); registrar totales, fallos, omitidas y duración; comprobar que las pruebas manuales de T-026 y T-035 están registradas; revisar una a una las filas CA-01..CA-30 y los 8 criterios de plan §11.
- **Criterio de finalización:** informe con todas las pruebas ejecutadas y en verde, CA-01..CA-30 con evidencia (o pendiente justificado y spec no declarada Verificada), y verificación de criterios §11 completada. El cambio de estado de la spec no lo realiza el tester sin indicación del usuario.

### T-037 — Actualización de documentación, `MEMORY.md`, notas de cierre y estado

- **Objetivo:** cerrar la documentación de la spec y del repositorio tras la verificación.
- **Dependencias:** T-036.
- **Agente:** `documenter`.
- **Archivos previstos (modificar):** `docs/specs/002-base-de-datos/tasks.md` (notas de cierre y estado de tareas), `docs/specs/002-base-de-datos/context.md`, `docs/agent-context/project-map.md` (módulos y archivos nuevos), `MEMORY.md` (decisiones duraderas y registro fechado, incluida la limitación de cifrado PQ-03 para la futura documentación de privacidad), `docs/specs/README.md` si corresponde; no modificar `spec.md` sin indicación del usuario, ni archivos protegidos.
- **Contenido:** resumen de tareas completadas, pruebas totales por proyecto, enlaces a `medicion-rendimiento.md` y `verificacion-manual.md`, decisiones confirmadas (P-005 si el usuario la aprobó; P-006/Q-03/Q-04 pendientes si no), riesgos residuales y siguiente estado propuesto; comprobar enlaces y coherencia con `plan.md` §11.
- **Pruebas:** revisión documental contra `plan.md` y `tasks.md`; sin cambios de código.
- **Criterio de finalización:** documentación actualizada sin contradecir la spec ni el plan; `MEMORY.md` con registro fechado; estado de la spec propuesto al usuario para su decisión (no aprobado por el agente).