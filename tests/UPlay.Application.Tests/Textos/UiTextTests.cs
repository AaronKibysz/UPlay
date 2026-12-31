using System.Reflection;
using UPlay.Application.Textos;
using Xunit;

namespace UPlay.Application.Tests.Textos;

public sealed class UiTextTests
{
    [Fact]
    public void All_IsNotEmpty()
    {
        Assert.NotEmpty(UiText.All);
    }

    [Fact]
    public void All_HasNoEmptyKeys()
    {
        Assert.All(UiText.All, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Key)));
    }

    [Fact]
    public void All_HasNoEmptyValues()
    {
        Assert.All(UiText.All, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Value)));
    }

    [Fact]
    public void All_HasNoDuplicateKeys()
    {
        var duplicates = UiText.All
            .GroupBy(entry => entry.Key, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        Assert.Empty(duplicates);
    }

    [Fact]
    public void All_HasNoDuplicateValues()
    {
        var duplicates = UiText.All
            .GroupBy(entry => entry.Value, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        Assert.Empty(duplicates);
    }

    [Fact]
    public void All_ContainsExpectedKeys()
    {
        string[] expectedKeys =
        [
            "Navigation.Home",
            "Navigation.Library",
            "Navigation.Suggestions",
            "Navigation.Downloads",
            "Navigation.Statistics",
            "Navigation.Platforms",
            "Navigation.Settings",
            "Startup.DataFolderNotWritable",
            "Startup.DataFolderUnreadable",
            "Startup.DataFolderUnavailable",
            "Startup.SecondInstance",
            "Startup.FirstRunMissingTitle",
            "Startup.FirstRunMissingMessage",
            "Startup.LastKnownPathFormat",
            "Startup.LocatePreviousFolder",
            "Startup.StartFresh",
            "Startup.Retry",
            "Startup.LogWriteFailureBanner",
            "Startup.ConfigRestoredNotice",
            "Common.Close",
            "Settings.ChooseDestinationTitle",
            "Errors.Title",
            "Errors.Message",
            "Errors.OptionContinue",
            "Errors.LogWriteFailedFormat",
            "LogMessages.AppStop",
            "Diagnostics.Title",
            "Diagnostics.Description",
            "Diagnostics.Action",
            "Diagnostics.Success",
            "Diagnostics.Error",
            "Diagnostics.DataFolderRejected",
            "DiagnosticsPackage.Readme",
            "DiagnosticsPackage.SummaryFormat",
            "DiagnosticsPackage.Yes",
            "DiagnosticsPackage.No",
            "DiagnosticsPackage.UnknownSchemaVersion",
            "LogMessages.ConfigCorruptFormat",
            "LogMessages.ConfigBackupFormat",
            "LogMessages.AppStartFormat",
            "LogMessages.SecondInstance",
            "LogMessages.DiagnosticsExportFormat"
        ];

        var actualKeys = UiText.All.Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);

        Assert.All(expectedKeys, key => Assert.Contains(key, actualKeys));
    }

    [Fact]
    public void All_ContainsEveryPublicTextConstant()
    {
        var publicConstants = typeof(UiText)
            .GetNestedTypes(BindingFlags.Public)
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        var cataloguedValues = UiText.All.Select(entry => entry.Value).ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(publicConstants);
        Assert.All(publicConstants, value => Assert.Contains(value, cataloguedValues));
    }

    [Fact]
    public void All_EachKeyMatchesItsConstantValue()
    {
        foreach (var entry in UiText.All)
        {
            var parts = entry.Key.Split('.');
            Assert.Equal(2, parts.Length);

            var groupType = typeof(UiText).GetNestedType(parts[0], BindingFlags.Public);
            Assert.NotNull(groupType);

            var field = groupType!.GetField(parts[1], BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(field);
            Assert.True(field!.IsLiteral);
            Assert.Equal((string)field.GetRawConstantValue()!, entry.Value);
        }
    }

    [Fact]
    public void Navigation_NamesTheSevenSections()
    {
        Assert.Equal("Inicio", UiText.Navigation.Home);
        Assert.Equal("Biblioteca", UiText.Navigation.Library);
        Assert.Equal("Sugerencias para jugar", UiText.Navigation.Suggestions);
        Assert.Equal("Descargas", UiText.Navigation.Downloads);
        Assert.Equal("Estadísticas", UiText.Navigation.Statistics);
        Assert.Equal("Plataformas", UiText.Navigation.Platforms);
        Assert.Equal("Configuración", UiText.Navigation.Settings);
    }

    [Fact]
    public void BaseDatos_AllConstantsAreCataloguedAndDoNotExposePathsOrExceptions()
    {
        var keys = UiText.All
            .Where(entry => entry.Key.StartsWith("BaseDatos.", StringComparison.Ordinal))
            .Select(entry => entry.Key)
            .ToHashSet(StringComparer.Ordinal);

        string[] expected =
        [
            "BaseDatos.PreparingDatabase", "BaseDatos.OpeningDatabase", "BaseDatos.MigratingDatabase",
            "BaseDatos.RestoringDatabase", "BaseDatos.LoadingSlowNotice", "BaseDatos.FutureVersionTitle",
            "BaseDatos.FutureVersionMessage", "BaseDatos.BackupFailedTitle", "BaseDatos.BackupFailedMessage",
            "BaseDatos.MigrationFailedTitle", "BaseDatos.MigrationFailedMessage", "BaseDatos.CorruptTitle",
            "BaseDatos.CorruptMessage", "BaseDatos.LockedTitle", "BaseDatos.LockedMessage",
            "BaseDatos.AccessDeniedTitle", "BaseDatos.AccessDeniedMessage", "BaseDatos.WriteFailedTitle",
            "BaseDatos.WriteFailedMessage", "BaseDatos.MigrationRequiresWriteTitle",
            "BaseDatos.MigrationRequiresWriteMessage", "BaseDatos.RestoreFailedTitle",
            "BaseDatos.RestoreFailedMessage", "BaseDatos.RestoreBackup", "BaseDatos.CreateNewDatabase",
            "BaseDatos.RestoreBackupTitle", "BaseDatos.RestoreBackupConfirmFormat",
            "BaseDatos.RestoreMissingBackupConfirmFormat", "BaseDatos.CreateNewDatabaseTitle",
            "BaseDatos.CreateNewDatabaseConfirm", "BaseDatos.CreateNewDatabaseMissingConfirm",
            "BaseDatos.BackupAgeDaysHoursFormat", "BaseDatos.BackupAgeHoursMinutesFormat",
            "BaseDatos.BackupAgeMinutesFormat", "BaseDatos.BackupAgeLessThanMinute",
            "BaseDatos.ReadOnlyBanner", "BaseDatos.IntegrityFailureTitle", "BaseDatos.IntegrityFailureMessage",
            "BaseDatos.BackupRestoredNotice", "BaseDatos.NewDatabaseCreatedNotice",
            "BaseDatos.CredentialNotConfigured", "BaseDatos.CredentialUnreadable"
        ];

        Assert.All(expected, key => Assert.Contains(key, keys));
        Assert.All(
            UiText.All.Where(entry => entry.Key.StartsWith("BaseDatos.", StringComparison.Ordinal)),
            entry =>
            {
                Assert.DoesNotContain("Exception", entry.Value, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(@"C:\", entry.Value, StringComparison.OrdinalIgnoreCase);
            });
    }

    [Fact]
    public void BaseDatos_FormatBackupAge_UsesDaysHoursAndMinutes()
    {
        Assert.Equal("menos de un minuto", UiText.BaseDatos.FormatBackupAge(TimeSpan.FromSeconds(30)));
        Assert.Equal("5 minutos", UiText.BaseDatos.FormatBackupAge(TimeSpan.FromMinutes(5)));
        Assert.Equal("2 horas y 15 minutos", UiText.BaseDatos.FormatBackupAge(TimeSpan.FromMinutes(135)));
        Assert.Equal("3 días y 4 horas", UiText.BaseDatos.FormatBackupAge(TimeSpan.FromHours(76)));
        Assert.Equal("menos de un minuto", UiText.BaseDatos.FormatBackupAge(TimeSpan.FromMinutes(-1)));
    }

    [Fact]
    public void SpecQuotedTexts_ArePresent()
    {
        Assert.Equal("Exportar diagnósticos", UiText.Diagnostics.Action);
        Assert.Equal("Continuar", UiText.Errors.OptionContinue);
        Assert.Equal("Iniciar de cero", UiText.Startup.StartFresh);
        Assert.Equal("Reintentar", UiText.Startup.Retry);
    }
}
