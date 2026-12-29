using System.IO;
using UPlay.Application.Puertos;

namespace UPlay.Infrastructure.Datos;

/// <summary>
/// Crea la carpeta de datos y sus subcarpetas y comprueba su estado (RF-03, RF-08, RNF-06,
/// plan.md, secciones 5.1 y 7). No modifica permisos.
/// </summary>
public sealed class DataFolderInitializer : IDataFolderInitializer
{
    public const string LogsFolderName = "logs";
    public const string TmpFolderName = "tmp";
    public const string ProbeFileName = ".probe-gamehub";

    /// <summary>Marcador para diagnósticos (RF-08); no expone rutas absolutas ni el nombre de cuenta.</summary>
    public const string LocationMarker = @"%LOCALAPPDATA%\GAME HUB";

    private const string LocalAppDataMarker = "%LOCALAPPDATA%";

    private readonly string _rootPath;

    public DataFolderInitializer(string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        _rootPath = rootPath;
    }

    public DataFolderInitializer(IDataFolderLocator locator)
        : this(locator?.Path ?? throw new ArgumentNullException(nameof(locator)))
    {
    }

    /// <summary>
    /// Crea la carpeta raíz, <c>logs\</c> y <c>tmp\</c> sin modificar sus ACL y ejecuta la sonda
    /// de escritura con un único archivo temporal. No lanza excepciones de E/S: devuelve el estado.
    /// </summary>
    public DataFolderStatus Initialize()
    {
        try
        {
            Directory.CreateDirectory(_rootPath);
            Directory.CreateDirectory(Path.Combine(_rootPath, LogsFolderName));
            Directory.CreateDirectory(Path.Combine(_rootPath, TmpFolderName));
        }
        catch (Exception ex)
        {
            return new DataFolderStatus(
                Exists: Directory.Exists(_rootPath),
                IsReadable: false,
                IsWritable: false,
                FailureReason: DescribeFailure(ex));
        }

        return ProbeExistingFolder();
    }

    /// <inheritdoc />
    public DataFolderStatus Inspect()
    {
        if (!Directory.Exists(_rootPath))
        {
            return new DataFolderStatus(
                Exists: false,
                IsReadable: false,
                IsWritable: false,
                FailureReason: null);
        }

        return ProbeExistingFolder();
    }

    private DataFolderStatus ProbeExistingFolder()
    {
        var isReadable = false;
        var isWritable = false;
        string? failureReason = null;

        try
        {
            _ = Directory.EnumerateFileSystemEntries(_rootPath).Any();
            isReadable = true;
        }
        catch (Exception ex)
        {
            failureReason = DescribeFailure(ex);
        }

        var probePath = Path.Combine(_rootPath, ProbeFileName);
        try
        {
            using (var stream = new FileStream(
                       probePath,
                       FileMode.Create,
                       FileAccess.ReadWrite,
                       FileShare.None))
            {
                stream.WriteByte(0x47);
                stream.Flush(flushToDisk: true);
                stream.Position = 0;
                if (stream.ReadByte() < 0)
                {
                    throw new EndOfStreamException();
                }
            }

            isReadable = true;
            isWritable = true;
        }
        catch (Exception ex)
        {
            failureReason ??= DescribeFailure(ex);
        }
        finally
        {
            try
            {
                if (File.Exists(probePath))
                {
                    File.Delete(probePath);
                }
            }
            catch (Exception ex)
            {
                isWritable = false;
                failureReason ??= DescribeFailure(ex);
            }
        }

        return new DataFolderStatus(
            Exists: Directory.Exists(_rootPath),
            IsReadable: isReadable,
            IsWritable: isWritable,
            FailureReason: failureReason);
    }

    private string DescribeFailure(Exception exception)
    {
        var message = exception.Message;
        message = message.Replace(_rootPath, LocationMarker, StringComparison.OrdinalIgnoreCase);

        try
        {
            var parentPath = Path.GetDirectoryName(_rootPath);
            if (!string.IsNullOrEmpty(parentPath))
            {
                message = message.Replace(parentPath, LocalAppDataMarker, StringComparison.OrdinalIgnoreCase);
            }
        }
        catch (Exception)
        {
            // La ruta puede ser inválida; el motivo técnico no debe fallar al construirse.
        }

        return string.IsNullOrWhiteSpace(message)
            ? exception.GetType().Name
            : $"{exception.GetType().Name}: {message}";
    }
}
