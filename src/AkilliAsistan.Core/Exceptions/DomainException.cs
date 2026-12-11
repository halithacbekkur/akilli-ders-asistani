namespace AkilliAsistan.Core.Exceptions;

/// <summary>
/// İş kuralları ihlal edildiğinde fırlatılan temel domain istisnası.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
