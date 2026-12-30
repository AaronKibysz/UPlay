using System.Globalization;
using System.Security;
using UPlay.Application.Diagnosticos;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;

namespace UPlay.Infrastructure.Diagnosticos;

/// <summary>
/// Exporta el paquete de diagnósticos de forma atómica (RF-08, CU-03, CA-20, plan.md §5.4,
/// tarea T-012). Construye el contenido en <c>tmp\export-&lt;guid&gt;</c> dentro de la carpeta de
/// datos, lo copia a <c>GAMEHUB-diagnostico-&lt;UTC&gt;.partial</c> en el destino elegido y solo
/// entonces lo renombra a la carpeta final. Si falla o se cancela, elimina el staging y el
/// <c>.partial</c>. Registra <c>DIAG_EXPORT</c> únicamente cuando el paquete queda completo.
/// </summary>
public sealed class DiagnosticsExporter : IDiagnosticsExporter
{
    public const string PackagePrefix = "GAMEHUB-diagnostico-";
    public const string PartialSuffix = ".partial";
    public const string StagingPrefix = "export-";
    public const string TmpFolderName = "tmp";

    public const string DestinationInsideDataFolderReason =
        "DestinationRejected: destination is the GAME HUB data folder or one of its subfolders.";

    public const string DestinationMissingReason =
        "DestinationRejected: destination folder does not exist.";

    public const string DestinationNotWritableReason =
        "DestinationRejected: destination folder is not writable.";

    public const string DataFolderMissingReason =
        "DataFolderMissing: the GAME HUB data folder does not exist.";

    private const string TimestampFormat = "yyyyMMdd'T'HHmmss'Z'";

    private readonly IDataFolderLocator _dataFolderLocator;
    private readonly DiagnosticsPackageBuilder _builder;
    private readonly IAppLog _log;
    private readonly TimeProvider _timeProvider;
    private readonly IDiagnosticsFileOperations _fileOperations;

    public DiagnosticsExporter(
        IDataFolderLocator dataFolderLocator,
        DiagnosticsPackageBuilder builder,
        IAppLog log,
        TimeProvider? timeProvider = null)
        : this(
            dataFolderLocator,
            builder,
            log,
            timeProvider ?? TimeProvider.System,
            new DiagnosticsFileOperations())
    {
    }

    internal DiagnosticsExporter(
        IDataFolderLocator dataFolderLocator,
        DiagnosticsPackageBuilder builder,
        IAppLog log,
        TimeProvider timeProvider,
        IDiagnosticsFileOperations fileOperations)
    {
        ArgumentNullException.ThrowIfNull(dataFolderLocator);
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(fileOperations);

        _dataFolderLocator = dataFolderLocator;
        _builder = builder;
        _log = log;
        _timeProvider = timeProvider;
        _fileOperations = fileOperations;
    }

    public async Task<DiagnosticsResult> ExportAsync(string destinationParent, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // La validación de rutas, el staging y la copia se ejecutan fuera del hilo de interfaz
        // (plan.md §4, RNF-02).
        return await Task.Run(() => ExportCoreAsync(destinationParent, ct), ct).ConfigureAwait(false);
    }

    private async Task<DiagnosticsResult> ExportCoreAsync(string destinationParent, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(destinationParent))
        {
            return new DiagnosticsResult(false, null, DestinationMissingReason);
        }

        string destinationPath;
        string dataFolderPath;
        try
        {
            destinationPath = NormalizeDirectoryPath(destinationParent);
            dataFolderPath = NormalizeDirectoryPath(_dataFolderLocator.Path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
        {
            return new DiagnosticsResult(false, null, $"DestinationRejected: {ex.GetType().Name}.");
        }

        if (IsSameOrInside(destinationPath, dataFolderPath))
        {
            return new DiagnosticsResult(false, null, DestinationInsideDataFolderReason);
        }

        if (!Directory.Exists(destinationPath))
        {
            return new DiagnosticsResult(false, null, DestinationMissingReason);
        }

        if (!Directory.Exists(dataFolderPath))
        {
            // CA-18: exportar nunca recrea la carpeta de datos eliminada.
            return new DiagnosticsResult(false, null, DataFolderMissingReason);
        }

        var timestamp = _timeProvider.GetUtcNow().UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        var (finalPath, partialPath) = ChoosePackagePaths(destinationPath, PackagePrefix + timestamp);

        var stagingRoot = Path.Combine(dataFolderPath, TmpFolderName);
        var stagingPath = Path.Combine(stagingRoot, StagingPrefix + Guid.NewGuid().ToString("N"));

        var moved = false;
        try
        {
            try
            {
                _fileOperations.CreateDirectory(partialPath);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
            {
                return new DiagnosticsResult(false, null, DestinationNotWritableReason);
            }

            await _builder.BuildAsync(stagingPath, ct).ConfigureAwait(false);

            ct.ThrowIfCancellationRequested();
            await CopyDirectoryAsync(stagingPath, partialPath, ct).ConfigureAwait(false);

            ct.ThrowIfCancellationRequested();
            _fileOperations.MoveDirectory(partialPath, finalPath);
            moved = true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new DiagnosticsResult(false, null, DescribeFailure(ex, dataFolderPath, destinationPath));
        }
        finally
        {
            SafeDeleteDirectory(stagingPath);
            if (!moved)
            {
                SafeDeleteDirectory(partialPath);
            }
        }

        try
        {
            _log.Write(
                AppLogLevel.Info,
                AppEventCode.DiagnosticsExport,
                string.Format(
                    CultureInfo.InvariantCulture,
                    UiText.LogMessages.DiagnosticsExportFormat,
                    Path.GetFileName(finalPath)));
        }
        catch (Exception)
        {
            // El paquete ya está completo; un fallo del registro no convierte la exportación en fallida.
        }

        return new DiagnosticsResult(true, finalPath, null);
    }

    private async Task CopyDirectoryAsync(string sourceRoot, string destinationRoot, CancellationToken ct)
    {
        var directories = Directory
            .EnumerateDirectories(sourceRoot, "*", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var directory in directories)
        {
            ct.ThrowIfCancellationRequested();
            var relativePath = Path.GetRelativePath(sourceRoot, directory);
            _fileOperations.CreateDirectory(Path.Combine(destinationRoot, relativePath));
        }

        var files = Directory
            .EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            var relativePath = Path.GetRelativePath(sourceRoot, file);
            await _fileOperations
                .CopyFileAsync(file, Path.Combine(destinationRoot, relativePath), ct)
                .ConfigureAwait(false);
        }
    }

    private static (string FinalPath, string PartialPath) ChoosePackagePaths(string destinationPath, string baseName)
    {
        var suffix = 1;
        var finalName = baseName;
        while (true)
        {
            var finalPath = Path.Combine(destinationPath, finalName);
            var partialPath = finalPath + PartialSuffix;
            if (!Directory.Exists(finalPath)
                && !File.Exists(finalPath)
                && !Directory.Exists(partialPath)
                && !File.Exists(partialPath))
            {
                return (finalPath, partialPath);
            }

            finalName = $"{baseName}-{suffix}";
            suffix++;
        }
    }

    private void SafeDeleteDirectory(string path)
    {
        try
        {
            _fileOperations.DeleteDirectory(path);
        }
        catch (Exception)
        {
            // La limpieza no debe ocultar el resultado ni la excepción original.
        }
    }

    private static string NormalizeDirectoryPath(string path)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    private static bool IsSameOrInside(string candidatePath, string parentPath)
    {
        if (string.Equals(candidatePath, parentPath, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var prefix = Path.EndsInDirectorySeparator(parentPath)
            ? parentPath
            : parentPath + Path.DirectorySeparatorChar;

        return candidatePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private static string DescribeFailure(Exception exception, string dataFolderPath, string destinationPath)
    {
        var message = exception.Message;
        message = message.Replace(dataFolderPath, @"%LOCALAPPDATA%\GAME HUB", StringComparison.OrdinalIgnoreCase);
        message = message.Replace(destinationPath, "%DESTINO%", StringComparison.OrdinalIgnoreCase);

        try
        {
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                message = message.Replace(userProfile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch (Exception)
        {
            // La ruta del perfil es opcional para describir el fallo.
        }

        return string.IsNullOrWhiteSpace(message)
            ? exception.GetType().Name
            : $"{exception.GetType().Name}: {message}";
    }
}

/// <summary>Operaciones de archivo del exportador; inyectables en pruebas para simular fallos y cancelación.</summary>
internal interface IDiagnosticsFileOperations
{
    void CreateDirectory(string path);

    Task CopyFileAsync(string sourcePath, string destinationPath, CancellationToken ct);

    void MoveDirectory(string sourcePath, string destinationPath);

    void DeleteDirectory(string path);
}

internal sealed class DiagnosticsFileOperations : IDiagnosticsFileOperations
{
    public void CreateDirectory(string path)
    {
        Directory.CreateDirectory(path);
    }

    public async Task CopyFileAsync(string sourcePath, string destinationPath, CancellationToken ct)
    {
        await using var source = new FileStream(
            sourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var destination = new FileStream(
            destinationPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            FileOptions.Asynchronous);

        await source.CopyToAsync(destination, ct).ConfigureAwait(false);
        await destination.FlushAsync(ct).ConfigureAwait(false);
    }

    public void MoveDirectory(string sourcePath, string destinationPath)
    {
        Directory.Move(sourcePath, destinationPath);
    }

    public void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
