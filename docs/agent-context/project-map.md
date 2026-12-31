# Mapa del proyecto — GAME HUB

Índice de navegación. Describe dónde está cada cosa, no su contenido. Actualizar cuando se añada, mueva o elimine un documento o un área.

## Documentos de gobierno y proceso

| Ruta | Propósito | Protegido |
|---|---|---|
| `README.md` | Descripción del proyecto | No |
| `AGENTS.md` | Reglas operativas, política de permisos y entrada para agentes | **Sí** |
| `MEMORY.md` | Memoria persistente: decisiones, estado, pendientes | No |
| `tasks.md` | Seguimiento macro de hitos | No |
| `docs/constitution.md` | Principios innegociables | **Sí** |
| `docs/workflow.md` | Proceso SDD, niveles, estados y aprobaciones | No |
| `opencode.jsonc` | Configuración de OpenCode: permisos, políticas y agentes | **Sí** |
| `.opencode/agents/*.md` | Perfiles de los 4 subagentes: `researcher`, `implementer`, `quality-engineer`, `documentation` | **Sí** |

## Producto y arquitectura

| Ruta | Propósito |
|---|---|
| `docs/product/product-definition.md` | Definición funcional y decisiones confirmadas |
| `docs/architecture.md` | Arquitectura general y límites entre módulos |
| `docs/roadmap.md` | Fases y orden de módulos |

## Decisiones y especificaciones

| Ruta | Propósito |
|---|---|
| `docs/decisions/README.md` | Decisiones confirmadas, preguntas abiertas y etiquetas |
| `docs/specs/README.md` | Lista de especificaciones previstas y estado |
| `docs/specs/001-fundacion-arquitectonica/` | SPEC-001: `spec.md`, `plan.md`, `tasks.md`, `context.md` |
| `docs/specs/002-base-de-datos/` | SPEC-002: `spec.md`, `plan.md`, `tasks.md` (aprobados), `context.md` (T-001) |

## Contexto para agentes

| Ruta | Propósito |
|---|---|
| `docs/agent-context/README.md` | Sistema de contexto progresivo |
| `docs/agent-context/subagent-brief.md` | Plantilla de encargo a subagentes |
| `docs/agent-context/opencode-proposal.md` | Histórico: propuesta de la configuración anterior (9 perfiles). Sustituida por `opencode.jsonc` y `.opencode/agents/`. Pendiente de retirada |
| `docs/agent-context/propuesta-agente-revision.md` | Histórico: propuesta del antiguo `auditor`, integrada en `quality-engineer`. Pendiente de retirada |
| `docs/agent-context/research/` | Informes de investigación técnica |

## Skills

| Ruta | Propósito |
|---|---|
| `skills/spec-generator/SKILL.md` | Procedimiento para redactar y revisar especificaciones |
| `skills/spec-generator/spec-template.md` | Plantilla de especificación |
| `skills/spec-generator/technical-plan-template.md` | Plantilla de plan técnico |

## Código

Solución .NET 10: `UPlay.sln`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`.

| Ruta | Propósito |
|---|---|
| `src/UPlay.Application/` | Contratos (`Puertos/`), configuración (`Configuracion/`), arranque (`Arranque/`), diagnósticos (`Diagnosticos/`), errores (`Errores/`), eventos (`Eventos/`), textos (`Textos/`) y versión (`AppInfo.cs`) |
| `src/UPlay.Infrastructure/` | Configuración JSON (`Configuracion/`), carpeta de datos y registro de Windows (`Datos/`), diagnósticos (`Diagnosticos/`), instancia única (`Instancia/`), registro técnico (`Registro/`), redacción (`Seguridad/`), versión de Windows (`Sistema/`) |
| `src/UPlay.App/` | Host WinUI 3: composición y proveedores (`Hosting/`), ViewModels (`ViewModels/`), configuración (`Vistas/`), ventana principal, `App.xaml`, `Program.cs` y manifiesto (`Recursos/app.manifest`) |
| `tests/UPlay.Application.Tests/` | Pruebas unitarias de la capa de aplicación |
| `tests/UPlay.Infrastructure.Tests/` | Pruebas de integración, de instancia única, de redacción y de arquitectura |
| `tests/UPlay.App.Tests/` | Pruebas de ViewModels, servicios de host, navegación, Configuración y escaneo de textos de interfaz |

Comandos verificados (2026-12-29): `dotnet build UPlay.sln`, `dotnet test --project tests/UPlay.Application.Tests`, `dotnet test --project tests/UPlay.Infrastructure.Tests` y `dotnet test --project tests/UPlay.App.Tests`.

## Áreas previstas

Definidas por la arquitectura (`docs/architecture.md`). Existen los proyectos de Aplicación, Infraestructura y host de Interfaz (`UPlay.App`) de SPEC-001; en SPEC-002 (en curso) hay contratos en `src/UPlay.Application/BaseDatos/` y `Credenciales/`, y en `src/UPlay.Infrastructure/BaseDatos/` el modelo v1 vacío, las convenciones, las constantes, la fábrica SQLite, las operaciones de archivo y el traductor de errores (`Credenciales/` de Infrastructure aún no existe). Dominio (`UPlay.Domain`), las plataformas y los módulos de producto (Biblioteca, Descargas, Seguimiento, Recomendaciones, Respaldos de partidas, Notificaciones, Segundo plano) aún no tienen código. No hay contextos de área en `docs/agent-context/areas/`; el contexto vigente es el de SPEC-001 (`docs/specs/001-fundacion-arquitectonica/context.md`).
