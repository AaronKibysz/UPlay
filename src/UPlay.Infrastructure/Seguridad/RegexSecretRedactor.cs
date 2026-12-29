using System.Text.RegularExpressions;
using UPlay.Application.Puertos;

namespace UPlay.Infrastructure.Seguridad;

/// <summary>Redacta secretos por patrones antes de escribir texto en registros o diagnósticos (RF-09, CA-15, plan.md §7).</summary>
public sealed partial class RegexSecretRedactor : ISecretRedactor
{
    private const string Marker = "[REDACTADO]";

    // S-1: claves de API de 32 caracteres hexadecimales; se sustituye la coincidencia completa.
    [GeneratedRegex(@"\b[0-9A-Fa-f]{32}\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex HexApiKeyRegex();

    // S-2: tokens de portador «Bearer <token>» (sin distinguir mayúsculas); se sustituye la coincidencia completa.
    [GeneratedRegex(@"bearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex BearerTokenRegex();

    // S-3: JWT de tres segmentos; se sustituye la coincidencia completa.
    [GeneratedRegex(@"\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex JwtRegex();

    // S-4: pares clave-valor de credenciales (sin distinguir mayúsculas); se conservan la clave y el separador y solo se sustituye el valor.
    [GeneratedRegex(@"\b(password|passwd|pwd|token|api[_-]?key|secret|clave|contraseña)\b(\s*[=:]\s*)\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex KeyValueSecretRegex();

    // S-5: cabeceras «Authorization: <valor>» (sin distinguir mayúsculas); se conservan el nombre y el separador y solo se sustituye el valor hasta el final de la línea.
    [GeneratedRegex(@"(authorization:\s*)\S.*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex AuthorizationHeaderRegex();

    public string Redact(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return text;
        }

        try
        {
            // Structured patterns first: a hexadecimal JWT segment must not be redacted alone by S-1
            // before S-3 can replace the whole token.
            var result = JwtRegex().Replace(text, Marker);
            result = AuthorizationHeaderRegex().Replace(result, "$1" + Marker);
            result = KeyValueSecretRegex().Replace(result, "$1$2" + Marker);
            result = BearerTokenRegex().Replace(result, Marker);
            result = HexApiKeyRegex().Replace(result, Marker);
            return result;
        }
        catch (RegexMatchTimeoutException)
        {
            // Never leak the input if a pattern times out.
            return Marker;
        }
    }
}
