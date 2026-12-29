using UPlay.Infrastructure.Seguridad;
using Xunit;

namespace UPlay.Infrastructure.Tests.Seguridad;

public sealed class RedactorTests
{
    private const string Marker = "[REDACTADO]";
    private const string FakeHexApiKey = "0123456789ABCDEF0123456789ABCDEF";
    private const string FakeBearerToken = "ficticio-token-123";
    private const string FakeJwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c";

    private readonly RegexSecretRedactor _redactor = new();

    [Fact]
    public void Redact_EmptyText_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, _redactor.Redact(string.Empty));
    }

    [Fact]
    public void Redact_HexApiKey_IsRedacted()
    {
        Assert.Equal(Marker, _redactor.Redact(FakeHexApiKey));
    }

    [Fact]
    public void Redact_LowercaseHexApiKey_IsRedacted()
    {
        Assert.Equal(Marker, _redactor.Redact("0123456789abcdef0123456789abcdef"));
    }

    [Fact]
    public void Redact_HexApiKeyInsideText_IsRedacted()
    {
        Assert.Equal($"clave {Marker} fin", _redactor.Redact($"clave {FakeHexApiKey} fin"));
    }

    [Fact]
    public void Redact_BearerToken_IsRedacted()
    {
        Assert.Equal($"cabecera {Marker} fin", _redactor.Redact($"cabecera Bearer {FakeBearerToken} fin"));
    }

    [Fact]
    public void Redact_BearerToken_IsCaseInsensitive()
    {
        Assert.Equal($"cabecera {Marker} fin", _redactor.Redact($"cabecera bearer {FakeBearerToken} fin"));
    }

    [Fact]
    public void Redact_BearerTokenWithBase64Padding_IsRedacted()
    {
        Assert.Equal(Marker, _redactor.Redact("Bearer abc+/def=="));
    }

    [Fact]
    public void Redact_Jwt_IsRedacted()
    {
        Assert.Equal(Marker, _redactor.Redact(FakeJwt));
    }

    [Fact]
    public void Redact_JwtWithHexSegment_IsRedactedAsWholeToken()
    {
        var jwt = $"eyJhbGciOiJIUzI1NiJ9.{FakeHexApiKey}.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c";

        Assert.Equal(Marker, _redactor.Redact(jwt));
    }

    [Fact]
    public void Redact_KeyValueSecret_KeepsKeyAndRedactsValue()
    {
        Assert.Equal($"password={Marker}", _redactor.Redact("password=ficticia"));
    }

    [Fact]
    public void Redact_KeyValueSecretWithColon_KeepsKeyAndSeparator()
    {
        Assert.Equal($"api_key: {Marker}", _redactor.Redact("api_key: ficticia"));
    }

    [Fact]
    public void Redact_SpanishKeyValueSecret_KeepsKeyAndRedactsValue()
    {
        Assert.Equal($"contraseña={Marker}", _redactor.Redact("contraseña=ficticia"));
    }

    [Fact]
    public void Redact_AllKeyValueNames_RedactOnlyTheValue()
    {
        string[] keys = ["password", "passwd", "pwd", "token", "api_key", "api-key", "apikey", "secret", "clave", "contraseña"];

        foreach (var key in keys)
        {
            Assert.Equal($"{key}={Marker}", _redactor.Redact($"{key}=ficticia"));
        }
    }

    [Fact]
    public void Redact_AuthorizationHeader_KeepsHeaderNameAndRedactsValue()
    {
        Assert.Equal($"Authorization: {Marker}", _redactor.Redact($"Authorization: Bearer {FakeBearerToken}"));
    }

    [Fact]
    public void Redact_AuthorizationHeaderWithBasicScheme_IsRedacted()
    {
        Assert.Equal($"authorization: {Marker}", _redactor.Redact("authorization: Basic dXNlcjpwYXNz"));
    }

    [Fact]
    public void Redact_PlaceholderMarker_IsNotRedacted()
    {
        const string text = "Usa el marcador <STEAM_API_KEY> en la configuración.";

        Assert.Equal(text, _redactor.Redact(text));
    }

    [Fact]
    public void Redact_NormalSpanishText_IsUnchanged()
    {
        const string text = "La aplicación GAME HUB se inició correctamente. La configuración se restauró y la clave de la historia sigue intacta.";

        Assert.Equal(text, _redactor.Redact(text));
    }

    [Fact]
    public void Redact_MultipleSecrets_AreAllRedacted()
    {
        var text = $"api_key={FakeHexApiKey} y Authorization: Bearer {FakeBearerToken}";

        var result = _redactor.Redact(text);

        Assert.DoesNotContain(FakeHexApiKey, result);
        Assert.DoesNotContain(FakeBearerToken, result);
        Assert.Equal($"api_key={Marker} y Authorization: {Marker}", result);
    }

    [Fact]
    public void Redact_ExceptionTextWithSecrets_DoesNotContainSecrets()
    {
        var text = $"System.InvalidOperationException: fallo con api_key={FakeHexApiKey} y password=ficticia";

        var result = _redactor.Redact(text);

        Assert.DoesNotContain(FakeHexApiKey, result);
        Assert.DoesNotContain("ficticia", result);
        Assert.Equal($"System.InvalidOperationException: fallo con api_key={Marker} y password={Marker}", result);
    }
}
