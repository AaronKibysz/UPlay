using System.Diagnostics;
using System.Globalization;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Infrastructure.Registro;
using UPlay.Infrastructure.Seguridad;
using Xunit;

namespace UPlay.Infrastructure.Tests.Registro;

public sealed class LogWriterTests
{
    [Fact]
    public async Task Write_ProducesPlanFormatWithUtcTimestamp()
    {
        using var temp = new TempLogDirectory();
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        writer.Write(AppLogLevel.Warning, AppEventCode.ConfigCorrupt, "configuración dañada");
        await writer.FlushAsync();

        var after = DateTimeOffset.UtcNow.AddSeconds(1);
        var line = Assert.Single(await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath));
        var parts = line.Split('|', 5);

        Assert.Equal(5, parts.Length);
        Assert.Matches("^[0-9]{10}$", parts[0]);
        Assert.Equal(1L, long.Parse(parts[0], CultureInfo.InvariantCulture));
        Assert.EndsWith("Z", parts[1]);
        Assert.True(
            DateTimeOffset.TryParseExact(
                parts[1],
                "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var timestamp),
            $"Marca temporal con formato inesperado: {parts[1]}");
        Assert.Equal(TimeSpan.Zero, timestamp.Offset);
        Assert.InRange(timestamp, before, after);
        Assert.Equal("WARN", parts[2]);
        Assert.Equal("CONFIG_CORRUPT", parts[3]);
        Assert.Equal("configuración dañada", parts[4]);
    }

    [Fact]
    public async Task Write_EscapesLineBreaksInMessageAndException()
    {
        using var temp = new TempLogDirectory();
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());

        writer.Write(
            AppLogLevel.Error,
            AppEventCode.UnhandledException,
            "línea1\nlínea2\r\nlínea3",
            new InvalidOperationException("excepción\ncon salto"));
        await writer.FlushAsync();

        var line = Assert.Single(await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath));
        Assert.Contains("línea1\\nlínea2\\nlínea3", line);
        Assert.Contains("excepción\\ncon salto", line);
        Assert.DoesNotContain("\r", line);
        Assert.DoesNotContain("\n", line);
    }

    [Fact]
    public async Task Write_AfterRestart_ContinuesSequenceFromActiveLog()
    {
        using var temp = new TempLogDirectory();
        await using (var first = new LogWriter(temp.LogsPath, new RegexSecretRedactor()))
        {
            first.Write(AppLogLevel.Info, AppEventCode.AppStart, "uno");
            first.Write(AppLogLevel.Info, AppEventCode.AppStop, "dos");
            await first.FlushAsync();
        }

        await using (var second = new LogWriter(temp.LogsPath, new RegexSecretRedactor()))
        {
            second.Write(AppLogLevel.Info, AppEventCode.AppStart, "tres");
            await second.FlushAsync();
        }

        var lines = await SharedLogFileReader.ReadAllLinesAsync(Path.Combine(temp.LogsPath, LogWriter.ActiveFileName));

        Assert.Equal(3, lines.Length);
        Assert.StartsWith("0000000001|", lines[0]);
        Assert.StartsWith("0000000002|", lines[1]);
        Assert.StartsWith("0000000003|", lines[2]);
    }

    [Fact]
    public async Task Write_FromEightThreads_LosesNoEntriesAndSequenceIsStrictlyIncreasing()
    {
        using var temp = new TempLogDirectory();
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());
        const int threadCount = 8;
        const int entriesPerThread = 500;

        var threads = new Thread[threadCount];
        for (var t = 0; t < threadCount; t++)
        {
            var threadIndex = t;
            threads[t] = new Thread(() =>
            {
                for (var i = 0; i < entriesPerThread; i++)
                {
                    writer.Write(
                        AppLogLevel.Info,
                        AppEventCode.DiagnosticsExport,
                        $"hilo-{threadIndex}-entrada-{i}");
                }
            });
            threads[t].Start();
        }

        foreach (var thread in threads)
        {
            Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "Un hilo de escritura no terminó a tiempo.");
        }

        await writer.FlushAsync();

        var lines = await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath);
        Assert.Equal(threadCount * entriesPerThread, lines.Length);

        var previousSeq = 0L;
        var messages = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var parts = line.Split('|', 5);
            Assert.Equal(5, parts.Length);
            var seq = long.Parse(parts[0], CultureInfo.InvariantCulture);
            Assert.True(seq > previousSeq, $"seq no creciente: {previousSeq} -> {seq}");
            previousSeq = seq;
            Assert.True(messages.Add(parts[4]), $"Entrada duplicada: {parts[4]}");
        }

        Assert.Equal(threadCount * entriesPerThread, messages.Count);
    }

    [Fact]
    public async Task Write_DoesNotBlockCaller()
    {
        using var temp = new TempLogDirectory();
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());
        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "calentamiento");
        await writer.FlushAsync();

        var stopwatch = Stopwatch.StartNew();
        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "medición");
        stopwatch.Stop();

        Assert.True(
            stopwatch.Elapsed < TimeSpan.FromMilliseconds(5),
            $"Write tardó {stopwatch.Elapsed.TotalMilliseconds:F3} ms.");
        await writer.FlushAsync();
    }

    [Fact]
    public async Task DisposeAsync_DrainsQueuedEntries()
    {
        using var temp = new TempLogDirectory();
        var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());
        for (var i = 0; i < 100; i++)
        {
            writer.Write(AppLogLevel.Info, AppEventCode.AppStart, $"entrada-{i}");
        }

        await writer.DisposeAsync();

        var lines = await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath);
        Assert.Equal(100, lines.Length);
    }

    [Fact]
    public async Task Write_AfterDispose_DoesNotThrow()
    {
        using var temp = new TempLogDirectory();
        var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());
        await writer.DisposeAsync();

        var exception = Record.Exception(() =>
            writer.Write(AppLogLevel.Info, AppEventCode.AppStop, "tarde"));

        Assert.Null(exception);
    }

    [Fact]
    public async Task TryFlush_WritesQueuedEntryBeforeReturning()
    {
        using var temp = new TempLogDirectory();
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());

        writer.Write(AppLogLevel.Error, AppEventCode.UnhandledException, "fallo terminal de prueba");

        Assert.True(writer.TryFlush(TimeSpan.FromSeconds(5)));
        var line = Assert.Single(await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath));
        Assert.Contains("|ERROR|UNHANDLED_EXCEPTION|fallo terminal de prueba", line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Write_WhenLogsFolderDoesNotExist_FailsInMemoryWithoutCreatingFolder()
    {
        using var temp = new TempLogDirectory(createLogsDirectory: false);
        Assert.False(Directory.Exists(temp.LogsPath));
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());

        var thrown = Record.Exception(() =>
            writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "inicio sin carpeta"));
        await writer.FlushAsync();

        Assert.Null(thrown);
        Assert.True(writer.HasWriteFailure);
        Assert.False(Directory.Exists(temp.LogsPath));
    }
}

internal static class SharedLogFileReader
{
    public static async Task<string[]> ReadAllLinesAsync(string path)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        var lines = new List<string>();
        while (await reader.ReadLineAsync(TestContext.Current.CancellationToken) is { } line)
        {
            lines.Add(line);
        }

        return lines.ToArray();
    }

    public static async Task<string> ReadAllTextAsync(string path)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(TestContext.Current.CancellationToken);
    }
}

internal sealed class TempLogDirectory : IDisposable
{
    public TempLogDirectory(bool createLogsDirectory = true)
    {
        Root = Path.Combine(Path.GetTempPath(), "UPlay-LogWriterTests-" + Guid.NewGuid().ToString("N"));
        LogsPath = Path.Combine(Root, "logs");
        Directory.CreateDirectory(Root);
        if (createLogsDirectory)
        {
            Directory.CreateDirectory(LogsPath);
        }
    }

    public string Root { get; }

    public string LogsPath { get; }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
