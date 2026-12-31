using UPlay.Application.Puertos;

namespace UPlay.Application.BaseDatos;

/// <summary>
/// Puerto de preparación y apertura de la base de datos local en el arranque (plan.md §4.2).
/// No lanza excepciones de E/S ni de SQLite hacia fuera; las traduce a resultados de dominio.
/// </summary>
public interface IDatabaseBootstrapper
{
    /// <summary>
    /// Clasifica y ejecuta la creación, apertura, migración o decisión de recuperación según el
    /// estado de la carpeta de datos recibido, sin crear carpetas ni modificar permisos.
    /// </summary>
    /// <param name="folderStatus">Estado de la carpeta calculado por el arranque (SPEC-001).</param>
    /// <param name="ct">Token de cancelación.</param>
    Task<DatabaseOpenResult> PrepareAsync(DataFolderStatus folderStatus, CancellationToken ct);
}
