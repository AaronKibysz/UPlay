# Decisiones, preguntas abiertas y etiquetas

Registro de decisiones del proyecto. Cada decisión lleva una etiqueta de estado. Las decisiones relevantes de arquitectura o stack se registran como ADR en esta misma carpeta.

## Etiquetas

- **Confirmada:** aprobada explícitamente por el usuario.
- **Recomendada:** propuesta por un agente, pendiente de aprobación.
- **Hipótesis:** supuesto técnico sin verificar con fuente oficial.
- **Verificado:** hecho comprobado con fuente oficial (incluye URL y fecha).
- **Pendiente:** decisión abierta que requiere al usuario.
- **Pendiente de investigación:** necesita fuentes antes de decidir.

## Decisiones confirmadas

| ID | Decisión | Fecha | Origen |
|---|---|---|---|
| D-001 | Windows exclusivamente; C#, .NET 10 LTS, WinUI 3, XAML, MVVM | 2026-12-25 | Prompt maestro (sección 7.1) |
| D-002 | SQLite con EF Core; MSIX con App Installer | 2026-12-25 | Prompt maestro (sección 7.1) |
| D-003 | Monolito modular; sin microservicios | 2026-12-25 | Prompt maestro (sección 7.2) |
| D-004 | Local-first; sin telemetría | 2026-12-25 | Prompt maestro (sección 7.13) |
| D-005 | Motor propio solo con fuentes autorizadas; sin elusión de DRM | 2026-12-25 | Prompt maestro (sección 7.5) |
| D-006 | MVP: Steam, Epic y GOG | 2026-12-25 | Prompt maestro (sección 7.4) |
| D-007 | Nombre del producto GAME HUB; carpeta y namespace `UPlay` | 2026-12-26 | Usuario (D1, D2) |
| D-008 | Política de permisos propia de GAME HUB | 2026-12-26 | Usuario (D3). Ver `AGENTS.md` §3.2 |
| D-009 | Estados de especificación en español | 2026-12-26 | Usuario (D4) |
| D-010 | Sin specs separadas de interfaz ni de configuración | 2026-12-26 | Usuario (D5) |
| D-011 | Autorización de la base documental y de la investigación inicial | 2026-12-26 | Usuario (D6) |
| D-012 | Interfaz en español; arquitectura preparada para traducciones | 2026-12-25 | Prompt maestro (sección 1) |

## Preguntas abiertas

| ID | Pregunta | Estado | Consecuencia si no se resuelve |
|---|---|---|---|
| P-001 | ¿Steam, Epic y GOG son una spec (006) o una spec por plataforma? | Recomendada: una spec para el contrato común (006) y una spec por plataforma en la fase de specs | Afecta al tamaño de la spec 006 y a la numeración posterior |
| P-002 | Licencia del repositorio | Pendiente | No se publica código sin licencia |
| P-003 | Validación legal del motor de descarga de EXE/MSI de terceros y uso de 7-Zip (licencia LGPL del componente) | Pendiente. Requiere validación profesional | Bloquea la spec 009 en su parte de instaladores |
| P-004 | Política de datos de «Sugerencias para jugar»: qué datos se guardan y cuáles se consideran fiables | Pendiente | Bloquea la spec 012 |
| P-005 | Versión de EF Core: EF Core 10 (alineada con .NET 10 LTS) o la última versión (EF Core 11, que apunta a .NET 11) | **Confirmada (2026-12-31):** EF Core 10.0.16, con Microsoft.Data.Sqlite 10.0.16, System.Security.Cryptography.ProtectedData 10.0.16 y SQLitePCLRaw.bundle_e_sqlite3 2.1.14 transitivo | Plan técnico de SPEC-002 |
| P-006 | Límite superior de tamaño de biblioteca. El mínimo de 5.000 juegos está confirmado | Pendiente para el plan técnico de SPEC-002 | Afecta a índices y a las pruebas de rendimiento |
| P-007 | (PQ-01) Modo de ejecución en SPEC-001: desempaquetada o MSIX | **Confirmada (2026-12-26):** desempaquetada, dependiente del framework (`WindowsPackageType=None`), con auto-inicialización del Bootstrapper. MSIX queda para SPEC-015 | Desbloquea C-01 a C-06 y la verificación de H-01, H-02 |
| P-008 | (PQ-02) Qué hace «localizar la carpeta anterior» (RF-03) | **Confirmada (2026-12-26):** mostrar la última ruta conocida, abrir la carpeta en el Explorador y ofrecer «Reintentar»; no copiar ni mover datos; «iniciar de cero» crea la carpeta vacía sin borrar nada | Desbloquea C-04 y CA-18 de extremo a extremo |
| P-009 | (PQ-03) CA-19 se difiere a SPEC-015 | Pendiente de confirmar | Trazabilidad de CA-19 |
| P-010 | (PQ-04) Versión mínima de Windows 11 (RNF-07) | **Confirmada (2026-12-26):** Windows 11 25H2 (build 26200) o posterior | Desbloquea C-01 (`TargetPlatformMinVersion`) y C-03 |
| P-011 | (PQ-05) Soporte de ediciones Enterprise, Education o LTSC | Pendiente | Redacción final de RNF-07 al cierre |
| P-012 | (PQ-06) Fallo de escritura del registro (RF-06) | **Confirmada (2026-12-26):** el evento no se escribe en disco; el fallo se comunica con un aviso en la barra superior. Se revisó la spec y se eliminó `LOG_WRITE_FAILURE` | Desbloquea T-004 y CA-04 |
| P-013 | (PQ-07) CA-07 y el estado «oculto» | Pendiente; recomendación: verificar con la ventana minimizada en SPEC-001 y el estado oculto en SPEC-014 | Cierre completo de CA-07 |
| P-014 | (PQ-08) Quién mide CA-13 y en qué equipo | Pendiente | Cierre de CA-13 |
| P-015 | (PQ-09) Perfil real con acentos (CA-17) | Pendiente; requiere autorización explícita para crear una cuenta de Windows | Verificación manual de CA-17 |
| P-016 | (SPEC-002 PQ-03) Cifrado completo de la base de datos en el MVP: ¿se adopta no cifrar el archivo completo y proteger secretos solo con Windows Credential Manager/DPAPI? | **Confirmada (2026-12-30):** no se cifra el archivo completo de la base de datos en el MVP; protección por permisos del perfil de usuario de Windows y Windows Credential Manager/DPAPI solo para secretos | Aprobación de SPEC-002 (2026-12-30) y plan técnico de la base de datos |
| P-017 | (SPEC-002 Q-03) Carpeta no escribible y base con versión anterior que requiere migración | **Confirmada (2026-12-31), opción A:** no abrir en solo lectura; avisar de que hace falta escritura para migrar y ofrecer reintentar o cerrar sin abrir la ventana principal. RF-01 y CA-18 revisados | Plan técnico de SPEC-002 |
| P-018 | (SPEC-002 Q-04) Disponibilidad del equipo de referencia para mediciones CA-26 y CA-27 y comprobaciones manuales CA-28 y CA-30 | **Confirmada (2026-12-31):** equipo de referencia disponible | Verificación manual de SPEC-002 |

## ADR

No hay ADR todavía. Se crearán cuando el usuario apruebe una decisión de arquitectura o stack con su plan técnico.
