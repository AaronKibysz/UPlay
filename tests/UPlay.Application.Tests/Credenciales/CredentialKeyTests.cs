using UPlay.Application.Credenciales;
using Xunit;

namespace UPlay.Application.Tests.Credenciales;

public sealed class CredentialKeyTests
{
    [Theory]
    [InlineData("steam.api_key")]
    [InlineData("epic.token")]
    [InlineData("gog")]
    [InlineData("a")]
    [InlineData("a1")]
    [InlineData("platform-api.key_01")]
    [InlineData("0abc")]
    public void IsValidKey_AcceptsAllowedKeys(string key)
    {
        Assert.True(CredentialRules.IsValidKey(key));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Steam.api_key")]
    [InlineData("steam api_key")]
    [InlineData("steam/api_key")]
    [InlineData("steam\\api_key")]
    [InlineData(".leading.dot")]
    [InlineData("-leading.dash")]
    [InlineData("_leading.underscore")]
    [InlineData("key\nnewline")]
    [InlineData("key\ttab")]
    public void IsValidKey_RejectsInvalidKeys(string? key)
    {
        Assert.False(CredentialRules.IsValidKey(key));
    }

    [Fact]
    public void IsValidKey_AcceptsMaximumLengthAndRejectsLonger()
    {
        var maxLength = new string('a', 64);
        var tooLong = new string('a', 65);

        Assert.True(CredentialRules.IsValidKey(maxLength));
        Assert.False(CredentialRules.IsValidKey(tooLong));
    }

    [Fact]
    public void CredentialReadResult_ToString_RedactsSecret()
    {
        var result = new CredentialReadResult(CredentialReadStatus.Found, "TEST-SECRET-not-real");

        var text = result.ToString();

        Assert.DoesNotContain("TEST-SECRET-not-real", text, StringComparison.Ordinal);
        Assert.Contains("redacted", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CredentialReadResult_WithoutSecret_ToStringShowsNull()
    {
        var result = new CredentialReadResult(CredentialReadStatus.NotConfigured, null);

        var text = result.ToString();

        Assert.Contains("null", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CredentialEnums_HaveExpectedValues()
    {
        Assert.Equal(
            ["Found", "NotConfigured", "Unreadable"],
            Enum.GetNames<CredentialReadStatus>());
        Assert.Equal(["Saved", "Failed"], Enum.GetNames<CredentialSaveStatus>());
        Assert.Equal(
            ["None", "InvalidKey", "SecretTooLarge", "UserCanceled", "StoreUnavailable", "ProtectionFailed", "Unknown"],
            Enum.GetNames<CredentialFailureReason>());
    }

    [Fact]
    public void MaxSecretUtf8Bytes_FitsCredentialManagerBlobLimit()
    {
        Assert.InRange(CredentialRules.MaxSecretUtf8Bytes, 1, 2560 - 256);
    }
}
