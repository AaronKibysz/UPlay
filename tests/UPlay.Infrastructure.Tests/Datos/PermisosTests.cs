using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using UPlay.Infrastructure.Datos;
using Xunit;

namespace UPlay.Infrastructure.Tests.Datos;

public sealed class PermisosTests : IDisposable
{
    private readonly string _testBase;
    private readonly string _dataFolderPath;

    public PermisosTests()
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
    public void Initialize_CreatesFolderWithInheritedPermissionsAndNoAddedRules()
    {
        var status = new DataFolderInitializer(_dataFolderPath).Initialize();

        Assert.True(status.Exists);
        Assert.True(status.IsReadable);
        Assert.True(status.IsWritable);

        var parentSecurity = new DirectoryInfo(_testBase).GetAccessControl(AccessControlSections.Access);
        var childSecurity = new DirectoryInfo(_dataFolderPath).GetAccessControl(AccessControlSections.Access);

        Assert.False(childSecurity.AreAccessRulesProtected);

        var parentRules = ReadRules(parentSecurity);
        var childRules = ReadRules(childSecurity);

        Assert.NotEmpty(childRules);
        Assert.All(childRules, rule => Assert.True(rule.IsInherited));
        Assert.Equal(DescribeRules(parentRules), DescribeRules(childRules));
    }

    private static FileSystemAccessRule[] ReadRules(DirectorySecurity security)
    {
        var rules = security.GetAccessRules(
            true,
            true,
            typeof(SecurityIdentifier));

        var result = new List<FileSystemAccessRule>(rules.Count);
        foreach (FileSystemAccessRule rule in rules)
        {
            result.Add(rule);
        }

        return [.. result];
    }

    private static string[] DescribeRules(IEnumerable<FileSystemAccessRule> rules)
    {
        return rules
            .Select(rule =>
                $"{Sid(rule)}|{rule.AccessControlType}|{rule.FileSystemRights}")
            .OrderBy(description => description, StringComparer.Ordinal)
            .ToArray();
    }

    private static string Sid(FileSystemAccessRule rule)
    {
        var sid = Assert.IsType<SecurityIdentifier>(rule.IdentityReference);
        return sid.Value;
    }
}
