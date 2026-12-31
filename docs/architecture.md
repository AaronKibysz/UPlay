# Arquitectura general — GAME HUB

Estado: **propuesta de base** (sin plan técnico aprobado). Las decisiones técnicas concretas se fijarán en las especificaciones 001 y 002 y en sus planes. Lo verificado frente a fuentes oficiales está en `docs/agent-context/research/`.

## 1. Forma general

- Aplicación de escritorio **nativa para Windows**, en C#, .NET 10 LTS, WinUI 3 y XAML, con MVVM.
- **Monolito modular**: una única aplicación instalable con módulos independientes. No se usan microservicios.
- Persistencia local con SQLite mediante Entity Framework Core.
- Los servicios en segundo plano se ejecutan dentro del proceso principal.
- Distribución MSIX, con actualizaciones mediante App Installer (ver investigación `2026-12-26-stack-dotnet-msix-sqlite.md`).

## 2. Capas y módulos

Separación conceptual (nombres provisionales; cada proyecto se justifica en su spec):

| Capa / módulo | Responsabilidad | Depende de |
|---|---|---|
| `UPlay.Domain` | Entidades, reglas de negocio puras, sin dependencias de infraestructura | — |
| `UPlay.Application` | Casos de uso, puertos (interfaces), DTO de aplicación | Domain |
| `UPlay.Infrastructure` | EF Core, SQLite, sistema de archivos, Credential Manager, logs | Application |
| `UPlay.Platforms.Abstractions` | Contrato común de plataformas y estados de capacidad | Application |
| `UPlay.Platforms.Steam` / `.Epic` / `.GOG` | Adaptadores por plataforma | Platforms.Abstractions |
| `UPlay.Library` | Biblioteca universal, identidad y deduplicación | Application |
| `UPlay.Downloader` | Cola, transferencias, verificación e instalación | Application |
| `UPlay.Tracking` | Supervisión de procesos y sesiones | Application |
| `UPlay.Recommendations` | Motor local de puntuación y aprendizaje | Application |
| `UPlay.SaveGames` | Respaldos de partidas guardadas | Application |
| `UPlay.Background` | Servicios en segundo plano (hospedados por el host) | Application |
| `UPlay.Notifications` | Notificaciones de Windows | Application |
| `UPlay.App` | Interfaz WinUI 3, ViewModels, composición y arranque | Todos los anteriores |

Reglas:

- Domain no depende de nada de infraestructura ni de la interfaz.
- La interfaz no accede directamente a SQLite ni al sistema de archivos.
- Ningún módulo de plataforma accede directamente a los datos de otro módulo: cada uno gestiona los suyos sobre la base de datos local única; el aislamiento entre módulos es lógico (SPEC-002).
- Un proyecto se crea solo cuando su spec lo requiere. No se crean proyectos vacíos.

## 3. Puntos de extensión

- Cada plataforma es un módulo independiente que implementa el contrato común de `Platforms.Abstractions`: biblioteca, autenticación, detección, lanzamiento, instalación, actualización, desinstalación, estadísticas y logros, cada uno con estado de capacidad.
- Las fuentes de descarga son adaptadores registrados en el motor.

## 4. Persistencia

- SQLite local mediante EF Core. Migraciones versionadas.
- UUID como identificadores. Fechas en UTC. Duraciones en segundos enteros.
- La identidad del juego es independiente de sus copias, plataformas e instalaciones.
- Las estadísticas externas de plataformas se guardan separadas de las sesiones locales, con su procedencia.
- Las imágenes se guardan como archivos locales en caché.
- SPEC-002 fija las reglas comunes de persistencia, migraciones, integridad y protección de credenciales. El esquema detallado de cada módulo se define en su especificación.

## 5. Procesos y seguridad

- Credenciales: Windows Credential Manager o DPAPI. Nunca en SQLite en texto plano ni en el repositorio.
- Los instaladores EXE y MSI requieren autorización explícita antes de ejecutarse.
- Logs locales con rotación. Ningún secreto en logs.

## 6. Preguntas de arquitectura abiertas

- Versiones exactas de paquetes (Windows App SDK, EF Core, herramientas MSIX): pendientes de la matriz de compatibilidad. Ver investigación.
- Estrategia de ejecución en segundo plano cuando GAME HUB está cerrado: la investigación indica limitaciones, pendiente de la spec 008 (seguimiento) y 014 (integración Windows).
