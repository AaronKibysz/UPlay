# GAME HUB

Launcher y gestor universal de videojuegos para Windows. Centraliza la biblioteca de varias plataformas, gestiona instalaciones, registra sesiones y estadísticas, protege partidas guardadas y recomienda juegos según las preferencias del usuario.

> Repositorio de trabajo: `UPlay`. Namespace de código: `UPlay`. Nombre del producto: **GAME HUB**.

## Estado actual

- **Fase:** 3 (implementación de SPEC-001).
- **Especificaciones:** `SPEC-001-fundacion-arquitectonica` aprobada, con plan aprobado, en implementación.
- **Código:** `src/UPlay.Application`, `src/UPlay.Infrastructure` y el host WinUI 3 `src/UPlay.App` implementados (T-001 a T-021, 2026-12-29). El host se ejecutó de forma desempaquetada con el runtime de Windows App SDK 2.7.2; se verificaron H-01 a H-04 y el arranque/cierre con registro técnico.
- **Verificación (2026-12-29):** `dotnet build UPlay.sln` con 0 errores y 0 advertencias; 51/51 pruebas en `UPlay.Application.Tests`, 118/118 en `UPlay.Infrastructure.Tests` y 52/52 en `UPlay.App.Tests`.
- **Próximo paso:** T-022/C-06 (verificación manual y mediciones) sigue pendiente de PQ-07, PQ-08 y PQ-09, y de las comprobaciones visuales del host. Detalle en `docs/specs/001-fundacion-arquitectonica/context.md`.

Detalle en `MEMORY.md` y `tasks.md`.

## Plataforma

- Windows exclusivamente.
- C#, .NET 10 LTS, WinUI 3, XAML, MVVM.
- SQLite con Entity Framework Core.
- Distribución MSIX con actualizaciones mediante App Installer.

## Documentación

- `AGENTS.md`: reglas operativas para agentes.
- `MEMORY.md`: estado y decisiones vigentes.
- `tasks.md`: seguimiento macro.
- `docs/constitution.md`: principios innegociables.
- `docs/workflow.md`: proceso SDD, niveles y estados.
- `docs/product/product-definition.md`: definición funcional.
- `docs/architecture.md`: arquitectura general.
- `docs/roadmap.md`: fases.
- `docs/decisions/`: decisiones y preguntas abiertas.
- `docs/specs/`: especificaciones, planes y tareas.
- `docs/agent-context/`: contexto para agentes e investigaciones.
- `skills/spec-generator/`: procedimiento y plantillas.

## Metodología

Desarrollo guiado por especificaciones (SDD). Ninguna funcionalidad se implementa sin especificación aprobada y plan técnico aprobado. Ver `docs/workflow.md`.

## Privacidad

Local-first, sin telemetría, con credenciales protegidas mediante Windows Credential Manager o DPAPI. Ver `docs/constitution.md`.

## Comandos

Verificados el 2026-12-29 con .NET SDK 10.0.405 (Windows):

```powershell
dotnet build UPlay.sln
dotnet test --project tests/UPlay.Application.Tests
dotnet test --project tests/UPlay.Infrastructure.Tests
dotnet test --project tests/UPlay.App.Tests
```

El proyecto de pruebas usa Microsoft.Testing.Platform (`global.json`); por eso `dotnet test` requiere `--project`. No ejecutar dos procesos de prueba en paralelo: comparten claves del registro de pruebas. Para ejecutar el host se necesita el runtime de Windows App SDK 2.7.2 y Visual C++ Redistributable; el host es desempaquetado y dependiente del framework (`WindowsPackageType=None`).

## Licencia

Pendiente de decidir.
