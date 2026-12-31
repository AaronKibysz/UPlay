using System.IO;

namespace UPlay.Infrastructure.BaseDatos;

/// <summary>
/// Operaciones de archivo acotadas a la carpeta de datos (plan.md §3 y §5.1). No modifica ACL,
/// no eleva privilegios y no elimina archivos; permite inyectar fallos deterministas en pruebas.
/// Las rutas son siempre relativas a la carpeta de datos.
/// </summary>
internal interface IDatabaseFileOperations
{
    bool FileExists(string relativePath);

    bool DirectoryExists(string relativePath);

    long GetFileSize(string relativePath);

    void CreateDirectory(string relativePath);

    IReadOnlyList<string> EnumerateFiles(string relativeDirectory);

    void CopyFile(string sourceRelativePath, string destinationRelativePath);

    void MoveFile(string sourceRelativePath, string destinationRelativePath);

    void ReplaceFile(string sourceRelativePath, string destinationRelativePath);

    Stream Open(string relativePath, FileMode mode, FileAccess access, FileShare share);

    string GetFullPath(string relativePath);
}

/// <summary>Implementación real de <see cref="IDatabaseFileOperations"/> sobre la carpeta de datos.</summary>
internal sealed class DatabaseFileOperations : IDatabaseFileOperations
{
    private readonly string _rootPath;
    private readonly string _rootPrefix;

    public DatabaseFileOperations(string dataFolderPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataFolderPath);

        _rootPath = Path.GetFullPath(dataFolderPath);
        _rootPrefix = Path.EndsInDirectorySeparator(_rootPath)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;
    }

    public string GetFullPath(string relativePath) => Resolve(relativePath);

    public bool FileExists(string relativePath) => File.Exists(Resolve(relativePath));

    public bool DirectoryExists(string relativePath) => Directory.Exists(Resolve(relativePath));

    public long GetFileSize(string relativePath) => new FileInfo(Resolve(relativePath)).Length;

    public void CreateDirectory(string relativePath) => Directory.CreateDirectory(Resolve(relativePath));

    public IReadOnlyList<string> EnumerateFiles(string relativeDirectory)
    {
        var fullPath = Resolve(relativeDirectory);
        if (!Directory.Exists(fullPath))
        {
            return [];
        }

        return Directory
            .EnumerateFiles(fullPath, "*", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(name => name is not null)
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void CopyFile(string sourceRelativePath, string destinationRelativePath) =>
        File.Copy(Resolve(sourceRelativePath), Resolve(destinationRelativePath), overwrite: false);

    public void MoveFile(string sourceRelativePath, string destinationRelativePath) =>
        File.Move(Resolve(sourceRelativePath), Resolve(destinationRelativePath), overwrite: false);

    public void ReplaceFile(string sourceRelativePath, string destinationRelativePath) =>
        File.Replace(
            Resolve(sourceRelativePath),
            Resolve(destinationRelativePath),
            destinationBackupFileName: null,
            ignoreMetadataErrors: true);

    public Stream Open(string relativePath, FileMode mode, FileAccess access, FileShare share) =>
        new FileStream(Resolve(relativePath), mode, access, share);

    private string Resolve(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException("La ruta relativa no puede estar vacía.", nameof(relativePath));
        }

        if (Path.IsPathRooted(relativePath))
        {
            throw new ArgumentException("La ruta debe ser relativa a la carpeta de datos.", nameof(relativePath));
        }

        var candidate = Path.GetFullPath(Path.Combine(_rootPath, relativePath));
        if (!candidate.StartsWith(_rootPrefix, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(candidate, _rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("La ruta sale de la carpeta de datos.", nameof(relativePath));
        }

        return candidate;
    }
}
