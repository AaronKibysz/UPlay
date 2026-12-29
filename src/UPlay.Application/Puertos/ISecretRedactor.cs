namespace UPlay.Application.Puertos;

/// <summary>Sustituye secretos por marcadores antes de escribir texto en registros o diagnósticos (RF-09, CA-15).</summary>
public interface ISecretRedactor
{
    string Redact(string text);
}
