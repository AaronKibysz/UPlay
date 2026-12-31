using System.Text.RegularExpressions;

namespace UPlay.Application.Credenciales;

/// <summary>Resultado de leer un secreto de la bóveda (RF-15).</summary>
public enum CredentialReadStatus
{
    /// <summary>Secreto disponible en memoria.</summary>
    Found,

    /// <summary>No hay secreto configurado para la clave.</summary>
    NotConfigured,

    /// <summary>El secreto existe pero no puede leerse o descifrarse; debe volver a introducirse.</summary>
    Unreadable
}

/// <summary>Resultado de guardar un secreto en la bóveda.</summary>
public enum CredentialSaveStatus
{
    /// <summary>Guardado correctamente.</summary>
    Saved,

    /// <summary>No se guardó; ver <see cref="CredentialFailureReason"/>.</summary>
    Failed
}

/// <summary>Motivo de dominio de un fallo de la bóveda; nunca contiene el secreto.</summary>
public enum CredentialFailureReason
{
    /// <summary>Sin fallo.</summary>
    None,

    /// <summary>La clave lógica no cumple el formato permitido.</summary>
    InvalidKey,

    /// <summary>El secreto supera el tamaño máximo admitido.</summary>
    SecretTooLarge,

    /// <summary>El usuario canceló la operación.</summary>
    UserCanceled,

    /// <summary>El almacén de credenciales del sistema no está disponible.</summary>
    StoreUnavailable,

    /// <summary>No se pudo cifrar o descifrar el secreto con DPAPI.</summary>
    ProtectionFailed,

    /// <summary>Fallo no clasificado.</summary>
    Unknown
}

/// <summary>Resultado de leer un secreto. El secreto solo vive en memoria y nunca se imprime.</summary>
public sealed record CredentialReadResult(CredentialReadStatus Status, string? Secret)
{
    /// <summary>Representación segura que nunca incluye el secreto.</summary>
    public override string ToString() =>
        $"CredentialReadResult {{ Status = {Status}, Secret = {(Secret is null ? "null" : "<redacted>")} }}";
}

/// <summary>Resultado de guardar un secreto.</summary>
public sealed record CredentialSaveResult(CredentialSaveStatus Status, CredentialFailureReason Reason);

/// <summary>Resultado de eliminar un secreto.</summary>
public sealed record CredentialDeleteResult(bool Succeeded, CredentialFailureReason Reason);

/// <summary>Reglas de validación de claves y secretos de la bóveda (plan.md §4.5).</summary>
public static class CredentialRules
{
    /// <summary>Formato de clave lógica permitida: minúsculas, dígitos, punto, guion y guion bajo; máximo 64 caracteres.</summary>
    public const string KeyPattern = "^[a-z0-9][a-z0-9._-]{0,63}$";

    /// <summary>
    /// Tamaño máximo del secreto en UTF-8 antes de cifrar. Deja margen bajo
    /// <c>CRED_MAX_CREDENTIAL_BLOB_SIZE</c> (2560 bytes) para el sobre de DPAPI.
    /// </summary>
    public const int MaxSecretUtf8Bytes = 2048;

    private static readonly Regex KeyRegex = new(
        KeyPattern,
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Indica si la clave lógica cumple el formato permitido.</summary>
    public static bool IsValidKey(string? key) =>
        !string.IsNullOrEmpty(key) && KeyRegex.IsMatch(key);
}
