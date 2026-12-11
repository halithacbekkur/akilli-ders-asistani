namespace AkilliAsistan.Core.Exceptions;

/// <summary>
/// Girdi veya model doğrulama hatalarını taşıyan istisna sınıfı.
/// </summary>
public class ValidationException : DomainException
{
    public IReadOnlyList<string> Errors { get; }

    public ValidationException(string error) : base(error)
    {
        Errors = new[] { error };
    }

    public ValidationException(IEnumerable<string> errors)
        : base(string.Join(Environment.NewLine, errors))
    {
        Errors = errors.ToList().AsReadOnly();
    }
}
