# SPEC-002 — Base de datos

| Campo | Valor |
|---|---|
| Estado | Aprobada (revisada y aprobada de nuevo el 2026-12-31, Q-03) |
| Nivel de trabajo | C |
| Fecha de creación | 2026-12-30 |
| Última revisión | 2026-12-31 |
| Aprobada por el usuario | Sí, 2026-12-30 (incluye confirmación explícita de PQ-03); revisión Q-03 aprobada el 2026-12-31 |
| Plan técnico | Aprobado (2026-12-31), ver `plan.md` |
| Dependencias | SPEC-001 |

## 1. Objetivo

GAME HUB necesita un almacén local fiable para conservar la biblioteca, las instalaciones, las sesiones, las estadísticas, las descargas, las preferencias de recomendaciones y los metadatos de las partidas guardadas entre ejecuciones y actualizaciones. Esta especificación define cómo se crea, versiona, protege, migra y recupera esa base de datos para garantizar integridad, funcionamiento sin conexión y conservación de los datos del usuario. El esquema concreto de cada módulo se define en su especificación; aquí se fijan las reglas comunes.

## 2. Alcance

- Creación y apertura de una base de datos local en la carpeta de datos definida en SPEC-001.
- Control de la versión de esquema de la base de datos.
- Migraciones automáticas y seguras entre versiones de la aplicación, con copia previa.
- Comportamiento ante corrupción, versión futura, versiones no reconocidas, bloqueos, falta de permisos y fallos de escritura.
- Atomicidad de operaciones y recuperación tras cierres inesperados.
- Reglas comunes del modelo de datos: identificadores estables, fechas en UTC, duraciones en segundos enteros, integridad referencial, procedencia de datos externos y separación de imágenes.
- Custodia de credenciales mediante los mecanismos protegidos de Windows.
- Rendimiento con bibliotecas de al menos 5.000 juegos.
- Registro técnico local de los fallos de la base de datos, sin secretos.

## 3. Exclusiones

- El esquema detallado, las entidades y las reglas de negocio propias de cada módulo (biblioteca, descargas, seguimiento de sesiones, estadísticas, recomendaciones y partidas guardadas).
- El cifrado completo del archivo de base de datos en el MVP, confirmado por el usuario el 2026-12-30 (PQ-03). La protección se apoya en los permisos del perfil de usuario de Windows y los secretos se guardan fuera de la base de datos.
- Las copias de seguridad de partidas guardadas (SPEC-013) y las copias de configuración dañada (SPEC-001).
- El almacenamiento de contraseñas de tiendas o servicios: no se almacenan.
- Sincronización entre equipos, nube y telemetría.
- La exportación de diagnósticos y el formato del registro técnico (SPEC-001).
- La eliminación automática de datos del usuario, copias de seguridad o bases de datos dañadas.
- La interfaz detallada de cada módulo que consume la base de datos.

## 4. Actores

- **Usuario:** propietario de los datos y de las decisiones de conservación y restauración.
- **GAME HUB:** sistema que crea, abre, migra, protege y consulta la base de datos local.
- **Windows:** sistema de archivos, permisos del perfil de usuario, Windows Credential Manager y DPAPI.

## 5. Requisitos funcionales

- **RF-01 Ubicación y creación.** El sistema crea y usa una única base de datos local por usuario de Windows dentro de la carpeta de datos definida en SPEC-001. Si la carpeta de datos no está disponible o no es escribible, el sistema no crea ni modifica archivos de base de datos. Si la base existe, es legible, está íntegra y tiene la versión de esquema admitida, se abre en modo de solo lectura y se muestran sus datos. Si tiene una versión anterior que requiere migración, no se abre en solo lectura: se avisa de que hace falta escritura para migrar y se ofrecen reintentar o cerrar, sin abrir la ventana principal. Si tiene una versión posterior o está dañada, se aplican RF-04 y RF-07/RF-08 sin escribir nada. Si la base no existe o no es legible, no se crea y la aplicación mantiene el aviso y el modo de solo lectura de SPEC-001.
- **RF-02 Control de versión.** La base de datos conserva la versión de esquema con la que fue creada o migrada. Al abrirla, el sistema clasifica la situación en uno de estos casos:
  1. Versión igual a la admitida: apertura normal (RF-02).
  2. Versión anterior con migración disponible: migración (RF-03).
  3. Versión posterior a la admitida: versión futura (RF-04).
  4. Versión anterior sin migración disponible, versión no reconocida, formato desconocido o contenido no interpretable por el formato: corrupción o formato desconocido (RF-07). Los problemas de permisos de lectura o de bloqueo se rigen por RF-12.
- **RF-03 Migración desde una versión anterior.** Si la versión almacenada es anterior a la admitida y existe migración disponible, el sistema crea una copia de seguridad íntegra antes de modificar nada, aplica las migraciones pendientes en orden y actualiza la versión almacenada solo cuando todas terminan correctamente. Las migraciones conservan todos los datos existentes; si una migración no puede conservarlos, se detiene sin modificar la base de datos.
- **RF-04 Versión futura.** Si la versión almacenada es posterior a la admitida (base de datos creada por una versión más reciente de GAME HUB), el sistema no modifica la base de datos ni sus copias, muestra un aviso comprensible indicando que hace falta una versión más reciente de la aplicación y no abre la ventana principal.
- **RF-05 Fallo de migración.** Si una migración falla o se interrumpe, la base de datos queda en su estado anterior completo, se conserva la copia previa y el sistema muestra un aviso comprensible con las opciones de reintentar y cerrar, sin abrir la ventana principal. El siguiente arranque vuelve a intentar la migración desde el estado anterior.
- **RF-06 Copias previas a migraciones.** Cada copia previa a una migración se guarda en una subcarpeta dedicada dentro de la carpeta de datos. Las copias no se eliminan ni se sobrescriben automáticamente. Si la copia no puede crearse correctamente, la migración no se inicia y la base de datos queda intacta. Una copia incompleta o interrumpida se conserva como copia no válida, no se ofrece para restaurar y no impide crear una copia nueva con un nombre distinto.
- **RF-07 Corrupción o formato desconocido al abrir.** Si al abrir la base de datos el sistema detecta corrupción, un archivo truncado, un formato o una versión desconocidos o una versión anterior sin migración disponible, no borra, sobrescribe ni recrea la base de datos en silencio. Conserva el archivo dañado y las copias existentes, muestra un aviso comprensible y no abre la ventana principal con datos incompletos.
- **RF-08 Recuperación de una base dañada.** Si la base de datos está dañada:
  - **Con copia válida:** se define copia válida como la que está completa, puede abrirse, supera la comprobación de integridad y tiene una versión de esquema reconocida por la aplicación instalada (actual o anterior con migración disponible). El sistema ofrece restaurar la copia válida más reciente. La confirmación indica la antigüedad de la copia, que los datos actuales se reemplazarán y que los datos posteriores a la copia pueden perderse, y que el archivo dañado se conservará como copia. Si el usuario confirma, el sistema guarda primero el archivo dañado como una copia identificable, restaura la copia de forma atómica o recuperable y comprueba el resultado. Si la restauración procede de una versión anterior, se aplica después el flujo normal de apertura y migración de RF-02/RF-03.
  - **Fallo de la restauración:** si no puede guardarse la copia del archivo dañado, la restauración se aborta sin tocar la base activa. Si la restauración se interrumpe o falla, se conservan siempre la copia válida y el archivo dañado, la base activa no queda en un estado parcial y el siguiente arranque permite reintentar.
  - **Sin copia válida:** si no existe ninguna copia válida, el sistema conserva el archivo dañado y todas las copias, y ofrece crear una base de datos nueva vacía solo con confirmación explícita del usuario. Antes de sustituir la base activa guarda el archivo dañado como copia identificable; si no puede guardarlo, aborta sin sustituir nada. Nunca crea una base vacía automáticamente y nunca elimina el archivo dañado ni las copias.
- **RF-09 Base de datos ausente.** Si la base de datos no existe pero hay copias de seguridad de la propia base de datos en la carpeta de datos:
  - Si hay al menos una copia válida, el sistema no crea una base de datos vacía en silencio: avisa y ofrece restaurar la copia válida más reciente o crear una base de datos nueva vacía, ambas con confirmación explícita.
  - Si hay copias pero ninguna es válida, el sistema lo avisa, conserva todas las copias y ofrece crear una base de datos nueva vacía con confirmación explícita, sin creación silenciosa.
  - Si no hay copias, crea una base de datos vacía en la primera apertura normal. La creación inicial de la base vacía es atómica o recuperable; si se interrumpe y deja un archivo incompleto sin datos confirmados, se trata como base dañada según RF-07/RF-08.
- **RF-10 Atomicidad y recuperación.** Toda operación que modifique varios datos como una unidad se confirma completa o no se aplica. Un fallo, una cancelación o un cierre inesperado no deja estados parciales ni corrompe los datos confirmados; al reiniciar, la base de datos es utilizable y conserva las operaciones confirmadas.
- **RF-11 Concurrencia.** Las lecturas y escrituras procedentes de la interfaz y de tareas en segundo plano no producen pérdida de datos ni estados inconsistentes. Las lecturas devuelven datos confirmados; las escrituras en conflicto esperan como máximo 5 segundos o fallan con un aviso comprensible sin corromper la base de datos.
- **RF-12 Bloqueo o falta de acceso.** Si la base de datos está bloqueada por otro proceso o no puede abrirse al arrancar por falta de permisos de lectura, el sistema espera como máximo 5 segundos. Si sigue sin poder abrirse, muestra un aviso comprensible con las opciones de reintentar o cerrar y no abre la ventana principal con datos incompletos. Si puede abrirse en solo lectura, se aplica RF-01. Durante el uso normal, una operación bloqueada espera como máximo 5 segundos y, si no se libera, falla con un aviso comprensible sin forzar la escritura.
- **RF-13 Fallos de escritura.** Si falta espacio, permisos o falla el disco durante una escritura, la operación se cancela completa, se conserva el estado anterior y se avisa al usuario. No se pierde ni se corrompe la base de datos.
- **RF-14 Reglas comunes del modelo de datos.** Los datos persistidos usan identificadores únicos y estables, independientes de rutas o nombres visibles; las fechas se guardan en UTC y las duraciones en segundos enteros; las referencias entre datos respetan la integridad referencial; las estadísticas externas de plataformas se guardan separadas de las sesiones locales y con su procedencia; las imágenes no se almacenan como datos binarios en la base de datos, sino como archivos de caché local referenciados desde ella.
- **RF-15 Credenciales.** El sistema no almacena contraseñas de tiendas. Las claves de API y los tokens se guardan únicamente mediante Windows Credential Manager o DPAPI; la base de datos solo guarda, si hace falta, un identificador no secreto. Los secretos no se escriben en la base de datos, sus copias, el registro técnico, la configuración, los diagnósticos ni los mensajes de error. Si un secreto no puede leerse o descifrarse (por ejemplo, otro usuario o equipo), se trata como no configurado y se pide al usuario que lo vuelva a introducir; nunca se usa texto plano como respaldo.
- **RF-16 Sin eliminación automática.** Ninguna operación de esta especificación elimina automáticamente datos del usuario, copias de seguridad ni el archivo dañado. Cualquier sustitución de la base activa (restauración de una copia o creación de una base nueva sobre una dañada) guarda antes el archivo dañado como una copia identificable y se aborta si no puede guardarse. Las eliminaciones solicitadas por el usuario corresponden a las funcionalidades que las ofrecen y requieren confirmación explícita.
- **RF-17 Registro de fallos.** Los fallos de apertura, migración, integridad, bloqueo o recuperación se registran en el registro técnico local cuando sea escribible, sin secretos, sin contenido de la base de datos, sin rutas absolutas que incluyan el nombre de la cuenta de Windows y sin datos personales; solo incluye código de evento y detalle técnico no sensible según las convenciones de SPEC-001. Si el registro no es escribible, se aplica el comportamiento de SPEC-001.
- **RF-18 Fallo de integridad durante el uso.** Si el sistema detecta un fallo de integridad después de abrir la base de datos, detiene las escrituras, muestra un aviso comprensible, conserva el archivo y las copias sin eliminarlos y ofrece la recuperación de RF-08. No continúa escribiendo sobre datos posiblemente corruptos.

## 6. Requisitos no funcionales

- **RNF-01 Capacidad.** La base de datos soporta al menos 5.000 juegos con sus datos asociados (mínimo confirmado en `docs/product/product-definition.md`). El límite superior de tamaño de biblioteca sigue pendiente de decisión (P-006).
- **RNF-02 Rendimiento de consultas.** Con al menos 5.000 juegos y sus datos asociados en el equipo de referencia de SPEC-001 (RNF-01), las búsquedas y filtros locales sobre la base de datos responden en menos de 300 ms. El plan define el conjunto representativo de búsquedas y filtros y el protocolo de medición; el resultado se mide y se registra y no se declara cumplido sin medición.
- **RNF-03 Interfaz.** Las operaciones de base de datos no bloquean el hilo de interfaz más de 100 ms en el equipo de referencia. La preparación inicial, la apertura y las migraciones se completan antes de abrir la ventana principal y muestran un indicador de carga mientras duran; las operaciones posteriores a la apertura se ejecutan sin bloquear la interfaz y las secciones implicadas muestran su estado de carga.
- **RNF-04 Sin red.** Todas las operaciones de la base de datos son locales; no se abre ninguna conexión de red y todo funciona sin conexión.
- **RNF-05 Privacidad.** La base de datos no envía datos fuera del equipo. Los archivos de la base de datos y sus copias heredan los permisos del perfil de usuario de Windows y la aplicación no crea permisos especiales, no los modifica y no eleva privilegios (coherente con RNF-06 de SPEC-001).
- **RNF-06 Textos.** Los avisos y mensajes de esta especificación están en español, salen del conjunto centralizado de textos de SPEC-001 y no muestran nombres técnicos de excepciones ni detalles internos incomprensibles.

## 7. Casos de uso y flujos principales

### Secuencia de arranque de la base de datos

1. Antes de abrir la ventana principal, el sistema comprueba la carpeta de datos y abre o prepara la base de datos. Mientras dura, muestra un indicador de carga con texto claro.
2. Según el resultado, aplica el flujo correspondiente: creación inicial (CU-01), apertura normal (CU-02), migración (CU-03), versión futura (CU-04), recuperación (CU-05) o solo lectura (RF-01).
3. Si el resultado es correcto, abre la ventana principal. Si es un error de apertura, migración, versión futura, formato desconocido o bloqueo, muestra el aviso correspondiente en lugar de la ventana principal, con las acciones definidas en cada caso.
4. Con la ventana principal abierta, las operaciones de base de datos se ejecutan sin bloquear la interfaz.

### CU-01 — Primera apertura

1. La carpeta de datos existe y es escribible; no existe base de datos ni copias previas.
2. El sistema crea de forma atómica o recuperable una base de datos vacía con la versión de esquema actual.
3. La aplicación continúa el arranque normal.

### CU-02 — Apertura con la versión actual

1. El sistema abre la base de datos y comprueba su legibilidad y coherencia.
2. Si la versión coincide con la admitida, la aplicación continúa el arranque normal con los datos existentes.

### CU-03 — Migración desde una versión anterior

1. El sistema detecta una versión de esquema anterior con migración disponible.
2. Crea una copia de seguridad completa y comprueba que se creó correctamente.
3. Aplica las migraciones pendientes en orden como una unidad.
4. Deja almacenada la versión de esquema admitida solo si todas terminan bien.
5. La aplicación continúa el arranque normal con los datos migrados.

### CU-04 — Apertura con una versión más reciente

1. El sistema detecta que la base de datos pertenece a una versión de esquema posterior a la admitida.
2. No modifica la base de datos ni sus copias.
3. Muestra un aviso comprensible y no abre la ventana principal.

### CU-05 — Recuperación de una base de datos dañada

1. El sistema detecta que la base de datos está dañada, no puede abrirse o tiene un formato no reconocido.
2. Conserva el archivo dañado y las copias existentes y muestra el problema.
3. Si hay una copia válida, ofrece restaurar la más reciente. La confirmación informa de la antigüedad de la copia, de que los datos actuales se reemplazarán, de que los datos posteriores pueden perderse y de que el archivo dañado se conservará como copia.
4. Si el usuario confirma, guarda primero el archivo dañado como copia identificable, restaura la copia de forma atómica o recuperable y comprueba el resultado. Si la copia restaurada es de una versión anterior, se aplica después el flujo normal de migración.
5. Si no hay copia válida, ofrece crear una base de datos nueva vacía con confirmación explícita. Si el usuario confirma, guarda antes el archivo dañado como copia identificable, conserva todas las copias y crea la base nueva; si no puede guardar el archivo dañado o el usuario no confirma, cierra sin modificar nada.

### CU-06 — Fallo de escritura o bloqueo

1. El usuario o un módulo inicia una operación de escritura.
2. La operación falla por falta de espacio, permisos, error de disco o bloqueo de más de 5 segundos.
3. La operación no se aplica, el estado anterior queda intacto y el sistema muestra un aviso comprensible.
4. El usuario puede reintentar cuando desaparezca la causa.

### CU-07 — Guardar y leer una credencial

1. Un módulo necesita guardar una clave de API o un token.
2. El sistema lo guarda en Windows Credential Manager o mediante DPAPI; la base de datos no recibe el secreto.
3. Si más adelante el secreto no puede leerse o descifrarse, el sistema lo trata como no configurado y pide al usuario que lo vuelva a introducir.

## 8. Casos de error

| Caso | Comportamiento esperado para el usuario |
|---|---|
| Carpeta de datos ausente o no escribible | No se crea ni modifica la base de datos; si existe y es legible se abre en solo lectura mostrando datos; si no existe o no es legible, no se crea y se mantiene el aviso y el modo de solo lectura de SPEC-001 |
| Fallo al crear la copia previa a una migración | La migración no se inicia, la base queda intacta y se muestra un aviso con opciones de reintentar o cerrar; no se abre la ventana principal |
| Migración fallida o interrumpida | La base de datos queda en el estado anterior, se conserva la copia previa y se ofrece reintentar o cerrar; no se abre la ventana principal y el siguiente arranque reintenta |
| Base de datos de una versión más reciente | No se modifica nada; se avisa de que hace falta una versión más reciente de GAME HUB y no se abre la ventana principal |
| Versión anterior sin migración disponible o formato no reconocido | Se trata como formato desconocido: se conserva el archivo y las copias, se avisa y no se abre la ventana principal con datos incompletos |
| Base de datos dañada o truncada | Se conserva el archivo dañado; se ofrece restaurar la copia válida más reciente con confirmación o, si no hay copia válida, crear una base nueva con confirmación explícita |
| Restauración fallida o interrumpida | Se conservan la copia válida y el archivo dañado; la base activa no queda parcial y se puede reintentar en el siguiente arranque |
| Base de datos ausente con copias válidas | Se ofrece restaurar la copia válida más reciente o crear una base vacía, con confirmación explícita |
| Base de datos ausente con copias no válidas | Se avisa, se conservan todas las copias y se ofrece crear una base vacía con confirmación explícita |
| Disco lleno, falta de permisos o error de disco | La operación se cancela completa, se conserva el estado anterior y se muestra un aviso |
| Base de datos bloqueada por otro proceso o sin permiso de lectura al arrancar | Espera máxima de 5 segundos; si no se libera, aviso con reintentar o cerrar y no se abre la ventana principal con datos incompletos |
| Fallo de integridad durante el uso | Se detienen las escrituras, se avisa, se conservan archivo y copias y se ofrece la recuperación de RF-08 |
| Credencial ilegible o no descifrable | Se trata como no configurada y se pide volver a introducirla; no se usa texto plano |
| Fallo del registro técnico | Se aplica SPEC-001: el fallo no se escribe en disco y se avisa en la barra superior |

## 9. Casos límite

| Caso | Comportamiento esperado |
|---|---|
| Cierre inesperado durante una operación de escritura | La operación no confirmada puede perderse, pero no deja estados parciales; los datos confirmados se conservan |
| Cierre inesperado durante una migración | La base de datos queda en la versión anterior completa; el siguiente arranque reintenta la migración |
| Cierre inesperado durante la creación inicial de la base vacía | El archivo incompleto se conserva como dañado; se avisa y se ofrece crear una base nueva con confirmación explícita |
| Interrupción durante la creación de una copia previa | La copia parcial se conserva como no válida, no se ofrece para restaurar y no impide crear otra copia con nombre distinto |
| Varias copias de seguridad previas | Se conservan todas; la restauración propone la copia válida más reciente |
| Copia de seguridad dañada o incompleta | No se ofrece como válida; se busca la siguiente copia válida sin borrar ninguna; si ninguna es válida, se ofrece crear una base nueva con confirmación |
| Restauración de una copia con versión anterior | Tras restaurar se aplica el flujo normal de apertura y migración, con copia previa si hay migración pendiente |
| Archivo de base de datos de tamaño cero | Se trata como dañado; no se sobrescribe ni se crea una base vacía automáticamente |
| Base de datos nueva sin datos | La aplicación arranca normal; cada módulo muestra su estado vacío |
| Ruta de la carpeta de datos con acentos o eñe | La base de datos funciona igual que en una ruta ASCII (coherente con CA-17 de SPEC-001) |
| Usuario cambia de cuenta de Windows | Cada usuario tiene su propia carpeta de datos y su propia base de datos; no se comparten archivos entre cuentas |
| Aplicación más antigua abre una base de datos migrada por una más nueva | Se aplica RF-04: no se modifica nada |
| Carpeta de datos no escribible con base legible existente | La base se abre en solo lectura y se muestran datos; no se crea ni modifica ningún archivo |

## 10. Estados de la interfaz

- **Cargando:** antes de abrir la ventana principal, la preparación inicial, la apertura y las migraciones muestran un indicador de carga con texto claro y no permiten operaciones sobre datos incompletos. Con la ventana principal abierta, las secciones implicadas muestran su propio estado de carga durante las operaciones.
- **Error:** los errores de apertura, migración, corrupción, versión futura o bloqueo se muestran con texto comprensible y, cuando corresponde, con acciones explícitas como «Reintentar», «Restaurar copia», «Crear base nueva» o «Cerrar».
- **Solo lectura:** si la carpeta de datos no es escribible, la aplicación no crea archivos; si la base es legible, muestra sus datos en solo lectura y las operaciones de persistencia se deshabilitan o rechazan con un mensaje claro.
- **Vacío:** una base de datos nueva no muestra errores; cada módulo presenta su propio estado vacío.
- **Sin conexión:** no hay un estado específico; todo funciona sin red.

## 11. Seguridad y privacidad

- **Datos personales:** la base de datos almacena los datos del usuario (biblioteca, sesiones, estadísticas, descargas, recomendaciones, partidas guardadas) solo en el equipo local. No se envía nada a servidores ni se registra telemetría.
- **Credenciales:** no se guardan contraseñas de tiendas. Las claves de API y los tokens se guardan únicamente mediante Windows Credential Manager o DPAPI y nunca en la base de datos, copias, registros o diagnósticos.
- **Cifrado:** en el MVP no se cifra el archivo completo de la base de datos; se apoya en los permisos del perfil de usuario de Windows y en el cifrado del sistema si el usuario lo tiene activado. Decisión confirmada explícitamente por el usuario el 2026-12-30 (PQ-03). La limitación debe quedar visible en la documentación de privacidad cuando exista.
- **Permisos:** la base de datos y sus copias heredan los permisos del perfil de usuario; la aplicación no eleva privilegios ni modifica permisos.
- **Acciones destructivas:** restaurar una copia requiere confirmación explícita, informa de que los datos actuales se reemplazarán y guarda antes el archivo dañado como copia identificable. No se elimina automáticamente ningún dato del usuario ni copia de seguridad.
- **Registro y diagnósticos:** los fallos se registran sin secretos, sin contenido de la base de datos, sin rutas absolutas que incluyan el nombre de la cuenta de Windows y sin datos personales; no se incluye contenido de la base de datos en el registro técnico.

## 12. Dependencias

- **SPEC-001:** carpeta de datos, modo de solo lectura, configuración, registro técnico, textos centralizados, instancia única y avisos de error.
- **Decisiones confirmadas:** D-002 (SQLite con EF Core), D-004 (local-first, sin telemetría), D-005 (sin elusión de DRM), D-012 (interfaz en español); PQ-03 (no cifrado completo de la base de datos en el MVP, confirmada el 2026-12-30); constitución §2 y §3.
- **Preguntas abiertas:** solo P-006 (límite superior del tamaño de biblioteca, afecta a pruebas de capacidad; no bloquea). P-005 quedó confirmada el 2026-12-31 (EF Core 10.0.16).
- **Dependencias futuras:** los módulos de biblioteca, descargas, sesiones, estadísticas, recomendaciones y partidas guardadas añaden sus datos sobre las reglas de esta especificación; SPEC-006 usará la custodia de credenciales definida en RF-15.

## 13. Criterios de aceptación

| ID | Criterio | Requisito | Verificación prevista |
|---|---|---|---|
| CA-01 | WHEN no existe base de datos ni copias previas y la carpeta de datos es escribible, THE SYSTEM SHALL crear una base de datos vacía con la versión de esquema actual dentro de la carpeta de datos. | RF-01, RF-09 | Prueba de integración con carpeta temporal |
| CA-02 | WHEN la aplicación abre una base de datos con la versión de esquema admitida, THE SYSTEM SHALL reutilizar los datos existentes sin modificarlos. | RF-02 | Prueba de integración |
| CA-03 | WHEN la base de datos tiene una versión de esquema anterior con migración disponible, THE SYSTEM SHALL crear una copia previa, migrar de forma atómica conservando los datos y dejar almacenada la versión admitida solo si todo termina correctamente. | RF-02, RF-03 | Prueba de integración con dos versiones de esquema |
| CA-04 | IF la creación de la copia previa a una migración falla, THEN THE SYSTEM SHALL no iniciar la migración, dejar la base intacta y no abrir la ventana principal, ofreciendo reintentar o cerrar. | RF-03, RF-06 | Prueba de integración con fallo simulado de copia |
| CA-05 | IF una migración falla o se interrumpe, THEN THE SYSTEM SHALL dejar la base en el estado anterior, conservar la copia previa, no abrir la ventana principal y reintentar la migración en el siguiente arranque. | RF-03, RF-05 | Prueba de integración con fallo simulado y segundo arranque |
| CA-06 | IF la base de datos tiene una versión posterior a la admitida, THEN THE SYSTEM SHALL no modificar ningún archivo y mostrar un aviso comprensible sin abrir la ventana principal. | RF-04 | Prueba de integración |
| CA-07 | WHEN la base de datos está dañada, truncada, tiene un formato o versión desconocidos o una versión anterior sin migración disponible, IF el usuario no confirma una restauración o creación nueva, THEN THE SYSTEM SHALL conservar el archivo dañado y todas las copias y no crear ni sobrescribir una base de datos vacía. | RF-02, RF-07 | Prueba de integración con archivo corrupto, versión desconocida y versión antigua sin migración |
| CA-08 | WHEN existe una copia válida y el usuario confirma restaurarla, THE SYSTEM SHALL mostrar en la confirmación la antigüedad de la copia y que los datos actuales se reemplazarán, guardar antes el archivo dañado como copia identificable, restaurar de forma atómica o recuperable y comprobar el resultado. | RF-08 | Prueba de integración y verificación de textos de confirmación |
| CA-09 | IF la copia del archivo dañado no puede guardarse o la restauración se interrumpe, THEN THE SYSTEM SHALL abortar o dejar la base activa sin estado parcial, conservar la copia válida y el archivo dañado, y permitir reintentar en el siguiente arranque. | RF-08, RF-10 | Prueba de integración con fallo simulado durante la restauración |
| CA-10 | WHEN la base está dañada y no hay ninguna copia válida, THE SYSTEM SHALL conservar el archivo dañado y todas las copias y ofrecer crear una base nueva vacía solo con confirmación explícita; si se confirma, guarda antes el archivo dañado como copia identificable y aborta si no puede guardarlo. | RF-08, RF-16 | Prueba de integración |
| CA-11 | WHEN hay copias de seguridad, THE SYSTEM SHALL considerar válida solo la completa, abrible, íntegra y con versión reconocida; no ofrecer copias dañadas o incompletas; conservar todas las copias y, si ninguna es válida, ofrecer crear una base nueva con confirmación explícita. | RF-06, RF-08 | Prueba de integración con copias válidas, dañadas y parciales |
| CA-12 | WHEN la base no existe y hay copias, THE SYSTEM SHALL ofrecer restaurar la copia válida más reciente o crear una base nueva vacía con confirmación explícita; si hay copias no válidas, avisar y conservar todas; si no hay copias, crear la base vacía y, si la creación inicial se interrumpe, conservarla como dañada y aplicar RF-07/RF-08. | RF-08, RF-09 | Pruebas de integración de base ausente con y sin copias y de creación inicial interrumpida |
| CA-13 | IF una operación se interrumpe o falla, THEN THE SYSTEM SHALL no dejar estados parciales y conservar los datos confirmados. | RF-10, RF-13 | Prueba de integración con fallo simulado y cancelación |
| CA-14 | WHEN la aplicación se cierra de forma inesperada, THE SYSTEM SHALL recuperar una base de datos coherente con las operaciones confirmadas. | RF-10 | Prueba de proceso con terminación forzada |
| CA-15 | WHILE hay lecturas y escrituras concurrentes, THE SYSTEM SHALL no perder datos ni producir inconsistencias, y las escrituras en conflicto esperan como máximo 5 segundos o fallan con aviso. | RF-11 | Prueba de concurrencia y de conflicto de escritura |
| CA-16 | IF la base está bloqueada por otro proceso o sin permiso de lectura al arrancar y no se libera en 5 segundos, THEN THE SYSTEM SHALL mostrar un aviso con reintentar o cerrar y no abrir la ventana principal con datos incompletos; durante el uso, una operación bloqueada falla con aviso tras 5 segundos sin corromper datos. | RF-12 | Pruebas de integración con bloqueo simulado al arrancar y en ejecución |
| CA-17 | IF falta espacio o permisos al escribir, THEN THE SYSTEM SHALL cancelar la operación completa, conservar el estado anterior y avisar. | RF-13 | Prueba de integración con fallo simulado |
| CA-18 | WHEN la carpeta de datos no es escribible, THE SYSTEM SHALL no crear ni modificar la base de datos; si la base existe, es legible, está íntegra y tiene la versión admitida, se abre en solo lectura y muestra sus datos; si tiene una versión anterior que requiere migración, avisa y ofrece reintentar o cerrar sin abrir la ventana principal; si no existe o no es legible, no se crea y se mantiene el aviso y el modo de solo lectura de SPEC-001. | RF-01, RF-12 | Pruebas de integración con carpeta no escribible con y sin base, y con versión anterior que requiere migración |
| CA-19 | THE SYSTEM SHALL persistir identificadores únicos y estables independientes de rutas o nombres, fechas en UTC, duraciones en segundos enteros, integridad referencial, procedencia separada de estadísticas externas e imágenes como archivos de caché local referenciados, no como datos binarios en la base. | RF-14 | Pruebas de esquema y persistencia |
| CA-20 | THE SYSTEM SHALL no escribir credenciales en la base de datos, copias, registro técnico ni diagnósticos; las claves y tokens se guardan solo con Windows Credential Manager o DPAPI. | RF-15 | Pruebas con secretos ficticios y revisión de código |
| CA-21 | WHEN una credencial no puede descifrarse o no existe, THE SYSTEM SHALL tratarla como no configurada y pedir al usuario que la vuelva a introducir, sin usar texto plano. | RF-15 | Prueba unitaria e integración |
| CA-22 | THE SYSTEM SHALL no eliminar automáticamente bases de datos ni copias de seguridad; al restaurar, conserva el archivo dañado como copia identificable antes de sustituir la base activa. | RF-16 | Revisión de código y pruebas de restauración |
| CA-23 | WHEN se produce un fallo de apertura, migración, integridad, bloqueo o recuperación, THE SYSTEM SHALL registrarlo sin secretos, sin contenido de la base, sin rutas absolutas con el nombre de cuenta ni datos personales; si el registro no es escribible, THE SYSTEM SHALL aplicar SPEC-001. | RF-17 | Pruebas con secretos ficticios y registro no escribible |
| CA-24 | IF se detecta un fallo de integridad después de abrir la base de datos, THEN THE SYSTEM SHALL detener las escrituras, avisar, conservar archivo y copias y ofrecer la recuperación de RF-08. | RF-18, RF-08 | Prueba de integración con fallo de integridad en ejecución |
| CA-25 | WHEN existe una base con al menos 5.000 juegos con sus datos asociados, THE SYSTEM SHALL abrirla y operar normalmente. | RNF-01 | Prueba de capacidad con 5.000 juegos |
| CA-26 | WHEN se ejecutan búsquedas y filtros representativos sobre 5.000 juegos en el equipo de referencia de SPEC-001 RNF-01, THE SYSTEM SHALL responder en menos de 300 ms. | RNF-02 | Medición registrada en el equipo de referencia |
| CA-27 | WHILE se realizan operaciones de base de datos, THE SYSTEM SHALL no bloquear el hilo de interfaz más de 100 ms; la preparación inicial, la apertura y las migraciones muestran estado de carga antes de abrir la ventana principal y las secciones muestran su estado de carga durante operaciones posteriores. | RNF-03 | Medición en host y pruebas de estado de carga |
| CA-28 | WHILE no hay red, THE SYSTEM SHALL crear, abrir, migrar y consultar la base de datos con normalidad. | RNF-04 | Prueba con red desactivada y revisión de código |
| CA-29 | WHEN se crea la base de datos o sus copias, THE SYSTEM SHALL dejar sus permisos iguales a los del perfil de usuario y no elevar privilegios ni modificar permisos existentes. | RNF-05 | Comprobación de permisos tras la creación y revisión de código |
| CA-30 | THE SYSTEM SHALL mostrar los mensajes de esta especificación en español, desde el conjunto centralizado de textos, sin nombres técnicos de excepciones. | RNF-06 | Pruebas de textos y revisión manual |

## 14. Decisiones

### Decisiones de diseño aprobadas con la especificación (2026-12-30)

Según la regla de delegación registrada en `MEMORY.md` (2026-12-26), estas decisiones de diseño se adoptaron con la opción recomendada y quedaron aprobadas con la especificación el 2026-12-30:

| ID | Decisión | Opción adoptada |
|---|---|---|
| D-01 | Ubicación y número de bases de datos | Una base de datos local por usuario de Windows dentro de la carpeta de datos de SPEC-001 |
| D-02 | Copias previas a migraciones | Automáticas, en subcarpeta de la carpeta de datos y nunca eliminadas ni sobrescritas automáticamente |
| D-03 | Corrupción y versión futura | Preservar archivos, no modificar ni recrear en silencio, y bloquear la apertura normal |
| D-04 | Restauración desde copia | Solo con confirmación explícita e informada; antes se guarda el archivo dañado como copia identificable; restauración atómica o recuperable |
| D-05 | Base ausente o dañada sin copia válida | Ofrecer restaurar o crear una base nueva con confirmación explícita; nunca crear una base vacía en silencio |
| D-06 | Espera ante bloqueo | Máximo 5 segundos; después, aviso comprensible sin forzar la escritura |
| D-07 | Fallo de migración o de creación de copia previa | Si falla la creación de la copia: no iniciar la migración, dejar la base intacta y ofrecer reintentar o cerrar. Si falla la migración: conservar el estado anterior y la copia previa y ofrecer reintentar o cerrar |
| D-08 | Fallo de integridad en ejecución | Detener escrituras, conservar archivos y ofrecer la recuperación de RF-08 |
| D-09 (Q-03, 2026-12-31) | Carpeta no escribible con base de versión anterior que requiere migración | No abrir en solo lectura; avisar de que hace falta escritura para migrar y ofrecer reintentar o cerrar sin abrir la ventana principal |

### Decisión confirmada explícitamente por el usuario

| ID | Decisión | Confirmación | Efecto |
|---|---|---|---|
| PQ-03 (P-016) | No cifrar el archivo completo de la base de datos en el MVP; la protección es la de los permisos del perfil de usuario de Windows, con Windows Credential Manager/DPAPI solo para secretos | Confirmada explícitamente el 2026-12-30 junto con la aprobación de SPEC-002 | Determina §3, §11 y el plan técnico de la base de datos |

### Preguntas abiertas para el plan técnico

| ID | Pregunta | Estado | Efecto |
|---|---|---|---|
| PQ-01 (P-005) | Versión de EF Core: 10 (alineada con .NET 10 LTS) o 11 | **Confirmada (2026-12-31):** EF Core 10.0.16 y paquetes asociados | Plan técnico aprobado en consecuencia |
| PQ-02 (P-006) | Límite superior del tamaño de biblioteca | Pendiente; el mínimo de 5.000 juegos está confirmado; no bloquea | Afecta a las pruebas de capacidad y a los índices del plan |

## 15. Historial de revisión

| Fecha | Cambio | Motivo |
|---|---|---|
| 2026-12-30 | Creación | Redacción inicial por el agente principal |
| 2026-12-30 | Correcciones de revisión | Aplicadas A-01 a A-09, C-01, C-02 y L-01 a L-09 del informe del `spec-reviewer`; cobertura de criterios ampliada, esperas acotadas a 5 s, solo lectura con base existente, recuperación sin copia válida y restauración atómica; decisión de cifrado separada para aprobación explícita del usuario |
| 2026-12-30 | Correcciones puntuales | Aplicadas las observaciones de la segunda revisión: referencia PQ-03, D-07 separada, conservación del archivo dañado al crear base nueva, aclaración de archivo ilegible frente a permisos y coordinación con `docs/architecture.md` |
| 2026-12-30 | Aprobada | Aprobada por el usuario el 2026-12-30, con confirmación explícita de PQ-03 |
| 2026-12-31 | Revisión Q-03 aprobada | Se precisa RF-01 y CA-18: con carpeta no escribible, una base de versión anterior que requiere migración no se abre en solo lectura; se avisa y se ofrecen reintentar o cerrar, sin abrir la ventana principal. Aprobada por el usuario el 2026-12-31. Plan técnico aprobado y P-005 confirmada (EF Core 10.0.16) |
