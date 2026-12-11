namespace AkilliAsistan.Core.Interfaces;

/// <summary>
/// Oturum açmış aktif öğrenci bilgisini taşır.
/// </summary>
public interface IUserSession
{
    int? CurrentUserId { get; }
    string? CurrentUserEmail { get; }
    string? CurrentUserFullName { get; }
    bool IsAuthenticated { get; }

    void SetUser(int userId, string email, string fullName);
    void Clear();
}
