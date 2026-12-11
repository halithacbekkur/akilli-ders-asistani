namespace AkilliAsistan.Core.Exceptions;

/// <summary>
/// İstenen kayıt veritabanında bulunamadığında fırlatılır.
/// </summary>
public class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message)
    {
    }
}
