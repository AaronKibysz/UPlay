# Definición del producto — GAME HUB

Fuente de verdad funcional inicial. Las decisiones confirmadas no se reinterpretan. Un cambio requiere aprobación explícita del usuario.

## 1. Objetivo

Launcher y gestor universal de videojuegos para Windows que centraliza la biblioteca de varias plataformas, gestiona instalaciones, registra horas jugadas, protege partidas guardadas y recomienda juegos según las preferencias del usuario.

## 2. Estado de las decisiones

### Confirmadas

- **Plataforma:** Windows exclusivamente. C#, .NET 10 LTS, WinUI 3, XAML, MVVM, SQLite con EF Core, aplicación de escritorio nativa, distribución MSIX y actualizaciones con App Installer.
- **Arquitectura:** monolito modular, con separación conceptual de dominio, aplicación, infraestructura, interfaz, integraciones, descargas, seguimiento, recomendaciones, respaldos y configuración. Sin microservicios. Servicios en segundo plano dentro del proceso principal.
- **Biblioteca universal:** juegos vinculados a plataformas, independientes, agregados manualmente, instalados localmente y poseídos sin instalar. Un mismo juego puede tener copias en varias plataformas. La biblioteca agrupa duplicados fiables. Ante dudas de identidad, se consulta al usuario. No se agrupan ediciones o remasterizaciones distintas sin verificar identidad.
- **Plataformas del MVP:** Steam, Epic Games Store y GOG. Posteriores: EA app, Ubisoft Connect, Battle.net, Xbox / PC Game Pass, Amazon Games, itch.io, Rockstar Games Launcher y Riot Client.
- **Estados de capacidad:** compatible, parcialmente compatible, no compatible y pendiente de verificación.
- **Motor de descargas:** propio, solo con fuentes autorizadas. Si una plataforma exige su cliente oficial, se usa ese cliente. Sin elusión de DRM ni autenticación. Formatos iniciales: ZIP, 7Z mediante componente compatible, EXE, MSI e instaladores offline autorizados. EXE y MSI: informar procedencia, verificar integridad y firma cuando sea posible, pedir autorización antes de ejecutar, sin ejecución silenciosa por defecto.
- **Motor de descargas — funciones:** cola, dos descargas simultáneas por defecto con límite configurable, pausa, reanudación cuando la fuente lo permita, cancelación, control de velocidad, verificación de integridad, comprobación de espacio, recuperación tras cierres inesperados, instalación en distintos discos, gestión de directorios, reparación cuando sea posible, actualizaciones con confirmación y desinstalación segura.
- **Almacenamiento:** varias bibliotecas en distintos discos. Ubicación predeterminada, por juego o en directorios existentes. Discos desconectados no marcan juegos como desinstalados. Mover instalaciones verificando la copia antes de eliminar el origen.
- **Estadísticas:** registro local de sesiones mientras GAME HUB está en ejecución. Supervisión local de procesos de Windows. No se suman directamente los datos externos de plataformas a las sesiones locales. Información automática y manual distinguidas. Procedencia conservada.
- **Estados de juego:** Pendiente, Jugando, Completado, Abandonado y En pausa. Propuestas automáticas requieren confirmación. Varios juegos pueden estar en Jugando a la vez.
- **Recomendaciones «Sugerencias para jugar»:** modo guiado, sin lenguaje natural ni IA externa en el MVP. Motor local de puntuación. Analiza instalados y no instalados. Incluye completados con opción de excluirlos. Explica cada recomendación e identifica datos desconocidos. No excluye juegos por falta de metadatos. Usa solo coincidencias fiables. Sin controles de criterios imprescindibles o preferidos en el MVP.
- **Retroalimentación:** «Me interesa» (aumenta afinidad), «No me interesa» (evita repetir y alimenta el aprendizaje), «No ahora» (oculta temporalmente sin penalizar el género), «Ya lo jugué» (registra que el usuario conoce el título). Aprendizaje local, consultable, pausable y reiniciable.
- **Interfaz:** identidad Gaming Premium Oscuro, fija, sin selector de temas. Barra lateral: Inicio, Biblioteca, Sugerencias para jugar, Descargas, Estadísticas, Plataformas y Configuración. Barra superior: búsqueda global, filtros contextuales, notificaciones, acciones rápidas e indicadores. Biblioteca: cuadrícula predeterminada, vista de lista y detallada, recordar última vista, filtros combinables y ordenamiento. Un clic en portada abre ficha. Jugar ejecuta. Instalar comienza la instalación. Hover muestra acciones rápidas. Clic derecho, menú contextual. **Abrir una ficha nunca inicia un juego.**
- **Windows:** inicio automático configurable, inicio minimizado en bandeja cuando corresponda, icono de bandeja, cierre configurable (minimizar a bandeja o cierre completo) y notificaciones configurables individualmente. Al cierre completo: pausa segura de descargas, guardado de estados, persistencia de colas, cierre de procesos y recuperación al reiniciar. Funcionamiento sin conexión completo para información local.
- **Partidas guardadas:** respaldo automático para ubicaciones verificadas, confirmación para ubicaciones desconocidas, copias manuales, diez versiones automáticas por juego, copias manuales no eliminadas automáticamente, límite global de almacenamiento configurable, avisos de espacio, restauración segura y respaldo antes de operaciones destructivas. La sincronización de respaldos queda fuera del MVP.
- **Datos y privacidad:** local-first, SQLite local, sin telemetría, logs locales, exportación manual de diagnósticos, credenciales protegidas, nube opcional en el futuro.
- **Idioma:** interfaz en español, arquitectura preparada para traducciones. Documentación en español. Código en inglés.
- **Rendimiento (objetivos a verificar con medición):** inicio en menos de cinco segundos en un equipo de referencia; búsquedas locales inferiores a 300 ms en condiciones de prueba; navegación sin bloqueos; soporte inicial para al menos 5.000 juegos; descargas sin bloquear la interfaz; carga progresiva de imágenes.

### Decisiones tomadas por el usuario durante la fase 1

- **D1 / D2:** raíz del repositorio en `UPlay`, namespace de código `UPlay`, nombre del producto GAME HUB.
- **D3:** política de permisos propia de GAME HUB (`AGENTS.md`, sección 3.2).
- **D4:** estados de especificación en español (vocabulario de `docs/workflow.md`).
- **D5:** no se añaden specs separadas de interfaz ni de configuración. Esos temas se cubren en las specs existentes.
- **D6:** autorizada la creación de la base documental y de la investigación inicial.

### Pendientes de decisión

Ver `docs/decisions/README.md`, sección de preguntas abiertas (P-001 y siguientes).

## 3. Alcance del MVP

Nueve módulos, construidos de forma progresiva:

1. Biblioteca universal.
2. Integraciones Steam, Epic y GOG.
3. Motor de descargas e instalaciones.
4. Estadísticas y seguimiento de sesiones.
5. Sistema guiado de recomendaciones.
6. Copias de seguridad de partidas.
7. Integración con Windows y procesos en segundo plano.
8. Configuración, privacidad y seguridad.
9. Distribución mediante MSIX y App Installer.

## 4. Exclusiones del MVP

- Lenguaje natural o IA avanzada para recomendaciones.
- Plataformas posteriores (listadas en la sección 2).
- Sincronización entre equipos y de respaldos en la nube.
- Nube opcional.
- Traducciones distintas del español.

## 5. Actores

- **Usuario:** propietario de la biblioteca y de todas las decisiones.
- **Aplicación GAME HUB:** lanza, descarga, registra, recomienda y respalda, siempre bajo las decisiones del usuario.
- **Plataformas externas (Steam, Epic, GOG y otras):** fuentes de biblioteca, autenticación y clientes oficiales. Sus limitaciones se declaran en la investigación.
- **Agentes de desarrollo:** no son actores del producto.
