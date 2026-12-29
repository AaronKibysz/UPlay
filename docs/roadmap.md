# Hoja de ruta — GAME HUB

Estado: propuesta pendiente de aprobación del usuario. El alcance del MVP está definido en `docs/product/product-definition.md`.

## Fases

| Fase | Contenido | Estado |
|---|---|---|
| 0 — Fundación documental | Base SDD, constitución, políticas de permisos, plantillas | En curso |
| 1 — Investigación técnica | Stack, SQLite/EF Core, MSIX, integraciones, descargas | Iniciada (informes preliminares) |
| 2 — Especificaciones del MVP | Specs 001 a 015 | Pendiente |
| 3 — Implementación por módulos | Según orden de dependencias | Pendiente |
| 4 — Verificación del MVP | Pruebas de integración, rendimiento medido, distribución | Pendiente |

## Módulos del MVP (orden de construcción)

Se construyen de forma progresiva y no en paralelo. Orden indicativo según dependencias:

1. Fundación y base de datos (001, 002).
2. Biblioteca universal, importación e identidad (003, 004, 005).
3. Integraciones de plataformas Steam, Epic y GOG (006).
4. Lanzamiento y seguimiento de sesiones (007, 008).
5. Estadísticas y logros (011).
6. Motor de descargas y gestión de instalaciones (009, 010).
7. Integración con Windows (014).
8. Partidas guardadas (013).
9. Recomendaciones «Sugerencias para jugar» (012).
10. Distribución MSIX y App Installer (015).

Configuración, privacidad y seguridad se cubren transversalmente en 001 y 002, según decisión D5.

## Fuera del MVP

- Lenguaje natural y IA avanzada para recomendaciones.
- EA app, Ubisoft Connect, Battle.net, Xbox/PC Game Pass, Amazon Games, itch.io, Rockstar Games Launcher y Riot Client.
- Sincronización entre equipos y sincronización de respaldos en la nube.
- Traducciones a otros idiomas (la arquitectura las admite, pero no se implementan).
- Nube opcional.

## Cambios

Cualquier cambio en el orden, el alcance o las fases requiere aprobación del usuario y actualización de este documento.
