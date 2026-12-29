# Investigación: stack .NET, WinUI 3, Windows App SDK, EF Core SQLite y MSIX/App Installer

- **Fecha de consulta:** 2026-12-26
- **Solicitado por:** D6 (autorización del usuario)
- **Estado:** informe preliminar. No aprueba versiones ni decisiones. Las versiones definitivas se fijan en la spec 001 y en su plan técnico.
- **Certeza global:** media. Se verificaron fuentes oficiales de versiones y de la plataforma. La matriz de compatibilidad completa entre paquetes no se ha verificado todavía.

## 1. Resumen

| Componente | Lo verificado | Fuente | Certeza |
|---|---|---|---|
| Windows App SDK (canal estable) | Última versión estable listada: **2.7.2** (12/08/2026) | Microsoft Learn, página de descargas (actualizada 2026-12-08) | Alta |
| Windows App SDK, compatibilidad de Windows | Compatible con Windows 10 versión 1809 (build 17763) y posteriores. Microsoft solo da soporte en versiones de Windows vigentes | Microsoft Learn, visión general de Windows App SDK; página de canales | Alta |
| .NET 10 | Última versión de parche listada: **10.0.16** (8 de diciembre de 2026). SDK **10.0.405**. Compatible con Visual Studio 2026 (v18.11) | dotnet.microsoft.com, página de descarga de .NET 10 | Alta |
| .NET 10 soporte | LTS publicado en noviembre de 2025; soporte hasta noviembre de 2028 | Fuente secundaria (ctco.blog). Pendiente de confirmar en la política oficial de soporte de .NET | Media |
| EF Core SQLite | Requiere SQLite **3.46.1 o posterior**. El paquete es `Microsoft.EntityFrameworkCore.Sqlite` | Microsoft Learn, proveedor SQLite de EF Core (actualizada 2026-12-15) | Alta |
| EF Core 11 | La documentación de SQLite describe funciones «a partir de EF Core 11». Existe una versión 11 | Misma fuente | Alta (existencia). Compatibilidad con .NET 10 no verificada |
| MSIX / App Installer | Archivo `.appinstaller` con versión y URL del paquete. El protocolo `ms-appinstaller:` está **desactivado por defecto desde diciembre de 2023** | Microsoft Learn, visión general de App Installer (actualizada 2026-11-09) | Alta |
| MSIX en GitHub | Publicar un `.msix` en una release **no** configura actualizaciones automáticas. Hace falta un `.appinstaller` con URL estable y paquete firmado con certificado de confianza | Misma fuente | Alta |

## 2. Hallazgos detallados

### 2.1 Windows App SDK y WinUI 3

- WinUI se distribuye a través de Windows App SDK. Admite proyectos en C# y en C++.
- Los canales son Stable, Preview y Experimental. Para una aplicación de producción se usa el canal estable.
- La versión estable más reciente que la página de descargas muestra el 26 de diciembre de 2026 es **2.7.2**. Hay además versiones 2.6.x y 2.5.x en el mismo canal.
- Los resultados de búsqueda anteriores mencionaban 2.4.0, 2.6.4 o 1.8. Esas fechas y números son de otras fechas de publicación y no sirven como referencia actual. La fuente de verdad es la página de descargas.
- Para aplicaciones empaquetadas y no empaquetadas existen modos de despliegue distintos. El runtime se instala aparte o se incluye en el paquete.

**Consecuencia para GAME HUB:** la versión a fijar se decide en el plan 001 tras comprobar la matriz de compatibilidad con .NET 10 y con MSIX. No se fija ahora.

### 2.2 .NET 10

- La versión de parche más reciente que muestra la página es **10.0.16**. El SDK instalado en la página es **10.0.405**.
- Las versiones de parche son de seguridad y de corrección. La recomendación es usar siempre el último parche de la misma familia.
- La página de descargas de .NET muestra «Powered by .NET 11.0.1» en el pie. Existe .NET 11, pero GAME HUB usa .NET 10 LTS según la decisión confirmada D-001.

### 2.3 EF Core y SQLite

- El proveedor requiere **SQLite 3.46.1 o posterior**. Hay que comprobar la versión de `e_sqlite3` o de la biblioteca nativa que incluye el paquete de SQLite en el plan técnico.
- La documentación de EF Core muestra funciones nuevas en EF Core 11 (tipo `Half` e índices parciales con filtros). No es necesario usarlas en el MVP.
- **Pregunta abierta P-005:** EF Core 10 (alineado con .NET 10 LTS) o EF Core 11. **Recomendación:** EF Core 10, para mantener la misma familia que .NET 10 LTS. La compatibilidad exacta debe verificarse antes de aprobar el plan 002.
- Índices parciales con `HasFilter` están documentados. Pueden ser útiles para consultas de filtros booleanos (p. ej. juegos con descarga pendiente).

### 2.4 MSIX y App Installer

- El archivo `.appinstaller` indica dónde está el paquete y cómo se actualiza. El usuario descarga y abre el archivo para instalar.
- El protocolo `ms-appinstaller:` está desactivado por defecto desde diciembre de 2023. La instalación en un clic desde una página web no funciona en la mayoría de equipos. La opción es enlazar directamente al `.appinstaller`.
- Para distribuir por GitHub hacen falta tres cosas:
  1. Paquete firmado con un certificado de confianza para los equipos destino. La identidad y el editor del paquete deben mantenerse entre versiones.
  2. Un `.appinstaller` con URL HTTPS estable que apunte a los archivos reales, no a la página de la release.
  3. Ajustes de actualización configurados (comprobación al iniciar o en segundo plano).
- La alternativa es publicar en Microsoft Store, que firma y gestiona las actualizaciones según sus políticas.
- **Pregunta abierta:** la estrategia de firma (certificado de prueba frente a certificado comercial) es una decisión del usuario y tiene coste. Pendiente para la spec 015.

## 3. Limitaciones y pendientes

- Matriz de compatibilidad completa entre .NET 10, Windows App SDK, WinUI 3, EF Core, `Microsoft.Data.Sqlite` y herramientas MSIX: **pendiente**.
- Requisitos exactos del `TargetFramework` de Windows para .NET 10 y WinUI 3: **pendiente de verificación** en la documentación de la plantilla de proyecto.
- Inicio automático de apps empaquetadas y no empaquetadas: **pendiente** (spec 014).
- Notificaciones de Windows en apps empaquetadas y no empaquetadas: **pendiente** (spec 014).
- Ubicación de la base de datos para apps empaquetadas y su acceso desde el paquete: **pendiente** (spec 002).
- Firma de paquetes y certificados de desarrollo: **pendiente** (spec 015).

## 4. Fuentes consultadas

1. Microsoft Learn — Build desktop Windows apps with the Windows App SDK. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/ (actualizada 2026-09-10).
2. Microsoft Learn — Latest Windows App SDK downloads. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads (actualizada 2026-12-08).
3. Microsoft Learn — Windows App SDK release channels. https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/release-channels (consultada en búsqueda web; confirmar).
4. Microsoft Learn — WinUI 3. https://learn.microsoft.com/en-us/windows/apps/winui/winui3/ (consultada en búsqueda web; confirmar).
5. Microsoft .NET — Download .NET 10.0. https://dotnet.microsoft.com/en-us/download/dotnet/10.0 (consultada 2026-12-26).
6. Microsoft Learn — SQLite Database Provider (EF Core). https://learn.microsoft.com/en-us/ef/core/providers/sqlite/ (actualizada 2026-12-15).
7. Microsoft Learn — App Installer file overview. https://learn.microsoft.com/en-us/windows/msix/app-installer/app-installer-file-overview (actualizada 2026-11-09).
8. ctco.blog — WinUI vs WPF in 2026. https://www.ctco.blog/posts/winui-vs-wpf-2026-practical-comparison/ (fuente secundaria, solo para el dato de soporte de .NET 10).
