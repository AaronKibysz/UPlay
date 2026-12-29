using UPlay.Application.Eventos;

namespace UPlay.Application.Puertos;

public enum AppLogLevel
{
    Info,
    Warning,
    Error
}

/// <summary>Registro técnico (RF-06, RF-07). Escribir no lanza excepciones por fallos de disco.</summary>
public interface IAppLog
{
    void Write(AppLogLevel level, AppEventCode code, string message, Exception? exception = null);
}
