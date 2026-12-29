# Constitución de GAME HUB

Principios innegociables del proyecto. Solo el usuario puede modificar este documento. Los agentes no lo editan (ver `AGENTS.md`, sección 3.1).

## 1. Identidad

1. GAME HUB es un launcher y gestor universal de videojuegos para **Windows exclusivamente**.
2. El producto es **local-first**: la información local funciona sin conexión.
3. La prioridad de calidad es: integridad de datos, seguridad, calidad de integraciones, experiencia de usuario, mantenibilidad, rendimiento y extensibilidad.

## 2. Datos y privacidad

4. **Sin telemetría.** GAME HUB no envía estadísticas de uso ni datos de sesiones a servidores.
5. Los datos residen en SQLite local. No se sincronizan copiando el archivo de base de datos entre equipos; la sincronización futura usará registros de cambios con resolución explícita de conflictos.
6. Ninguna eliminación de datos del usuario (biblioteca, estadísticas, partidas guardadas, logs) se ejecuta sin autorización explícita. Excepción autorizada por el usuario el 2026-12-26: la rotación automática de los registros técnicos de la aplicación, cuando superen el límite de tamaño configurado. Esta excepción no cubre los paquetes de diagnóstico exportados por el usuario, las copias de configuración dañada ni ningún otro dato del usuario.
7. Las partidas guardadas nunca se eliminan al desinstalar un juego sin autorización explícita.
8. Los logs son locales. La exportación de diagnósticos es manual y no incluye credenciales.

## 3. Credenciales y cuentas

9. No se almacenan contraseñas de tiendas.
10. Las claves de API y tokens se guardan solo mediante Windows Credential Manager o DPAPI.
11. Ningún secreto se escribe en el repositorio, en logs, en ejemplos o en informes.

## 4. Integraciones y distribución de juegos

12. El motor propio de descargas solo obtiene juegos desde fuentes oficiales o archivos autorizados.
13. GAME HUB no elude DRM, autenticación, restricciones comerciales ni mecanismos de distribución.
14. Cuando una plataforma exija su cliente oficial, GAME HUB utiliza ese cliente.
15. Los instaladores EXE y MSI no se ejecutan sin autorización explícita del usuario. Nunca se ejecutan en silencio por defecto.
16. Las capacidades de cada plataforma se declaran como: compatible, parcialmente compatible, no compatible o pendiente de verificación. No se afirma una capacidad sin fuente oficial verificada.

## 5. Interfaz y comportamiento

17. Abrir la ficha de un juego nunca inicia el juego.
18. La interfaz es en español; la arquitectura permite futuras traducciones.
19. La identidad visual es fija (Gaming Premium Oscuro). No hay selector de temas.
20. Las recomendaciones explican su razonamiento y no excluyen juegos por falta de metadatos.

## 6. Ingeniería

21. Monolito modular: una sola aplicación instalable. No se usan microservicios.
22. Ninguna funcionalidad se implementa sin especificación aprobada y plan técnico aprobado.
23. Las operaciones críticas (estado de descargas, migraciones, copias de partidas) usan transacciones o mecanismos de recuperación.
24. Ninguna cifra de rendimiento se declara cumplida sin medición registrada.

## 7. Gobierno del proyecto

25. Las decisiones confirmadas no se reinterpretan. Un cambio requiere aprobación explícita del usuario.
26. Los agentes no aprueban especificaciones, planes ni decisiones.
27. No se ejecutan operaciones Git que modifiquen el repositorio sin autorización explícita.

## 8. Prohibiciones duras

Estas prohibiciones no pueden levantarse con una autorización general:

- Eludir DRM o autenticación de plataformas.
- Almacenar contraseñas de tiendas o credenciales en texto plano.
- Ejecutar instaladores de terceros en silencio por defecto.
- Eliminar partidas guardadas sin autorización explícita.
- Enviar datos de uso o telemetría a servidores.
- Ejecutar `git push`, `git pull`, `git merge`, `git rebase`, `git reset` o `git clean`, ni operaciones remotas, sin autorización explícita en esa sesión.
- Modificar archivos protegidos o configuración global del sistema o de OpenCode sin autorización explícita.
