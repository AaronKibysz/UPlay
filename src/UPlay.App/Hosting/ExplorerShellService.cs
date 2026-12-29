using System.ComponentModel;
using System.Diagnostics;
using UPlay.App.ViewModels;

namespace UPlay.App.Hosting;

/// <summary>Abre carpetas con explorer.exe usando ArgumentList (RF-14, T-021). No crea carpetas.</summary>
public sealed class ExplorerShellService : IShellService
{
    public bool OpenFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
        {
            return false;
        }

        try
        {
            var startInfo = new ProcessStartInfo("explorer.exe")
            {
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add(folderPath);

            using var process = Process.Start(startInfo);
            return process is not null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }
}
