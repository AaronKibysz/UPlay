namespace UPlay.Application.Puertos;

/// <summary>Resultado de exportar diagnósticos. <c>FailureReason</c> es técnico; el texto visible sale de UiText.</summary>
public sealed record DiagnosticsResult(bool Succeeded, string? PackagePath, string? FailureReason);

/// <summary>Exportación del paquete de diagnósticos (RF-08, CU-03, CA-20).</summary>
public interface IDiagnosticsExporter
{
    Task<DiagnosticsResult> ExportAsync(string destinationParent, CancellationToken ct);
}
