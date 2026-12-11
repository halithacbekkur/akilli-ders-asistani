namespace AkilliAsistan.Core.Exceptions;

/// <summary>
/// Kimlik doğrulama veya kullanıcı erişim yetkisi ihlallerinde fırlatılır.
/// </summary>
public class UnauthorizedDomainException : DomainException
{
    public UnauthorizedDomainException(string message) : base(message)
    {
    }
}
