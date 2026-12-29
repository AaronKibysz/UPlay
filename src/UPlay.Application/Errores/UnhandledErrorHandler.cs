using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;

namespace UPlay.Application.Errores;

/// <summary>Opción ofrecida al usuario en el aviso de una excepción no controlada (RF-11).</summary>
public enum ErrorOptionKind
{
    ExportDiagnostics,
    Continue
}

/// <summary>Opción del aviso de error con su texto visible (RF-11, RF-13).</summary>
public sealed record ErrorOption(ErrorOptionKind Kind, string Label);

/// <summary>
/// Resultado de manejar una excepción no controlada (RF-11, CA-08).
/// <see cref="Detail"/> es el detalle redactado de la excepción para el aviso.
/// <see cref="LogWriteFailed"/> y <see cref="LogFailureDetail"/> indican que el registro técnico
/// no pudo escribirse; el detalle técnico no incluye rutas ni secretos.
/// </summary>
public sealed record ErrorDecision(
    string Title,
    string Message,
    IReadOnlyList<ErrorOption> Options,
    string Detail,
    bool LogWriteFailed,
    string? LogFailureDetail);

/// <summary>
/// Lógica de RF-11 y CA-08: registra la excepción no controlada y devuelve las dos opciones del aviso.
/// No depende de <see cref="IConfigStore"/>, de modo que la configuración ya escrita no cambia.
/// </summary>
/// <remarks>
/// Limitación conocida: <see cref="IAppLog.Write"/> no expone si la escritura en disco tuvo éxito.
/// Solo se detecta un fallo cuando <see cref="IAppLog.Write"/> lanza; los fallos de disco silenciosos
/// los comunica el host mediante el aviso de la barra superior (RF-06, tarea C-03).
/// </remarks>
public sealed class UnhandledErrorHandler
{
    private const string RedactedMarker = "[REDACTADO]";

    private readonly IAppLog _log;
    private readonly ISecretRedactor _redactor;

    public UnhandledErrorHandler(IAppLog log, ISecretRedactor redactor)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(redactor);

        _log = log;
        _redactor = redactor;
    }

    /// <summary>
    /// Registra <c>UNHANDLED_EXCEPTION</c> (nivel error) con el tipo, mensaje y pila redactados,
    /// y devuelve la decisión con las opciones de exportar diagnósticos o continuar.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> es <see langword="null"/>.</exception>
    public ErrorDecision Handle(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var detail = DescribeException(exception);
        var logWriteFailed = false;
        string? logFailureDetail = null;

        try
        {
            // Se envía el detalle ya redactado como mensaje y no el objeto Exception:
            // así ninguna implementación de IAppLog puede escribir el secreto sin redactar.
            _log.Write(AppLogLevel.Error, AppEventCode.UnhandledException, detail);
        }
        catch (Exception ex)
        {
            logWriteFailed = true;
            logFailureDetail = DescribeLogFailure(ex);
        }

        return new ErrorDecision(
            UiText.Errors.Title,
            UiText.Errors.Message,
            CreateOptions(),
            detail,
            logWriteFailed,
            logFailureDetail);
    }

    private static ErrorOption[] CreateOptions() =>
    [
        new(ErrorOptionKind.ExportDiagnostics, UiText.Diagnostics.Action),
        new(ErrorOptionKind.Continue, UiText.Errors.OptionContinue)
    ];

    private string DescribeException(Exception exception)
    {
        string text;
        try
        {
            text = exception.ToString();
        }
        catch
        {
            try
            {
                text = exception.GetType().FullName ?? exception.GetType().Name;
            }
            catch
            {
                text = "Exception";
            }
        }

        return Redact(text);
    }

    private string Redact(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        try
        {
            return _redactor.Redact(text);
        }
        catch
        {
            // Si la redacción falla nunca se devuelve el texto original: podría contener secretos.
            return RedactedMarker;
        }
    }

    private static string DescribeLogFailure(Exception exception)
    {
        try
        {
            // Solo el tipo: el mensaje de un fallo de E/S puede incluir rutas del perfil o secretos.
            return exception.GetType().Name;
        }
        catch
        {
            return "LogWriteFailure";
        }
    }
}
