# Contexto — SPEC-002: Base de datos

| Campo | Valor |
|---|---|
| Especificación | SPEC-002 (`spec.md`) |
| Nivel de trabajo | C |
| Plan técnico | `plan.md` (aprobado el 2026-12-31) |
| Tareas | `tasks.md` (T-001 es la tarea que crea este documento) |
| Fecha de este documento | 2026-12-31 |
| Redactado por | `documenter` |

> Documento de contexto obligatorio de nivel C (`docs/workflow.md`, sección 2). Resume el contexto operativo de la spec y enlaza a `spec.md`, `plan.md`, `tasks.md` y a las fuentes; no los sustituye ni los resume íntegros. No aprueba nada ni cambia requisitos, decisiones ni estados. Los datos personales reales, rutas de usuario reales y credenciales se sustituyen por marcadores como `%LOCALAPPDATA%\GAME HUB`.

Referencias de proceso: [docs/workflow.md](../../workflow.md), [docs/decisions/README.md](../../decisions/README.md), [docs/constitution.md](../../constitution.md), [docs/architecture.md](../../architecture.md).

---

## 1. Resumen de la spec y del plan aprobados

- **Spec aprobada** por el usuario el **2026-12-30** (incluye la confirmación explícita de PQ-03: el MVP no cifra el archivo completo de la base de datos) y **revisión Q-03 aprobada el 2026-12-31** (con carpeta no escribible y una base de versión anterior que requiere migración, no se abre en solo lectura; se avisa y se ofrecen reintentar o cerrar). Ver [spec.md](spec.md) (§14 y §15).
- **Plan técnico aprobado** por el usuario el **2026-12-31** («todo aprobado, inicia»), incluida la confirmación de **P-005** (EF Core 10.0.16), **Q-03 opción A** y **Q-04** (equipo de referencia disponible). Ver [plan.md](plan.md) (cabecera y §12).
- **Tareas:** `tasks.md` define T-001 a T-037; la implementación está en curso desde el 2026-12-31 y este documento cubre T-001. Ver [tasks.md](tasks.md).

Qué entrega SPEC-002 (`spec.md` §1-§2; `plan.md` §1):

- Una única base de datos local SQLite por usuario de Windows dentro de la carpeta de datos de SPEC-001 (`%LOCALAPPDATA%\GAME HUB`), con archivo `gamehub.db`.
- Creación, apertura, control de versión de esquema, migraciones atómicas con copia previa, recuperación ante corrupción/versión futura/base ausente, espera máxima de 5 s ante bloqueo, solo lectura cuando la carpeta no es escribible y reglas comunes verificables del modelo de datos (UUID estables, UTC, duraciones en segundos enteros, integridad referencial, procedencia de estadísticas externas e imágenes como archivos de caché).
- Custodia de credenciales solo mediante Windows Credential Manager/DPAPI (nunca en la base de datos, copias, registro o diagnósticos).
- Registro técnico sanitizado de los fallos de base de datos y pruebas de capacidad y rendimiento con 5.000 juegos.

Enfoque técnico del plan (`plan.md` §1-§5):

- Contratos en `UPlay.Application` (`BaseDatos/`, `Credenciales/`) sin EF Core, SQLite, WinUI ni `ProtectedData`.
- Implementación en `UPlay.Infrastructure` (`BaseDatos/`, `Credenciales/`): clasificador de apertura, línea base v1 vacía, migrador atómico con `IMigrator.GenerateScript(..., MigrationsSqlGenerationOptions.NoTransactions)` en una transacción SQLite propia, copias previas verificadas con `BackupDatabase`, recuperación con preservación del archivo dañado, sesión con escritura exclusiva y guardia de integridad, bóveda DPAPI + Credential Manager.
- Host (`UPlay.App`): ventana de carga mínima `StartupWindow` y router puro `StartupOutcomeRouter`; la `MainWindow` solo se crea cuando la base está lista o en el modo de solo lectura de SPEC-001 con base legible.
- Producción v1: línea base vacía con `PRAGMA application_id = 0x47485542` (`GHUB`) y `PRAGMA user_version = 1`; el esquema de cada módulo llega en su propia especificación.

Exclusiones relevantes (`spec.md` §3): esquema de negocio de cada módulo, cifrado completo del archivo (PQ-03), copias de partidas guardadas (SPEC-013), copias de configuración dañada (SPEC-001), contraseñas de tiendas, sincronización/nube/telemetría, exportación de diagnósticos, eliminación automática de datos/copias/bases dañadas y la interfaz detallada de cada módulo consumidor.

---

## 2. Decisiones confirmadas que afectan a SPEC-002

### 2.1 Decisiones de diseño aprobadas con la especificación (2026-12-30)

Todas están en `spec.md` §14 y en `docs/decisions/README.md` (etiqueta Confirmada).

| ID | Decisión | Opción adoptada |
|---|---|---|
| D-01 | Ubicación y número de bases de datos | Una base de datos local por usuario de Windows dentro de la carpeta de datos de SPEC-001 |
| D-02 | Copias previas a migraciones | Automáticas, en subcarpeta de la carpeta de datos; nunca se eliminan ni sobrescriben automáticamente |
| D-03 | Corrupción y versión futura | Preservar archivos, no modificar ni recrear en silencio y bloquear la apertura normal |
| D-04 | Restauración desde copia | Solo con confirmación explícita e informada; antes se guarda el archivo dañado como copia identificable; restauración atómica o recuperable |
| D-05 | Base ausente o dañada sin copia válida | Ofrecer restaurar o crear base nueva con confirmación explícita; nunca crear una base vacía en silencio |
| D-06 | Espera ante bloqueo | Máximo 5 segundos; después aviso comprensible sin forzar la escritura |
| D-07 | Fallo de migración o de creación de copia previa | Si falla la copia: no iniciar la migración, base intacta y reintentar/cerrar. Si falla la migración: conservar estado anterior y copia previa y reintentar/cerrar |
| D-08 | Fallo de integridad en ejecución | Detener escrituras, conservar archivos y ofrecer la recuperación de RF-08 |
| D-09 (Q-03, 2026-12-31) | Carpeta no escribible con base de versión anterior que requiere migración | No abrir en solo lectura; avisar de que hace falta escritura para migrar y ofrecer reintentar o cerrar sin abrir la ventana principal |

### 2.2 Decisiones y confirmaciones posteriores

| ID | Decisión | Fecha / origen | Efecto |
|---|---|---|---|
| PQ-03 (P-016) | **No cifrar el archivo completo de la base de datos en el MVP**; protección por permisos del perfil de usuario de Windows y Windows Credential Manager/DPAPI solo para secretos | Confirmada explícitamente el 2026-12-30 (`spec.md` §11; `docs/decisions/README.md` P-016) | Determina §3, §11 y el plan técnico; la limitación debe quedar visible en la documentación de privacidad cuando exista |
| P-005 (PQ-01) | **EF Core 10.0.16**, `Microsoft.Data.Sqlite` 10.0.16, `System.Security.Cryptography.ProtectedData` 10.0.16 y `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 (transitiva fijada) | Confirmada el 2026-12-31 con la aprobación del plan (`plan.md` §6 y §12; `docs/decisions/README.md` P-005) | Versiones fijadas en `Directory.Packages.props`; sin `Microsoft.EntityFrameworkCore.Design` ni `dotnet-ef`; sin proveedores SQLite alternativos |
| Q-03 (D-09) | **Opción A:** con carpeta no escribible y base de versión anterior que requiere migración, no abrirla en solo lectura; aviso con reintentar/cerrar y sin abrir la ventana principal | Confirmada el 2026-12-31 (`spec.md` RF-01/CA-18/D-09; `docs/decisions/README.md` P-017) | Implementado en el clasificador y el router; RF-01 y CA-18 revisados |
| Q-04 | **Equipo de referencia disponible** para las mediciones manuales de CA-26 y CA-27 y las comprobaciones manuales de CA-28 y CA-30 | Confirmada el 2026-12-31 (`plan.md` §12; `docs/decisions/README.md` P-018) | Desbloquea las verificaciones manuales; los resultados deben registrarse antes de declarar la spec Verificada |
| P-006 (PQ-02) | **Límite superior de biblioteca: pendiente**; el mínimo confirmado de 5.000 juegos está cubierto por CA-25/CA-26 | Abierta; no bloquea ninguna tarea (`spec.md` RNF-01 y §14; `plan.md` §12) | No se fija límite superior no aprobado; diseño y pruebas al mínimo confirmado |

Decisiones globales aplicables (`docs/decisions/README.md`): D-002 (SQLite con EF Core), D-004 (local-first, sin telemetría), D-005 (sin elusión de DRM), D-012 (interfaz en español; código e identificadores en inglés).

---

## 3. Estado de partida de SPEC-001

Fuente de detalle: [context.md de SPEC-001](../001-fundacion-arquitectonica/context.md) y `docs/specs/001-fundacion-arquitectonica/tasks.md`.

- **Build y pruebas (2026-12-30, tras correcciones de auditoría):** `dotnet build UPlay.sln` con 0 errores y 0 advertencias; **241 pruebas en verde**: 54 en `UPlay.Application.Tests`, 132 en `UPlay.Infrastructure.Tests` y 55 en `UPlay.App.Tests`.
- **Pendiente de SPEC-001:** T-022/C-06 (verificación manual y mediciones) y las Mh de interfaz de T-019, T-020 y T-021; depende de PQ-07, PQ-08 y PQ-09.
- **Host:** aplicación desempaquetada; carpeta de datos `%LOCALAPPDATA%\GAME HUB` con `config.json`, `logs\` y `tmp\`; constancia en `HKCU\Software\GAME HUB`; sin redirección (H-01, H-03, H-04 verificadas; H-02 fuera de alcance por PQ-01). Ver `context.md` de SPEC-001 §6.1.
- **No regresión:** las 241 pruebas existentes deben seguir en verde; los constructores posicionales de `StartupOutcome` y los resultados `StartupNeedsUserDecision` y `StartupSecondInstance` se conservan (`plan.md` §4.1, §4.3 y §9).

Archivos y contratos existentes que SPEC-002 amplía (sin romperlos; ver `plan.md` §3 y §4.3):

| Existente | Uso en SPEC-002 |
|---|---|
| `src/UPlay.Application/Arranque/StartupService.cs` | Invoca `IDatabaseBootstrapper.PrepareAsync` tras el estado de carpeta y antes de constancia/configuración; registra eventos de base de datos; no registra `APP_START` en bloqueos ni recuperación |
| `src/UPlay.Application/Arranque/StartupOutcome.cs` | Añade `StartupDatabaseNeedsRecovery`, `StartupDatabaseBlocked` y propiedades `init` opcionales de sesión en `StartupReady`/`StartupReadOnly` |
| `src/UPlay.Application/Textos/UiText.cs` | Nuevo grupo `BaseDatos` (carga, errores, acciones, confirmaciones, avisos), alta en `All`/`CreateEntries` |
| `src/UPlay.Application/Puertos/IAppLog.cs` y `src/UPlay.Application/Eventos/AppEventCode.cs` | Nuevos códigos `Database*`/`Credential*` (`plan.md` §4.6) y mapeo explícito en `LogWriter.CodeText` |
| `src/UPlay.Infrastructure/Registro/LogWriter.cs` | Mapeo de códigos nuevos y sanitización de detalles (solo nombres relativos, marcadores de ruta) |
| `src/UPlay.App/App.xaml.cs` | Crea `StartupWindow` al inicio; crea `MainWindow` solo si procede; diálogos de recuperación/bloqueo; suscripción a fallo de integridad |
| `src/UPlay.App/Hosting/AppServices.cs` | Compone contexto EF, fábrica SQLite, clasificador, migrador, copias, recuperación, sesión, bóveda y `StartupService` ampliado; libera la sesión al cerrar |
| `src/UPlay.App/ViewModels/MainWindowViewModel.cs`, `MainWindow.xaml`, `UPlay.App.csproj` | Avisos de solo lectura/integridad y estados de carga de secciones; inclusión de `StartupWindow` |
| `Directory.Packages.props`, `src/UPlay.Infrastructure/UPlay.Infrastructure.csproj`, `UPlay.sln` | Versiones fijadas y referencias aprobadas; inclusión de `tests/UPlay.CrashHelper/UPlay.CrashHelper.csproj` |
| Carpeta de datos `%LOCALAPPDATA%\GAME HUB` | Contiene `config.json`, `logs\`, `tmp\`; SPEC-002 añade `gamehub.db`, `backups\` y `backups\damaged\` (estas dos solo se crean cuando hay que escribir; nunca en arranque de solo lectura) |

---

## 4. Puertos, archivos, arquitectura y secuencia previstos

El detalle está en `plan.md`: arquitectura en §2, archivos en §3, contratos en §4, modelo de datos y archivos en §5, pruebas en §8 y orden de implementación en §10. No se duplica aquí.

### 4.1 Capas y reglas de dependencia (`plan.md` §2; `docs/architecture.md`)

| Capa / proyecto | Responsabilidad en SPEC-002 |
|---|---|
| `UPlay.Application` | Contratos `BaseDatos/` y `Credenciales/`, orquestación del arranque (`StartupService`), resultados de arranque y textos. **Sin** EF Core, SQLite, WinUI ni `ProtectedData` |
| `UPlay.Infrastructure` | EF Core 10, SQLite, clasificador, flujos de apertura/migración/recuperación, copias, convenciones del modelo, sesión e integridad, bóveda de credenciales, códigos en `LogWriter`. Referencia `UPlay.Application`; **no** referencia `UPlay.App` |
| `UPlay.App` | Host WinUI: `StartupWindow`, `StartupOutcomeRouter`, diálogos, avisos y estados de carga; composición en `AppServices`; sin lógica de EF Core fuera de la composición |
| Pruebas | `UPlay.Application.Tests` (arranque con dobles y textos), `UPlay.Infrastructure.Tests` (SQLite real en carpetas temporales, fallos inyectados, concurrencia, capacidad, rendimiento, permisos, credenciales), `UPlay.App.Tests` (ViewModels, router, textos) y `tests/UPlay.CrashHelper` (proceso auxiliar para CA-14) |

### 4.2 Puertos y contratos principales (`plan.md` §4.2-§4.6)

- `UPlay.Application.BaseDatos`: `IDatabaseBootstrapper` (`PrepareAsync(DataFolderStatus, CancellationToken)`), `IDatabaseRecoveryService` (`RecoverAsync`), `IDatabaseSession` (`IDatabaseWriteScope`, `IDatabaseConnection`, evento `IntegrityFailureDetected`), `DatabaseAccessMode`, `DatabaseProblem`, `DatabaseRecoveryKind`, `DatabaseRecoveryOffer`, `DatabaseBackupInfo`, `DatabaseSessionInfo`, `DatabaseOpenResult` (`DatabaseOpened`, `DatabaseRecoveryRequired`, `DatabaseBlocked`), `DatabaseRecoveryResult`, `DatabaseIntegrityFailure`.
- `UPlay.Application.Credenciales`: `ICredentialVault` (`SaveAsync`, `ReadAsync`, `DeleteAsync`) con `CredentialReadStatus` (`Found`/`NotConfigured`/`Unreadable`), `CredentialSaveStatus` y `CredentialFailureReason`; clave lógica validada con `^[a-z0-9][a-z0-9._-]{0,63}$`; el secreto solo vive en memoria.
- `UPlay.Application.Arranque`: ampliación de `StartupOutcome` (`StartupDatabaseNeedsRecovery`, `StartupDatabaseBlocked`, sesión opcional en `StartupReady`/`StartupReadOnly`) y reglas 1-7 de `StartupService` (`plan.md` §4.3).
- `UPlay.App.Arranque`: `StartupOutcomeRouter` puro (sin WinUI) que decide ventana, diálogo y acciones; ningún resultado bloqueante, de recuperación o de duda abre `MainWindow`.
- Eventos nuevos de `AppEventCode` y claves de `UiText` grupo `BaseDatos`: ver `plan.md` §4.6 (no se listan aquí para no duplicarlos).

### 4.3 Archivos y carpetas de datos (`plan.md` §5.1)

Rutas relativas a la carpeta de datos `%LOCALAPPDATA%\GAME HUB`:

- `gamehub.db`: base de datos local única (nombre fijo, versión 1 en producción).
- `backups\pre-migration-v{from}-to-v{to}-{yyyyMMddTHHmmssfffZ}-{nonce8}.db`: copia previa a migración.
- `backups\damaged\damaged-{yyyyMMddTHHmmssfffZ}-{nonce8}.db` (más sidecars `-journal`, `-wal`, `-shm` si existen): copia identificable del archivo dañado antes de restaurar o recrear.
- `tmp\restore-{guid}.db` y `tmp\create-{guid}.db`: staging de restauración/creación nueva (mismo volumen).
- `backups\` y `backups\damaged\` se crean solo cuando se necesita escribir en ellas; nunca en arranque de solo lectura. No se elimina ningún archivo ni staging de forma automática.

### 4.4 Secuencia de implementación (`plan.md` §10; `tasks.md`)

1. **Preparación (T-001 a T-003):** este `context.md`; fijar paquetes (`Directory.Packages.props`, `UPlay.Infrastructure.csproj`); verificar en pruebas la versión SQLite nativa ≥ 3.46.1 y el comportamiento de `PRAGMA application_id`/`user_version`/`integrity_check`. T-002/T-003 bloquean el resto del código de base de datos.
2. **Contratos y textos (T-004 a T-008)** en `UPlay.Application`; puede avanzar en paralelo con T-009/T-010 solo si no se comparten archivos.
3. **Núcleo Infrastructure (T-009 a T-016):** constantes/fábrica/operaciones de archivo/traductor de errores → `GameHubDbContext`/`DatabaseConventions`/línea base v1 → clasificador → migrador y catálogo → copias → recuperación → bootstrapper → sesión/guardia de integridad. T-016 solo depende de T-009.
4. **Pruebas de infraestructura (T-017 a T-027):** transacciones/concurrencia/bloqueo/escritura, integridad y registro, apertura/migración/copias/recuperación, convenciones, terminación forzada con `UPlay.CrashHelper`, capacidad 5.000 juegos y arnés de rendimiento (T-025), medición manual CA-26 en equipo de referencia (T-026, registrada en `docs/specs/002-base-de-datos/medicion-rendimiento.md`) y solo lectura/permisos/red.
5. **Credenciales (T-028)** en paralelo con el núcleo (depende de T-005 y T-002).
6. **Integración con la aplicación (T-029 a T-033):** router, `StartupWindow`/`StartupViewModel`, `App.xaml.cs`/`AppServices`, avisos y estados de carga, textos y escaneo XAML.
7. **Cierre (T-034 a T-037):** revisión de código/seguridad/privacidad, verificaciones manuales (T-035, `docs/specs/002-base-de-datos/verificacion-manual.md`), ejecución final de la suite (T-036) y actualización documental y de estado (T-037).

Paralelismo permitido: contratos/textos con núcleo de infraestructura y credenciales con núcleo, siempre que no haya dos agentes sobre los mismos archivos (`StartupService.cs`, `App.xaml.cs`, `UiText.cs`, `AppEventCode.cs`, `Directory.Packages.props`) ni dos procesos de prueba a la vez.

---

## 5. Comandos verificados y reglas de prueba

Comandos verificados en el repositorio (2026-12-29/2026-12-30; ver `docs/agent-context/project-map.md`):

- `dotnet build UPlay.sln` — debe terminar con 0 errores y 0 advertencias.
- `dotnet test --project tests/UPlay.Application.Tests`
- `dotnet test --project tests/UPlay.Infrastructure.Tests`
- `dotnet test --project tests/UPlay.App.Tests`

Reglas:

- El runner de pruebas es **Microsoft.Testing.Platform (MTP)**; se usa `dotnet test --project <ruta>` por proyecto.
- **Nunca se ejecutan dos procesos `dotnet test` a la vez** en el repositorio (restricción conocida del repositorio con MTP).
- Toda prueba debe ejecutarse y registrarse; no se declara superada sin ejecución ni se marcan resultados no ejecutados.
- Las pruebas de infraestructura usan SQLite real en carpetas temporales con datos ficticios; los fallos de E/S se simulan con `IDatabaseFileOperations`/ganchos internos; Credential Manager usa un adaptador nativo falso y DPAPI real con secretos ficticios.
- Las verificaciones manuales (CA-26, CA-27, CA-28, CA-30, humo del host) se registran con fecha, equipo de referencia, build y resultado en los documentos indicados en `tasks.md` (T-026 y T-035) antes de declarar la spec Verificada.

---

## 6. Restricciones de seguridad, privacidad, permisos y no borrado

### 6.1 Política de permisos (AGENTS.md §3.2 y §3.1)

- **Autónomo (sin pedir permiso):** leer archivos del repositorio y consultar documentación oficial; crear/editar documentos no protegidos de la tarea en curso; compilar, probar, analizar y formatear dentro del repositorio; lanzar subagentes dentro de los límites de AGENTS §5; consultas Git de solo lectura (`status`, `diff`, `log`, `show`).
- **Requiere confirmación específica del usuario:** cualquier archivo protegido (`AGENTS.md`, `opencode.jsonc`, `.opencode/**`, `docs/constitution.md`); cualquier operación Git que modifique estado, historial o ramas; instalar paquetes NuGet o herramientas no previstos en el plan aprobado; cambiar configuración global de OpenCode, Windows, Visual Studio u otro entorno fuera del repositorio; crear cuentas, credenciales o claves de API reales de Steam, Epic, GOG u otros servicios; ejecutar llamadas reales a plataformas/tiendas/APIs externas con datos reales del usuario; eliminar, mover o sobrescribir archivos fuera de `UPlay/` o datos del usuario; cualquier cambio de comportamiento, alcance, arquitectura o stack durante la implementación.
- **Prohibido siempre:** `git push`, `git pull`, `git fetch` con integración, `git merge`, `git rebase`, `git reset`, `git clean`, `git revert`, `git stash` con modificaciones, `git checkout`/`switch` que cambien de rama o descarten cambios y cualquier operación remota; leer, imprimir o escribir archivos `.env`, claves, tokens, contraseñas o credenciales reales; ejecutar instaladores de terceros o juegos reales sin autorización explícita de la tarea; eludir DRM, autenticación, restricciones comerciales o mecanismos de distribución.
- Los agentes no aprueban especificaciones, planes, tareas, cambios de alcance/arquitectura/stack/dependencias, nuevas plataformas o cambio de nivel; un cambio de comportamiento sobre una spec aprobada exige volver a Borrador y decisión del usuario. El silencio no es aprobación.

### 6.2 Seguridad y privacidad de SPEC-002 (`spec.md` §11; `plan.md` §7)

- **Sin secretos en ningún dato persistido:** las claves de API y tokens se guardan únicamente mediante Windows Credential Manager o DPAPI (`ProtectedData`, `DataProtectionScope.CurrentUser`) y nunca en la base de datos, copias, configuración, registro técnico, diagnósticos, nombres de archivo ni mensajes de error. No se almacenan contraseñas de tiendas.
- **Sin cifrado completo del archivo en el MVP (PQ-03):** la protección se apoya en los permisos del perfil de usuario de Windows y en el cifrado del sistema si el usuario lo tiene activado; la limitación debe quedar anotada para la futura documentación de privacidad.
- **Sin modificar permisos ni elevar:** la aplicación no usa `FileSecurity`/`DirectorySecurity`/`SetAccessControl`/`SetAccessRule` ni eleva privilegios; los archivos heredan los permisos del perfil de usuario; `backups\`, `backups\damaged\` y `tmp\` se crean solo al escribir y con permisos heredados.
- **Sin red:** todas las operaciones son locales; no se abre ninguna conexión de red ni hay telemetría; `SinRedTests` se amplía a los espacios de nombres nuevos.
- **Sin eliminación automática:** no existe código de borrado de bases, copias, archivos dañados ni staging; las sustituciones de `gamehub.db` se hacen solo tras preservar el archivo dañado en `backups\damaged\` y se abortan si no puede guardarse; las copias parciales se conservan y no impiden crear otras con nombre distinto; nunca se crea una base vacía en silencio.
- **Rutas y operaciones de archivo:** se resuelven a rutas absolutas dentro de la carpeta de datos y se valida que no salgan de ella; los nombres de copia se validan con expresión regular estricta (sin separadores ni `..`); no se sobrescribe ninguna copia existente; `File.Replace`/`File.Move` solo en el mismo volumen.
- **Registro y diagnósticos:** los fallos se registran solo con código de evento y detalle no sensible (nombres relativos como `gamehub.db` o `backups\...`, marcador `%LOCALAPPDATA%\GAME HUB`, versiones y códigos numéricos); sin rutas absolutas con nombre de cuenta, sin contenido de la base de datos, sin secretos ni cadenas de conexión; todo detalle pasa por `RegexSecretRedactor`; si el registro no es escribible se aplica SPEC-001 (aviso en barra superior, sin escribir en disco).
- **Datos del usuario real:** no se eliminan, mueven ni modifican datos reales del usuario sin autorización explícita; las pruebas destructivas o de recuperación usan carpetas temporales y datos ficticios; cualquier prueba sobre la carpeta de datos real requiere autorización explícita.
- **Credenciales en pruebas:** nunca se usan cuentas ni claves reales de plataformas; secretos ficticios (`TEST-SECRET-...`, `<STEAM_API_KEY>`); la comprobación manual opcional con Credential Manager usa el prefijo `GAME HUB/credential/test-...` y limpia la entrada al terminar.
- **Documentación:** no incluir rutas reales con el nombre de la cuenta de Windows, datos personales reales ni secretos; usar `%LOCALAPPDATA%\GAME HUB` y marcadores.

---

## 7. Decisiones pendientes

| ID | Pregunta | Estado | Efecto |
|---|---|---|---|
| P-006 (PQ-02) | Límite superior del tamaño de biblioteca | Pendiente; el mínimo de 5.000 juegos está confirmado; **no bloquea ninguna tarea** | No se fija límite superior ni se cambia el umbral de CA-25/CA-26 |
| PQ-07 (P-013) | CA-07 y el estado «oculto» de la primera instancia (depende de SPEC-014) | Pendiente (recomendación en `context.md` de SPEC-001) | Solo el cierre completo de CA-07 de SPEC-001 |
| PQ-08 (P-014) | Equipo de referencia y responsable para CA-13 (RNF-01) de SPEC-001 | Pendiente (recomendación en `context.md` de SPEC-001) | Cierre de CA-13/C-06 de SPEC-001; Q-04 de SPEC-002 ya confirmó equipo para las mediciones de SPEC-002 |
| PQ-09 (P-015) | Autorización para probar con un perfil real con acentos (CA-17 de SPEC-001) | Pendiente; requiere autorización explícita para crear una cuenta de Windows | Solo verificación manual de CA-17 de SPEC-001 |

P-005, Q-03 y Q-04 están confirmadas (ver §2). Otras preguntas de proyecto (P-001 a P-004) están en [docs/decisions/README.md](../../decisions/README.md) y no afectan a la implementación de SPEC-002.

---

## 8. Hipótesis [H] y riesgos del plan

### 8.1 Hipótesis pendientes de verificación (`plan.md` §5 y §9; `tasks.md`)

| Hipótesis | Verificación prevista | Si falla |
|---|---|---|
| Versión de SQLite nativa incluida en `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 ≥ 3.46.1 (mínimo del proveedor EF Core) | T-003: `SELECT sqlite_version()` en prueba de plataforma; registrar versión exacta | Detener la implementación e informar al agente principal para decidir ajuste de versión; no cambiar el paquete sin aprobación del usuario |
| `PRAGMA user_version` escrito dentro de una transacción SQLite se revierte con `ROLLBACK` | T-003 y T-010/T-012 (`UserVersionSeRevierteConRollback`, CA-05) | Detener y replantear la migración en transacción única antes de las tareas dependientes; no inventar otro mecanismo de versión |
| Formato de `__EFMigrationsHistory` de EF Core 10 y coherencia con `user_version` | T-010/T-012 con `IMigrator.GenerateScript` real y coherencia en el clasificador | Detener y replantear antes de continuar; máximo tres intentos por causa y reportar |
| Coste de `PRAGMA integrity_check` al abrir con 5.000 juegos o bibliotecas mayores | Medir en T-025/T-026 (CA-25/CA-26); la apertura ocurre en segundo plano con indicador de carga | Documentar el coste para la spec de rendimiento futura sin omitir la comprobación exigida |

Además, `plan.md` §9 recoge los riesgos del plan; los principales para la implementación:

- Regresión de SPEC-001 al introducir `StartupWindow` y ampliar `StartupService` (mantener los 241 tests en verde y conservar constructores/resultados existentes).
- Script de migración con `PRAGMA foreign_keys` o DDL que no se comporte en transacción única en módulos futuros (probar con migraciones v1→v2 representativas y documentar la restricción).
- Pruebas de bloqueo de 5 s y concurrencia lentas o inestables (un test de tiempo por caso, carpetas temporales aisladas, sin dos procesos `dotnet test` a la vez).
- Antivirus/indexador/copia de seguridad mantiene el archivo abierto (`Locked` o fallo de `File.Replace`): espera de 5 s, aviso con reintentar/cerrar y preservar staging sin borrar nada.
- `File.Replace`/`File.Move` no atómico por volúmenes distintos o permisos: staging siempre en `tmp\` de la misma carpeta de datos.
- P-006 abierto: diseño y pruebas al mínimo confirmado de 5.000 juegos, sin fijar límite superior.
- Búsqueda por subcadena (`LIKE '%texto%'`) puede superar 300 ms con más de 5.000 juegos: medir en CA-26 e informar sin cambiar el umbral.
- Filtración de secretos, rutas o contenido en registro/diagnósticos: detalles solo con nombres relativos/marcadores, `RegexSecretRedactor` y pruebas CA-20/CA-23.
- Pruebas de ACL no ejecutables en el entorno: usar inyección de permisos para CA-17/CA-18 y registrar la limitación; no declarar CA-29 superada sin evidencia.

---

## 9. Lista de verificación de cierre

La SPEC-002 solo puede considerarse **Verificada** cuando se cumplan las 8 condiciones de `plan.md` §11 (el cambio de estado lo gestiona el usuario según `docs/workflow.md`):

- [ ] 1. Todas las tareas de `tasks.md` (T-001 a T-037) implementadas sin cambios de alcance, arquitectura, stack ni dependencias no aprobados.
- [ ] 2. Suite completa en verde: 241 pruebas existentes de SPEC-001 sin regresiones y nuevas pruebas de `plan.md` §4 y §8; sin pruebas omitidas sin motivo registrado.
- [ ] 3. CA-01 a CA-30 con evidencia de prueba ejecutada y aprobada; verificaciones manuales (CA-26, CA-27, CA-28, CA-30 y, si aplica, CA-29) registradas con fecha, equipo de referencia, build y resultado en `docs/specs/002-base-de-datos/medicion-rendimiento.md` y `docs/specs/002-base-de-datos/verificacion-manual.md`; CA-26 no declarada sin medición en el equipo de referencia.
- [ ] 4. Revisión de código (`code-reviewer`, T-034) y de seguridad/privacidad: sin secretos en base/copias/logs/configuración/diagnósticos; sin rutas absolutas con nombre de cuenta; sin APIs de ACL ni elevación; sin eliminación automática de datos/copias; sin red; sin cifrado total del archivo (PQ-03); sin nombres técnicos de excepciones en la interfaz.
- [ ] 5. Revisión de arquitectura: Application sin EF Core/SQLite/`ProtectedData`; Infrastructure sin App; App solo WinUI; `SinRedTests` y `ReglasDependenciaTests` en verde.
- [ ] 6. Hipótesis [H] del plan (versión SQLite nativa, rollback de `user_version`, formato de historial de EF Core 10, coste de `integrity_check`) verificadas o resueltas y documentadas.
- [ ] 7. `docs/agent-context/project-map.md` y la documentación afectada reflejan los módulos y contratos nuevos; limitación de cifrado de PQ-03 anotada para la futura documentación de privacidad.
- [ ] 8. P-005 y P-006 con respuesta del usuario o constancia de dejarlas abiertas sin bloqueo; P-006 no impide verificar el mínimo de 5.000 juegos.

Cierre documental (T-037): `context.md` actualizado con resultados y enlaces a `medicion-rendimiento.md` y `verificacion-manual.md`; notas de cierre en `tasks.md`; `MEMORY.md` con registro fechado; informe de cierre según `docs/workflow.md` §8; estado propuesto al usuario para su decisión (los agentes no aprueban ni cambian el estado).

---

## 10. Enlaces de referencia

- [SPEC-002 — spec.md](spec.md)
- [SPEC-002 — plan.md](plan.md)
- [SPEC-002 — tasks.md](tasks.md)
- [SPEC-001 — context.md](../001-fundacion-arquitectonica/context.md)
- [docs/specs/README.md](../README.md)
- [docs/decisions/README.md](../../decisions/README.md)
- [docs/architecture.md](../../architecture.md)
- [docs/workflow.md](../../workflow.md)
- [docs/constitution.md](../../constitution.md)
- [docs/agent-context/project-map.md](../../agent-context/project-map.md)
- [AGENTS.md](../../../AGENTS.md)
- [MEMORY.md](../../../MEMORY.md)
