namespace UPlay.Application.Puertos;

/// <summary>Constancia de primer arranque (RF-03, sección 5.1.1 de plan.md). Sin datos sensibles.</summary>
public sealed record FirstRunRecord(DateTimeOffset FirstRunUtc, string LastKnownPath);

public interface IFirstRunStore
{
    /// <summary>Devuelve null si no hay constancia. Lanza <see cref="FirstRunStoreUnavailableException"/> si no es legible.</summary>
    FirstRunRecord? Read();

    void Write(FirstRunRecord record);
}

/// <summary>La constancia existe pero no se puede leer. El arranque la trata como constancia existente.</summary>
public sealed class FirstRunStoreUnavailableException : Exception
{
    public FirstRunStoreUnavailableException()
    {
    }

    public FirstRunStoreUnavailableException(string message) : base(message)
    {
    }

    public FirstRunStoreUnavailableException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
