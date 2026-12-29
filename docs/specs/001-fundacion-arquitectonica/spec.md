# SPEC-001 — Fundación de la aplicación

| Campo | Valor |
|---|---|
| Estado | En implementación (Aprobada el 2026-12-26; plan aprobado el 2026-12-26; T-001 a T-021 implementadas el 2026-12-29; T-022/C-06 pendiente de verificación manual y de PQ-07, PQ-08 y PQ-09) |
| Nivel de trabajo | C (arquitectura, persistencia local, registros, arranque y privacidad) |
| Fecha de creación | 2026-12-26 |
| Última revisión | 2026-12-26 |
| Aprobada por el usuario | **Sí**, 2026-12-26, mensaje «Apruebo SPEC-001-fundacion-arquitectonica» |
| Plan técnico | Aprobado el 2026-12-26 (`plan.md`) |
| Dependencias | SPEC-014 solo para la activación de la ventana desde la bandeja (RF-10). SPEC-002 recibe de esta spec la carpeta de datos. |

> Spec aprobada por el usuario el 2026-12-26, incluida la revisión de RF-06 tras PQ-06. Las decisiones de la sección 14 fueron aceptadas por el usuario.

## 1. Objetivo

Dejar lista una aplicación de escritorio para Windows que arranca, muestra su navegación, guarda su configuración y sus registros en el equipo del usuario y se comporta de forma segura ante errores. Ninguna otra especificación debe necesitar rehacer este comportamiento.

Esta spec no entrega funciones de videojuegos. Entrega la base sobre la que se construyen las demás.

## 2. Alcance

- Arranque de la aplicación y ventana principal con la navegación del producto: Inicio, Biblioteca, Sugerencias para jugar, Descargas, Estadísticas, Plataformas y Configuración.
- Un único proceso de GAME HUB en ejecución por cuenta de Windows.
- Carpeta de datos del usuario: creación en el primer arranque y comportamiento cuando falta (RF-03).
- Archivo de configuración con su versión de esquema. En esta spec no hay ajustes editables por el usuario (ver sección 14).
- Registros técnicos locales con niveles, marca temporal UTC y rotación por tamaño.
- Exportación manual de diagnósticos, sin credenciales ni datos personales.
- Gestión de errores no controlados sin pérdida de datos confirmados.
- Textos de interfaz en español, centralizados para traducción futura.
- Sin telemetría ni conexiones de red en el uso normal de la aplicación base.

## 3. Exclusiones

- Base de datos y migraciones: SPEC-002.
- Funciones de Inicio, Biblioteca, Sugerencias, Descargas, Estadísticas y Plataformas. En esta spec solo muestran marcadores.
- Biblioteca, plataformas, descargas, sesiones, recomendaciones y partidas guardadas: SPEC-003 a SPEC-013.
- Inicio automático, bandeja y notificaciones de Windows: SPEC-014.
- Empaquetado MSIX, firma, App Installer y reglas de desinstalación: SPEC-015.
- Cambio de idioma en tiempo de ejecución. Solo se prepara la estructura de textos.
- Selector de temas o colores (prohibido por la identidad visual fija).
- Sincronización, cuentas de usuario y nube.

## 4. Actores

- **Usuario:** instala, abre, configura la aplicación y exporta diagnósticos. Es quien comparte el paquete de diagnósticos.
- **Sistema Windows:** cierra la sesión, suspende el equipo o reinicia. La aplicación debe reaccionar sin corromper datos (E-06).

## 5. Requisitos funcionales

- **RF-01** El sistema muestra una ventana principal con la barra lateral de navegación definida en `docs/product/product-definition.md`, sección 2.
- **RF-02** En las secciones con marcador (Inicio, Biblioteca, Sugerencias para jugar, Descargas, Estadísticas y Plataformas), el sistema muestra un texto explicativo y no muestra controles interactivos distintos de la navegación.
- **RF-03** El sistema crea la carpeta de datos del usuario solo cuando se cumple la condición de primer arranque. Primer arranque significa que la carpeta de datos no existe y que el sistema no tiene constancia de un arranque anterior en esa cuenta de Windows. El mecanismo de constancia lo define el plan. Si la carpeta falta y sí existe constancia de un arranque anterior, el sistema no la crea en silencio. Avisa al usuario y le ofrece dos acciones: localizar la carpeta anterior o iniciar de cero (E-02). No borra nada en ningún caso.
- **RF-04** El sistema guarda el archivo de configuración con su versión de esquema y lo recupera en el siguiente arranque.
- **RF-05** Si el archivo de configuración no se puede leer por corrupción o por una versión de esquema desconocida, el sistema restaura la configuración predeterminada, conserva una copia del archivo original y avisa al usuario. Las copias no se eliminan automáticamente (E-04).
- **RF-06** El sistema registra eventos en el registro técnico con nivel (información, advertencia o error), marca temporal UTC y número de secuencia. Los eventos obligatorios son: arranque con versión, cierre, configuración dañada, copia de configuración, excepción no controlada, rotación de registros, segunda instancia y exportación de diagnósticos. Si el registro no puede escribirse en disco (por ejemplo, por fallo del disco), el evento no se guarda. El sistema comunica el fallo al usuario mediante un aviso en la barra superior, sin escribirlo en disco.
- **RF-07** El sistema limita el registro técnico a 10 MB en total, repartidos en un máximo de 5 archivos de 2 MB. Al superar el límite, elimina el archivo más antiguo por secuencia de creación. El archivo activo nunca se elimina. Este límite es un valor fijo del producto en esta spec y el usuario no lo modifica. La eliminación está autorizada por la constitución, §2, punto 6, solo para registros técnicos de la aplicación.
- **RF-08** El usuario puede exportar un paquete de diagnósticos a una carpeta que elige. El paquete es una carpeta con archivos de texto legibles. Contiene: los registros técnicos conservados, la versión de la aplicación, la versión de Windows, la versión de esquema de la configuración y el estado de la carpeta de datos (existe o no, y si es legible y escribible). No contiene la configuración en sí ni rutas absolutas: las rutas se sustituyen por marcadores como `%LOCALAPPDATA%\GAME HUB`. No incluye el nombre de la cuenta de Windows.
- **RF-09** El paquete de diagnósticos y los registros técnicos no contienen credenciales, claves de API, tokens ni contraseñas.
- **RF-10** Si el usuario abre una segunda instancia, la primera se restaura y se enfoca en cualquier estado, incluido el estado oculto o en bandeja (la activación desde bandeja depende de SPEC-014). La segunda instancia termina sin escribir datos. Solo registra el evento de segunda instancia (RF-06) si la carpeta de datos es escribible.
- **RF-11** Ante una excepción no controlada, el sistema muestra un aviso comprensible con dos opciones: exportar diagnósticos o continuar. Si la excepción ocurre durante el arranque, antes de la ventana principal, muestra un aviso mínimo y termina de forma controlada. En todos los casos conserva los datos confirmados. Se considera dato confirmado la configuración ya escrita.
- **RF-12** El sistema muestra el número de versión de la aplicación en la sección Configuración.
- **RF-13** Todos los textos visibles para el usuario están en español y se obtienen de un conjunto de textos centralizado.
- **RF-14** El usuario puede abrir desde Configuración la carpeta de datos y la carpeta de registros con el explorador de Windows. Los registros están en una subcarpeta de la carpeta de datos. Si la carpeta de datos no existe, la acción muestra un aviso y no crea nada.

## 6. Requisitos no funcionales

- **RNF-01** Inicio: la ventana principal aparece en menos de **5 segundos** en el equipo de referencia. Equipo de referencia: procesador de 4 núcleos o más, 8 GB de RAM, disco SSD y Windows 11 con soporte vigente. Se mide en arranque posterior en frío del sistema. Debe medirse; no se declara cumplido sin medición registrada. La cifra y el equipo son recomendaciones aceptadas por delegación del usuario.
- **RNF-02** Recomendación, pendiente de confirmación: las operaciones de disco de SPEC-001 (escritura de configuración, escritura de registros y exportación) no bloquean el hilo de la interfaz durante más de **100 ms**. Operaciones de disco de SPEC-001: las listadas en este requisito. Método: medición del tiempo de respuesta del hilo de interfaz durante cada operación.
- **RNF-03** Sin telemetría: ningún dato de uso sale del equipo. Verificable por captura de tráfico (CA-10).
- **RNF-04** Funcionamiento completo sin conexión para todo lo que entrega esta spec (CA-14).
- **RNF-05** Los registros técnicos no contienen credenciales ni claves. Verificable por la prueba de patrones de CA-15.
- **RNF-06** La carpeta de datos hereda los permisos del perfil de usuario de Windows. La aplicación no crea permisos especiales ni modifica permisos de una carpeta que ya existe. Criterio observable: tras crear la carpeta, sus permisos son los del perfil de usuario y no contienen entradas añadidas por la aplicación (CA-16).
- **RNF-07** La aplicación funciona en Windows 11 con versiones que tienen soporte vigente de Microsoft. Fuente: Microsoft Learn, Windows 10 Home and Pro, consultada el 2026-12-26 (https://learn.microsoft.com/en-us/lifecycle/products/windows-10-home-and-pro). Esa página indica que Windows 10 Home y Pro llegó al fin de soporte el 14 de octubre de 2025. Las ediciones Enterprise, Education y LTSC tienen ciclos propios que no se han verificado en esta spec. La versión exacta de Windows 11 mínima la fija el plan con fuente oficial.
- **RNF-08** Los textos de la interfaz están separados del comportamiento, para permitir traducciones futuras sin cambiar la lógica.

## 7. Casos de uso y flujos principales

### CU-01 — Primer arranque

1. El usuario abre GAME HUB por primera vez.
2. El sistema comprueba que se cumple la condición de primer arranque (RF-03).
3. El sistema crea la carpeta de datos, la configuración predeterminada y el primer registro.
4. El sistema muestra la ventana principal en Inicio, con un estado de bienvenida sin acciones de juego.

### CU-02 — Arranque posterior

1. El usuario abre GAME HUB.
2. El sistema muestra la ventana principal con un indicador de carga.
3. El sistema lee la configuración guardada y quita el indicador al terminar.
4. El sistema registra el arranque con la versión de la aplicación.

### CU-03 — Exportar diagnósticos

1. El usuario abre Configuración y elige «Exportar diagnósticos».
2. El sistema pide una carpeta de destino. No permite elegir la carpeta de datos como destino.
3. El sistema genera el paquete en una carpeta temporal y, al terminar, la mueve al destino. Si falla o el usuario cancela, borra la carpeta temporal y no deja archivos parciales.
4. El sistema muestra la ubicación del paquete.
5. El usuario revisa el paquete antes de compartirlo. El sistema no lo envía a ningún sitio.

### CU-04 — Segunda instancia

1. El usuario abre GAME HUB mientras ya está en ejecución.
2. La segunda instancia comprueba la instancia única como primer paso del arranque, antes de crear o leer cualquier dato.
3. La primera instancia se restaura y se enfoca.
4. La segunda instancia termina sin escribir datos.

### CU-05 — Error no controlado

1. Ocurre un error inesperado en una pantalla.
2. El sistema muestra un aviso con las opciones de exportar diagnósticos o continuar (RF-11).
3. El sistema registra el error y conserva los datos confirmados.

## 8. Casos de error

| Caso | Comportamiento esperado para el usuario |
|---|---|
| La carpeta de datos no se puede crear (sin permisos o disco lleno) | La aplicación muestra un aviso con la causa. No escribe datos de usuario y ofrece reintentar. Si el usuario cancela, la aplicación sigue en modo de solo lectura con el aviso visible. La ubicación no es configurable en esta spec. |
| El archivo de configuración está dañado o tiene una versión de esquema desconocida | Se restaura la configuración predeterminada, se conserva la copia del original y se avisa (RF-05). |
| El registro técnico no puede escribirse | La aplicación sigue funcionando. Muestra una advertencia discreta. Los eventos no se registran en disco y el detalle de una excepción aparece en el aviso (RF-11). |
| Excepción no controlada | Ver CU-05 y RF-11. La aplicación no se cierra en silencio. |
| Exportación fallida o cancelada | No queda ningún paquete parcial (CU-03). |

## 9. Casos límite

| Caso | Comportamiento esperado |
|---|---|
| El equipo se apaga mientras se escribe la configuración | Al arrancar, la configuración se lee íntegra o se restaura la última versión válida. Si no existe, se usa la predeterminada con aviso. La escritura es atómica (E-10). |
| Dos instancias se abren casi a la vez | Solo una permanece abierta (RF-10). |
| El registro técnico llega al límite de tamaño durante una sesión | Se elimina el archivo más antiguo por secuencia, sin interrumpir la sesión (RF-07). |
| El usuario cambia la fecha o la zona horaria del equipo | Las marcas temporales siguen en UTC. El orden se mantiene por número de secuencia, no por la hora. |
| La carpeta de datos se mueve o se renombra mientras la aplicación está cerrada | Al arrancar se avisa y se ofrece localizar la carpeta anterior o iniciar de cero. No se borra nada (RF-03). |
| Ruta de usuario con caracteres no ASCII | La carpeta se crea y funciona. Se verifica con CA-17. |

## 10. Estados de la interfaz

- **Vacío:** las secciones con marcador muestran un texto explicativo.
- **Cargando:** la ventana principal aparece con un indicador mientras se lee la configuración (CU-02). Si la lectura tarda más de **2 segundos**, la barra superior muestra un aviso de espera. Umbral recomendado, pendiente de confirmación.
- **Error:** aviso con mensaje comprensible y acción de exportar diagnósticos.
- **Sin conexión:** no aplica. La aplicación no muestra estados de red.

**Definición de «ventana aparece»:** primer fotograma visible de la ventana con la barra lateral. Los mediciones de RNF-01 y CA-09 se hacen sobre este momento.

## 11. Seguridad y privacidad

- Datos personales implicados: la ruta de la carpeta de datos incluye el nombre de la cuenta de Windows. Se queda en el equipo, y el paquete de diagnósticos la sustituye por marcadores (RF-08).
- Credenciales: esta spec no guarda credenciales. Si las necesita en el futuro, se usarán Windows Credential Manager o DPAPI (constitución, §3).
- Datos enviados fuera del equipo: ninguno.
- Acciones destructivas: la única eliminación que hace esta spec es la rotación de registros técnicos, autorizada por la constitución, §2, punto 6 (RF-07). No borra copias de configuración dañada, paquetes exportados ni la carpeta de datos (E-01, E-04).
- Diagnósticos: el usuario controla la exportación y revisa el contenido antes de compartirlo.

## 12. Dependencias

- SPEC-014 (integración Windows): solo para cómo se activa la ventana cuando está en bandeja (RF-10). Esta spec define el comportamiento mínimo de RF-10 sin ese detalle.
- SPEC-002 (base de datos): recibe la carpeta de datos definida aquí.
- SPEC-015 (distribución): regla de desinstalación (E-01).

## 13. Criterios de aceptación

Formato EARS cuando aporta claridad. Los criterios de cobertura de cada requisito están en la tabla.

| ID | Criterio | Requisito | Verificación prevista |
|---|---|---|---|
| CA-01 | WHEN se cumple la condición de primer arranque (RF-03), THE SYSTEM SHALL crear la carpeta de datos y la configuración predeterminada. | RF-03, RF-04 | Prueba de integración con carpeta inexistente y sin constancia de arranque previo |
| CA-02 | WHEN la aplicación arranca con una configuración válida, THE SYSTEM SHALL restaurar los valores guardados. | RF-04 | Prueba de integración |
| CA-03 | IF la configuración no se puede leer (corrupción o versión desconocida), THEN THE SYSTEM SHALL restaurar la predeterminada, conservar la copia del original y avisar. | RF-05 | Pruebas con archivo corrupto y con versión de esquema desconocida |
| CA-04 | WHEN ocurre un evento obligatorio de RF-06, THE SYSTEM SHALL escribir una entrada con nivel, marca UTC y número de secuencia. | RF-06 | Prueba por cada evento obligatorio |
| CA-05 | WHEN el registro supera 10 MB, THE SYSTEM SHALL eliminar el archivo más antiguo por secuencia y conservar el archivo activo. | RF-07 | Prueba con un tamaño de límite menor, configurado solo en el entorno de prueba |
| CA-06 | WHEN el usuario exporta diagnósticos, THE SYSTEM SHALL generar un paquete que no contiene ninguno de los patrones de secretos definidos en el plan. | RF-08, RF-09 | Prueba con secretos ficticios (`<STEAM_API_KEY>`) inyectados en configuración, registros y excepciones |
| CA-07 | IF se abre una segunda instancia, THEN THE SYSTEM SHALL restaurar y enfocar la primera, y terminar la segunda sin escribir datos. | RF-10 | Prueba con dos procesos, con la primera minimizada y oculta |
| CA-08 | IF ocurre una excepción no controlada, THEN THE SYSTEM SHALL mostrar el aviso, registrar el detalle si el registro es escribible y conservar la configuración ya escrita. | RF-11 | Prueba con excepción inyectada |
| CA-09 | WHEN aparece la ventana principal, THE SYSTEM SHALL mostrar los siete elementos de navegación. | RF-01 | Prueba de interfaz automatizada o verificación manual documentada |
| CA-10 | WHILE GAME HUB se ejecuta, THE SYSTEM SHALL no abrir conexiones de red durante el arranque, durante la navegación por las siete secciones y en reposo. | RNF-03 | Captura de tráfico a nivel de proceso durante la prueba |
| CA-11 | THE SYSTEM SHALL mostrar la versión de la aplicación en Configuración. | RF-12 | Verificación manual |
| CA-12 | THE SYSTEM SHALL obtener los textos visibles de un conjunto centralizado en español. | RF-13 | Revisión automatizada de literales y revisión manual del idioma |
| CA-13 | WHEN se mide el arranque en el equipo de referencia, THE SYSTEM SHALL mostrar la ventana principal en menos de 5 segundos. | RNF-01 | Medición registrada en el informe de la prueba |
| CA-14 | WHILE la red está desactivada, THE SYSTEM SHALL arrancar, mostrar las siete secciones, guardar la configuración y exportar diagnósticos. | RNF-04 | Prueba con red desactivada |
| CA-15 | THE SYSTEM SHALL escribir en los registros técnicos sin credenciales, incluso cuando una excepción contenga secretos. | RNF-05 | Prueba con secretos ficticios en excepciones |
| CA-16 | WHEN la aplicación crea la carpeta de datos, THE SYSTEM SHALL dejar sus permisos iguales a los del perfil de usuario. | RNF-06 | Comprobación de permisos tras la creación |
| CA-17 | WHEN la ruta del perfil contiene caracteres no ASCII, THE SYSTEM SHALL crear y usar la carpeta de datos sin error. | §9 | Prueba con perfil de nombre con acentos |
| CA-18 | IF la carpeta de datos falta y existe constancia de un arranque anterior, THEN THE SYSTEM SHALL avisar y no crear la carpeta sin confirmación del usuario. | RF-03 | Prueba con carpeta eliminada tras un arranque previo |
| CA-19 | WHEN se desinstala la aplicación, THE SYSTEM SHALL no eliminar la carpeta de datos. | E-01, SPEC-015 | Verificación en la prueba de desinstalación de SPEC-015 |
| CA-20 | IF la exportación falla o se cancela, THEN THE SYSTEM SHALL no dejar ningún paquete parcial en el destino. | RF-08, CU-03 | Prueba con cancelación a mitad y disco lleno simulado |

## 14. Decisiones

| ID | Pregunta | Decisión (opción recomendada) | Origen |
|---|---|---|---|
| K-01 | ¿Se autoriza la rotación de registros técnicos? | Sí. Constitución §2, punto 6, enmendada el 2026-12-26 | Usuario |
| Q1 | Tamaño de registros | 10 MB en total y 5 archivos de 2 MB (RF-07) | Recomendación aceptada por delegación |
| Q2 | Equipo de referencia | Definido en RNF-01 | Recomendación aceptada por delegación |
| Q3 | Versión mínima de Windows | Windows 11 con soporte vigente (RNF-07). La versión exacta la fija el plan | Recomendación aceptada por delegación |
| Q4 | Ubicación de la carpeta de datos | No configurable en esta spec. Se fija en el plan dentro del perfil de usuario | Recomendación aceptada por delegación |
| Q5 | Carpeta movida con la aplicación cerrada | Aviso con opción de localizar la anterior o iniciar de cero (RF-03, E-02) | Recomendación aceptada por delegación |
| Q6 | Permisos de la carpeta de datos | Heredados del perfil de usuario (RNF-06) | Recomendación aceptada por delegación |
| E-01 | ¿Desinstalar elimina la carpeta de datos? | No. Requisito CA-19 | Aceptada por el usuario el 2026-12-26 |
| E-02 | ¿Iniciar de cero puede borrar datos? | No. Los datos anteriores quedan intactos y se indica su ubicación | Aceptada por el usuario el 2026-12-26 |
| E-04 | ¿Se eliminan las copias de configuración dañada? | No, nunca automáticamente | Aceptada por el usuario el 2026-12-26 |
| B-03 | ¿El límite de registros es editable? | No. Es fijo en esta spec. CA-05 usa un límite de prueba solo en el entorno de prueba | Aceptada por el usuario el 2026-12-26 |
| A-02 | ¿Qué ajustes edita el usuario en esta spec? | Ninguno. El archivo guarda la versión de esquema y reserva espacio para ajustes de otras specs | Aceptada por el usuario el 2026-12-26 |

Nota para el usuario: la enmienda de la constitución dice «límite de tamaño configurado». Con B-03 el límite es fijo del producto. Si quieres que el texto de la constitución diga «límite de tamaño del producto», es una decisión tuya, y no la aplico por mi cuenta (AGENTS §3.1).

## 15. Historial de revisión

| Fecha | Cambio | Motivo |
|---|---|---|
| 2026-12-26 | Creación del borrador | Solicitud del usuario de desarrollar la base |
| 2026-12-26 | Primera revisión por `spec-reviewer`: bloqueada por decisiones pendientes. Alcance (C-01) y dependencias (C-09) corregidos | Revisión independiente |
| 2026-12-26 | Decisiones K-01 y Q1 a Q6 aplicadas, con la opción recomendada | Delegación del usuario |
| 2026-12-26 | Segunda revisión: requiere correcciones. Corregidos: primer arranque (A-01, B-07), operaciones de RF-08 y configuración (A-02, A-03, B-06), referencias (B-01, B-02, B-05), registro sin escritura (B-08), desinstalación y reinicio (E-01, E-02, E-04), límite fijo (B-03), criterios de cobertura (CA-14 a CA-20) | Revisión independiente |
| 2026-12-26 | Aprobada por el usuario con el mensaje «Apruebo SPEC-001-fundacion-arquitectonica». | Aprobación explícita |
| 2026-12-26 | PQ-06 resuelto con la recomendación del agente, aprobada por el usuario: el fallo de escritura del registro no se guarda en disco y se avisa en la barra superior. Cambio de RF-06. La spec vuelve a Borrador. | Cambio de comportamiento sobre spec aprobada (workflow §3) |
| 2026-12-26 | Aprobada la spec revisada con el mensaje «Apruebo SPEC-001-fundacion-arquitectonica (revisada)». Estado: Aprobada. Plan aprobado el mismo día. | Aprobación explícita |
