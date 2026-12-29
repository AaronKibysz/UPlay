namespace UPlay.App.ViewModels;

/// <summary>
/// Pre-validates the diagnostics destination selected by the user (CU-03, CA-20).
/// The exporter repeats the same validation before writing anything.
/// </summary>
public static class DiagnosticsDestinationGuard
{
    public static bool IsSameOrInside(string? candidatePath, string? dataFolderPath)
    {
        if (string.IsNullOrWhiteSpace(candidatePath) || string.IsNullOrWhiteSpace(dataFolderPath))
        {
            return false;
        }

        string candidate;
        string dataFolder;
        try
        {
            candidate = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidatePath));
            dataFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataFolderPath));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
        {
            return false;
        }

        if (string.Equals(candidate, dataFolder, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var prefix = Path.EndsInDirectorySeparator(dataFolder)
            ? dataFolder
            : dataFolder + Path.DirectorySeparatorChar;

        return candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
