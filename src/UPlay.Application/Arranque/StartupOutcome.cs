using UPlay.Application.Configuracion;

namespace UPlay.Application.Arranque;

/// <summary>Resultado del arranque sin interfaz (CU-01, CU-02, CU-04, CA-18).</summary>
public abstract record StartupOutcome;

/// <summary>Arranque correcto: la carpeta existe, la configuración se cargó y se registró <c>APP_START</c>.</summary>
public sealed record StartupReady(AppConfig Config, ConfigLoadResult LoadResult) : StartupOutcome;

/// <summary>
/// La carpeta de datos falta y hay constancia (o no se puede leer): no se crea nada hasta que el
/// usuario decida (RF-03, CA-18). <see cref="LastKnownPath"/> es la última ruta conocida o, si no
/// se pudo leer la constancia, la ruta esperada de la carpeta de datos. <see cref="FirstRunUtc"/>
/// es <see langword="default"/> cuando la constancia no es legible.
/// </summary>
public sealed record StartupNeedsUserDecision(string LastKnownPath, DateTimeOffset FirstRunUtc) : StartupOutcome;

/// <summary>La carpeta de datos no se puede crear o escribir: la aplicación sigue en modo de solo lectura (spec §8).</summary>
public sealed record StartupReadOnly(string Reason) : StartupOutcome;

/// <summary>Ya hay una primera instancia; esta termina sin escribir datos de usuario (RF-10, CU-04).</summary>
public sealed record StartupSecondInstance() : StartupOutcome;
