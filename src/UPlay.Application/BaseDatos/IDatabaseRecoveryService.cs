namespace UPlay.Application.BaseDatos;

/// <summary>
/// Ejecuta la acción de recuperación confirmada explícitamente por el usuario (RF-08, plan.md §4.2).
/// Revalida la copia elegida antes de usarla y nunca elimina archivos, copias ni dañados.
/// </summary>
public interface IDatabaseRecoveryService
{
    /// <summary>
    /// Restaura la copia válida más reciente o crea una base nueva vacía, preservando antes el
    /// archivo dañado si existe. No lanza excepciones de E/S ni de SQLite hacia fuera.
    /// </summary>
    /// <param name="action">Acción confirmada por el usuario.</param>
    /// <param name="backupFileName">Nombre relativo de la copia elegida, o <see langword="null"/> para la más reciente válida.</param>
    /// <param name="ct">Token de cancelación.</param>
    Task<DatabaseRecoveryResult> RecoverAsync(
        DatabaseRecoveryAction action,
        string? backupFileName,
        CancellationToken ct);
}
