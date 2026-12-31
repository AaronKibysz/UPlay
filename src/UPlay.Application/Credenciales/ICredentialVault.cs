namespace UPlay.Application.Credenciales;

/// <summary>
/// Custodia de claves y tokens (RF-15, plan.md §4.5). Los secretos se guardan solo mediante
/// Windows Credential Manager y DPAPI; nunca en la base de datos, copias, configuración,
/// registros ni diagnósticos. La clave es un identificador lógico no secreto.
/// </summary>
public interface ICredentialVault
{
    /// <summary>Guarda o sustituye el secreto asociado a <paramref name="key"/>.</summary>
    Task<CredentialSaveResult> SaveAsync(string key, string secret, CancellationToken ct);

    /// <summary>Lee el secreto asociado a <paramref name="key"/>; <see cref="CredentialReadResult.Secret"/> solo vive en memoria.</summary>
    Task<CredentialReadResult> ReadAsync(string key, CancellationToken ct);

    /// <summary>Elimina el secreto asociado a <paramref name="key"/>.</summary>
    Task<CredentialDeleteResult> DeleteAsync(string key, CancellationToken ct);
}
