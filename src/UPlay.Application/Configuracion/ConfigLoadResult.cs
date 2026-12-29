namespace UPlay.Application.Configuracion;

/// <summary>Resultado de leer la configuración (RF-04, RF-05).</summary>
public abstract record ConfigLoadResult;

/// <summary>Configuración leída correctamente.</summary>
public sealed record ConfigLoaded(AppConfig Config) : ConfigLoadResult;

/// <summary>Primer arranque: se creó la configuración predeterminada.</summary>
public sealed record ConfigCreated(AppConfig Config) : ConfigLoadResult;

/// <summary>Configuración no legible: se restauró la predeterminada y el original quedó en <paramref name="BackupPath"/>.</summary>
public sealed record ConfigRestoredDefault(AppConfig Config, string BackupPath, ConfigProblem Problem) : ConfigLoadResult;

public enum ConfigProblem
{
    Corrupt,
    UnknownSchemaVersion,
    TooLarge
}
