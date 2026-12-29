# Investigación: integraciones de plataformas y limitaciones del motor de descargas

- **Fecha de consulta:** 2026-12-26
- **Solicitado por:** D6 (autorización del usuario)
- **Estado:** informe preliminar. Solo contiene lo verificado en fuentes oficiales. Todo lo demás está marcado como pendiente.
- **Certeza global:** baja-media. Steam está verificado; GOG y Epic no se pudieron verificar en esta sesión.

## 1. Resumen

| Plataforma | Biblioteca | Descargas | Lanzamiento | Estadísticas y logros | Estado |
|---|---|---|---|---|---|
| Steam | Web API de Steam: lista de juegos del usuario si el perfil lo permite | No verificado. No se planifica descarga por API | Pendiente | Web API: tiempo recientemente jugado y de un juego | Parcialmente verificado |
| Epic Games Store | Pendiente | Pendiente | Pendiente | Pendiente | **Pendiente de verificación** (documentación oficial no accesible en esta sesión) |
| GOG | Pendiente | Pendiente | Pendiente | Pendiente | **Pendiente de verificación** |

## 2. Steam

### 2.1 Verificado

Fuente: Steamworks Documentation, IPlayerService. https://partner.steamgames.com/doc/webapi/IPlayerService (consultada 2026-12-26).

- **GetOwnedGames:** devuelve los juegos del jugador si sus juegos y detalles son visibles para quien llama. Parámetros: clave de API de la Web API, `steamid`, `include_appinfo` (nombre e icono), `include_played_free_games` (juegos gratuitos jugados; excluidos por defecto) y `appids_filter`.
- **GetRecentlyPlayedGames:** juegos jugados recientemente de un jugador. Parámetros: clave, `steamid` y `count`.
- **GetSingleGamePlaytime:** tiempo jugado de un juego concreto. **La clave debe estar asociada a ese `appid`** para obtener resultados. Este punto limita su uso para una aplicación de terceros.
- **GetSteamLevel, GetBadges, GetCommunityBadgeProgress:** nivel y logros de comunidad. Su uso para logros de juegos no está verificado.

Autenticación: https://partner.steamgames.com/doc/webapi_overview/auth (no consultada en detalle; pendiente de confirmar).

### 2.2 Consecuencias para GAME HUB

- La biblioteca de Steam depende de que el perfil del usuario sea visible. Si no lo es, la lista no estará disponible y debe indicarse como limitación, no como error.
- La clave de la Web API es un secreto. Debe guardarse en Windows Credential Manager o DPAPI y nunca en el repositorio.
- Los datos de tiempo jugado que devuelve Steam se guardan como **estadísticas externas** con su procedencia. No se suman a las sesiones locales (decisión confirmada).
- Un juego con uso restringido por clave asociada a otro `appid` no puede consultarse con cualquier clave. Debe declararse como limitación de capacidad.

### 2.3 Pendiente de verificación

- Detección de juegos instalados mediante archivos locales de Steam (bibliotecas y manifiestos). **No verificado** en documentación oficial en esta sesión. Antes de usarlo, investigar documentación oficial o comportamiento documentado.
- Lanzamiento mediante protocolo `steam://`. **No verificado** en documentación oficial en esta sesión.
- Descarga de juegos: no se planifica. Steam distribuye sus juegos a través de su cliente oficial. Cualquier integración de instalación debe usar el cliente de Steam.

## 3. Epic Games Store

- La página de documentación consultada (`dev.epicgames.com/docs/epic-games-store/overview`) devolvió error 404 en esta sesión.
- **Pendiente:** mecanismo oficial de lanzamiento, detección de instalaciones, acceso a biblioteca y actualizaciones.
- **Regla vigente:** GAME HUB no descarga juegos de Epic mediante una API no documentada. Para instalar o actualizar, usará el cliente de Epic, salvo que una fuente oficial documente otra vía.

## 4. GOG

- La documentación de GOG Galaxy para desarrolladores (https://docs.gog.com/, consultada 2026-12-26) describe el SDK para desarrolladores de juegos (funciones online opcionales), el portal de desarrolladores y las herramientas de publicación.
- **No se encontró** en esa documentación una API pública documentada para que una aplicación de terceros lea la biblioteca de un usuario o descargue sus juegos. Esto **no** demuestra que no exista. Se marca como **pendiente de verificación**.
- **Pendiente:** si existe una vía oficial para leer la biblioteca, autenticar al usuario y obtener instaladores (los juegos DRM-free aparentemente están disponibles en GOG, pero el mecanismo debe verificarse antes de usarlo).

## 5. Motor de descargas: limitaciones generales

Estas afirmaciones son **decisiones confirmadas del usuario** y reglas de la constitución (§4), no hallazgos de una fuente externa:

- Solo fuentes oficiales o archivos autorizados.
- Sin elusión de DRM, autenticación ni restricciones comerciales.
- Cuando una plataforma exige su cliente, se usa el cliente.
- EXE y MSI: informar procedencia, verificar integridad y firma cuando sea posible, pedir autorización antes de ejecutar, nunca ejecutar en silencio por defecto.

Puntos pendientes de investigación técnica (fuentes a consultar antes de la spec 009):

- Soporte HTTP Range y reanudación en `HttpClient`: documentación de .NET.
- Verificación de integridad (hash) y firma Authenticode: documentación de Windows y de .NET.
- Extracción segura de ZIP y 7z: validar rutas (zip-slip), límites de tamaño y compresión. Licencia del componente 7z: **requiere validación profesional** (P-003).

## 6. Riesgos

- Steam y Epic no permiten, según lo verificado, que un tercero descargue sus juegos. El motor propio no cubre estas plataformas. Esto debe reflejarse en la interfaz como capacidad no compatible o que requiere el cliente oficial.
- Dependencia de la visibilidad del perfil de Steam para la biblioteca.
- Cambios de las plataformas en sus APIs. Debe aislarse cada integración en su módulo.

## 7. Próximos pasos de investigación (requiere autorización)

1. Confirmar la documentación oficial de Epic Games Store y su acceso a bibliotecas y lanzamiento.
2. Confirmar la existencia y condiciones de cualquier API pública de GOG para bibliotecas e instaladores.
3. Investigar detección de instalaciones de Steam y Epic con fuentes oficiales.
4. Investigar la seguridad de extracción de archivos y la verificación de integridad.
5. Investigar Windows Process APIs y Known Folders para las specs 008 y 013.

## 8. Fuentes consultadas

1. Steamworks Documentation — IPlayerService Interface. https://partner.steamgames.com/doc/webapi/IPlayerService (consultada 2026-12-26).
2. Steamworks Documentation — Web API Overview. https://partner.steamgames.com/doc/webapi_overview (listada en la página anterior; no consultada en detalle).
3. GOG Developer Docs — GOG GALAXY documentation. https://docs.gog.com/ (consultada 2026-12-26).
4. Epic Games Developer — Epic Games Store overview. https://dev.epicgames.com/docs/epic-games-store/overview (error 404 en la consulta de 2026-12-26).
