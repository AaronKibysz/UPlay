using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UPlay.Application.Configuracion;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;

namespace UPlay.Application.Diagnosticos;

/// <summary>
/// Construye el contenido del paquete de diagnósticos en una carpeta temporal (RF-08, RF-09,
/// plan.md §5.4, tarea T-011): <c>LEEME.txt</c>, <c>resumen.txt</c> y <c>registros\</c>.
/// No copia <c>config.json</c> ni copias de configuración, re-redacta los secretos, sustituye
/// rutas personales por marcadores y nunca escribe fuera de la carpeta del paquete.
/// </summary>
public sealed partial class DiagnosticsPackageBuilder
{
    public const string ReadmeFileName = "LEEME.txt";
    public const string SummaryFileName = "resumen.txt";
    public const string CopiedLogsFolderName = "registros";
    public const string SourceLogsFolderName = "logs";
    public const string DataFolderLocationMarker = @"%LOCALAPPDATA%\GAME HUB";
    public const string LocalAppDataMarker = @"%LOCALAPPDATA%";
    public const string UserProfileMarker = @"%USERPROFILE%";
    public const string UserNameMarker = @"%USUARIO%";
    public const string RedactedMarker = "[REDACTADO]";

    private const string DataFolderToken = "\u0001DF\u0001";
    private const string LocalAppDataToken = "\u0001LA\u0001";
    private const string UserProfileToken = "\u0001UP\u0001";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly IDataFolderLocator _dataFolderLocator;
    private readonly IDataFolderInitializer _dataFolderInitializer;
    private readonly IConfigStore _configStore;
    private readonly IWindowsInfo _windowsInfo;
    private readonly ISecretRedactor _secretRedactor;

    public DiagnosticsPackageBuilder(
        IDataFolderLocator dataFolderLocator,
        IDataFolderInitializer dataFolderInitializer,
        IConfigStore configStore,
        IWindowsInfo windowsInfo,
        ISecretRedactor secretRedactor)
    {
        ArgumentNullException.ThrowIfNull(dataFolderLocator);
        ArgumentNullException.ThrowIfNull(dataFolderInitializer);
        ArgumentNullException.ThrowIfNull(configStore);
        ArgumentNullException.ThrowIfNull(windowsInfo);
        ArgumentNullException.ThrowIfNull(secretRedactor);

        _dataFolderLocator = dataFolderLocator;
        _dataFolderInitializer = dataFolderInitializer;
        _configStore = configStore;
        _windowsInfo = windowsInfo;
        _secretRedactor = secretRedactor;
    }

    /// <summary>
    /// Crea el contenido del paquete en <paramref name="packageDirectory"/> (normalmente una
    /// carpeta de staging). No copia el paquete al destino final ni registra <c>DIAG_EXPORT</c>;
    /// esa responsabilidad es de <c>DiagnosticsExporter</c> (T-012).
    /// </summary>
    public async Task BuildAsync(string packageDirectory, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageDirectory);
        ct.ThrowIfCancellationRequested();

        // La sonda de la carpeta de datos, la lectura de la versión de esquema y la creación
        // de archivos se ejecutan fuera del hilo de interfaz (plan.md §4, RNF-02).
        await Task.Run(() => BuildCoreAsync(packageDirectory, ct), ct).ConfigureAwait(false);
    }

    private async Task BuildCoreAsync(string packageDirectory, CancellationToken ct)
    {
        var dataFolderPath = _dataFolderLocator.Path;
        var status = _dataFolderInitializer.Inspect();
        if (!status.Exists)
        {
            // CA-18: ninguna ruta de escritura recrea la carpeta de datos eliminada.
            throw new DirectoryNotFoundException("The GAME HUB data folder does not exist.");
        }

        var schemaVersion = await ReadSchemaVersionAsync(ct).ConfigureAwait(false);

        Directory.CreateDirectory(packageDirectory);
        var copiedLogsDirectory = Path.Combine(packageDirectory, CopiedLogsFolderName);
        Directory.CreateDirectory(copiedLogsDirectory);

        ct.ThrowIfCancellationRequested();
        await WriteTextFileAsync(
                Path.Combine(packageDirectory, ReadmeFileName),
                UiText.DiagnosticsPackage.Readme,
                ct)
            .ConfigureAwait(false);

        ct.ThrowIfCancellationRequested();
        await WriteTextFileAsync(
                Path.Combine(packageDirectory, SummaryFileName),
                Sanitize(BuildSummary(schemaVersion, status)),
                ct)
            .ConfigureAwait(false);

        await CopyLogsAsync(
                Path.Combine(dataFolderPath, SourceLogsFolderName),
                copiedLogsDirectory,
                ct)
            .ConfigureAwait(false);
    }

    private async Task<string> ReadSchemaVersionAsync(CancellationToken ct)
    {
        var schemaVersion = await _configStore.ReadSchemaVersionAsync(ct).ConfigureAwait(false);
        return schemaVersion?.ToString(CultureInfo.InvariantCulture)
            ?? UiText.DiagnosticsPackage.UnknownSchemaVersion;
    }

    private string BuildSummary(string schemaVersion, DataFolderStatus status) =>
        string.Format(
            CultureInfo.InvariantCulture,
            UiText.DiagnosticsPackage.SummaryFormat,
            AppInfo.Name,
            AppInfo.Version,
            _windowsInfo.DisplayVersion,
            _windowsInfo.Build,
            schemaVersion,
            DataFolderLocationMarker,
            YesNo(status.Exists),
            YesNo(status.IsReadable),
            YesNo(status.IsWritable));

    private static string YesNo(bool value) =>
        value ? UiText.DiagnosticsPackage.Yes : UiText.DiagnosticsPackage.No;

    private async Task CopyLogsAsync(string sourceLogsDirectory, string destinationLogsDirectory, CancellationToken ct)
    {
        if (!Directory.Exists(sourceLogsDirectory))
        {
            return;
        }

        var logFiles = Directory.EnumerateFiles(sourceLogsDirectory)
            .Select(path => (Path: path, Name: Path.GetFileName(path)))
            .Where(item => item.Name is not null && LogFileNameRegex().IsMatch(item.Name))
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var (path, name) in logFiles)
        {
            ct.ThrowIfCancellationRequested();

            string content;
            await using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            {
                content = await reader.ReadToEndAsync(ct).ConfigureAwait(false);
            }

            var sanitized = Sanitize(content);
            await WriteTextFileAsync(Path.Combine(destinationLogsDirectory, name!), sanitized, ct)
                .ConfigureAwait(false);
        }
    }

    private string Sanitize(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        var result = text;

        var dataFolderPath = TrimTrailingSeparators(_dataFolderLocator.Path);
        result = ReplaceIgnoreCase(result, dataFolderPath, DataFolderToken);

        var localAppDataPaths = new List<string>();
        AddDistinctPath(localAppDataPaths, Path.GetDirectoryName(dataFolderPath));
        AddDistinctPath(localAppDataPaths, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        foreach (var path in localAppDataPaths)
        {
            result = ReplaceIgnoreCase(result, path, LocalAppDataToken);
        }

        var profilePaths = new List<string>();
        AddDistinctPath(profilePaths, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        foreach (var path in profilePaths)
        {
            result = ReplaceIgnoreCase(result, path, UserProfileToken);
        }

        var userName = Environment.UserName;
        if (!string.IsNullOrWhiteSpace(userName))
        {
            result = result.Replace(userName, UserNameMarker, StringComparison.OrdinalIgnoreCase);
        }

        result = result
            .Replace(DataFolderToken, DataFolderLocationMarker, StringComparison.Ordinal)
            .Replace(LocalAppDataToken, LocalAppDataMarker, StringComparison.Ordinal)
            .Replace(UserProfileToken, UserProfileMarker, StringComparison.Ordinal);

        try
        {
            return _secretRedactor.Redact(result);
        }
        catch (Exception)
        {
            // Si la redacción falla, nunca se devuelve el texto original.
            return RedactedMarker;
        }
    }

    private static void AddDistinctPath(List<string> paths, string? path)
    {
        var trimmed = TrimTrailingSeparators(path);
        if (trimmed.Length == 0)
        {
            return;
        }

        if (!paths.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
        {
            paths.Add(trimmed);
        }
    }

    private static string TrimTrailingSeparators(string? path)
    {
        return string.IsNullOrEmpty(path)
            ? string.Empty
            : path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    private static string ReplaceIgnoreCase(string text, string value, string replacement)
    {
        return string.IsNullOrEmpty(value)
            ? text
            : text.Replace(value, replacement, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task WriteTextFileAsync(string path, string content, CancellationToken ct)
    {
        await File.WriteAllTextAsync(path, content, Utf8NoBom, ct).ConfigureAwait(false);
    }

    [GeneratedRegex(@"^gamehub-[0-9]{6}\.log$", RegexOptions.CultureInvariant)]
    private static partial Regex LogFileNameRegex();
}
