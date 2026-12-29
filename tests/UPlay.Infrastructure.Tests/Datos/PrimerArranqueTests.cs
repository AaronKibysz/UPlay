using System.IO;
using UPlay.Infrastructure.Datos;
using Xunit;

namespace UPlay.Infrastructure.Tests.Datos;

public sealed class PrimerArranqueTests : IDisposable
{
    private readonly string _testBase;
    private readonly string _dataFolderPath;

    public PrimerArranqueTests()
    {
        _testBase = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testBase);
        _dataFolderPath = Path.Combine(_testBase, DataFolderLocator.FolderName);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testBase))
        {
            Directory.Delete(_testBase, recursive: true);
        }
    }

    [Fact]
    public void Initialize_WhenFolderDoesNotExist_CreatesRootLogsAndTmpAndLeavesNoProbe()
    {
        Assert.False(Directory.Exists(_dataFolderPath));
        var initializer = new DataFolderInitializer(_dataFolderPath);

        var status = initializer.Initialize();

        Assert.True(status.Exists);
        Assert.True(status.IsReadable);
        Assert.True(status.IsWritable);
        Assert.Null(status.FailureReason);
        Assert.True(Directory.Exists(_dataFolderPath));
        Assert.True(Directory.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.LogsFolderName)));
        Assert.True(Directory.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.TmpFolderName)));
        Assert.False(File.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.ProbeFileName)));
        Assert.Empty(Directory.GetFiles(_dataFolderPath));
    }

    [Fact]
    public void Initialize_WhenFolderAlreadyExists_ReusesItAndLeavesNoProbe()
    {
        Assert.True(new DataFolderInitializer(_dataFolderPath).Initialize().IsWritable);

        var status = new DataFolderInitializer(_dataFolderPath).Initialize();

        Assert.True(status.Exists);
        Assert.True(status.IsReadable);
        Assert.True(status.IsWritable);
        Assert.Null(status.FailureReason);
        Assert.True(Directory.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.LogsFolderName)));
        Assert.True(Directory.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.TmpFolderName)));
        Assert.False(File.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.ProbeFileName)));
        Assert.Empty(Directory.GetFiles(_dataFolderPath));
    }

    [Fact]
    public void Initialize_WithLocatorConstructor_CreatesFolderAtLocatedPath()
    {
        var locator = new DataFolderLocator(_testBase);
        var initializer = new DataFolderInitializer(locator);

        var status = initializer.Initialize();

        Assert.True(status.Exists);
        Assert.True(status.IsWritable);
        Assert.Equal(_dataFolderPath, locator.Path);
        Assert.True(Directory.Exists(locator.Path));
    }

    [Fact]
    public void Initialize_WhenPathIsOccupiedByFile_ReturnsFailureStatusWithoutThrowing()
    {
        File.WriteAllText(_dataFolderPath, "not a directory");
        var initializer = new DataFolderInitializer(_dataFolderPath);

        var status = initializer.Initialize();

        Assert.False(status.Exists);
        Assert.False(status.IsReadable);
        Assert.False(status.IsWritable);
        var failureReason = Assert.IsType<string>(status.FailureReason);
        Assert.NotEmpty(failureReason);
        Assert.False(failureReason.Contains(_dataFolderPath, StringComparison.OrdinalIgnoreCase));
        Assert.False(failureReason.Contains(_testBase, StringComparison.OrdinalIgnoreCase));
        Assert.True(File.Exists(_dataFolderPath));
    }
}
