using AkilliAsistan.Core.Interfaces;

namespace AkilliAsistan.Services.Implementations;

public sealed class UserSession : IUserSession
{
    public int? CurrentUserId { get; private set; }
    public string? CurrentUserEmail { get; private set; }
    public string? CurrentUserFullName { get; private set; }
    public bool IsAuthenticated => CurrentUserId.HasValue;

    public void SetUser(int userId, string email, string fullName)
    {
        CurrentUserId = userId;
        CurrentUserEmail = email;
        CurrentUserFullName = fullName;
    }

    public void Clear()
    {
        CurrentUserId = null;
        CurrentUserEmail = null;
        CurrentUserFullName = null;
    }
}
