using System.Net.Mail;
using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Services.Implementations;

public sealed class AuthService : IAuthService
{
    private readonly AppDbContext _db;

    public AuthService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<UserProfileDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        var fullName = request.FullName?.Trim() ?? string.Empty;
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(fullName))
        {
            errors.Add("Ad soyad alanı boş bırakılamaz.");
        }
        else if (fullName.Length > 100)
        {
            errors.Add("Ad soyad en fazla 100 karakter olabilir.");
        }

        if (!IsValidEmail(email))
        {
            errors.Add("Geçerli bir e-posta adresi giriniz.");
        }
        else if (email.Length > 150)
        {
            errors.Add("E-posta adresi en fazla 150 karakter olabilir.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            errors.Add("Şifre en az 8 karakter olmalıdır.");
        }

        if (request.DefaultReminderMinutes < 0 || request.DefaultReminderMinutes > 240)
        {
            errors.Add("Varsayılan hatırlatma süresi 0 ile 240 dakika arasında olmalıdır.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        bool emailExists = await _db.Users.AnyAsync(u => u.Email == email, cancellationToken);
        if (emailExists)
        {
            throw new ValidationException("Bu e-posta adresi ile kayıtlı bir hesap zaten mevcut.");
        }

        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12),
            DefaultReminderMinutes = request.DefaultReminderMinutes
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        return MapProfile(user);
    }

    public async Task<UserProfileDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationException("E-posta ve şifre alanları zorunludur.");
        }

        var user = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedDomainException("E-posta adresi veya şifre hatalı.");
        }

        return MapProfile(user);
    }

    public async Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı hesabı bulunamadı.");

        return MapProfile(user);
    }

    public async Task<UserProfileDto> UpdateDefaultReminderAsync(
        int userId,
        int defaultReminderMinutes,
        CancellationToken cancellationToken = default)
    {
        if (defaultReminderMinutes < 0 || defaultReminderMinutes > 240)
        {
            throw new ValidationException("Varsayılan hatırlatma süresi 0 ile 240 dakika arasında olmalıdır.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı hesabı bulunamadı.");

        user.DefaultReminderMinutes = defaultReminderMinutes;
        await _db.SaveChangesAsync(cancellationToken);

        return MapProfile(user);
    }

    public async Task<UserProfileDto> UpdateFullNameAsync(
        int userId,
        string fullName,
        CancellationToken cancellationToken = default)
    {
        var trimmed = fullName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length < 2)
        {
            throw new ValidationException("Ad soyad en az 2 karakter olmalıdır.");
        }
        if (trimmed.Length > 100)
        {
            throw new ValidationException("Ad soyad en fazla 100 karakter olabilir.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı hesabı bulunamadı.");

        user.FullName = trimmed;
        await _db.SaveChangesAsync(cancellationToken);

        return MapProfile(user);
    }

    public async Task ChangePasswordAsync(
        int userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(currentPassword))
        {
            throw new ValidationException("Mevcut şifrenizi girmelisiniz.");
        }

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
        {
            throw new ValidationException("Yeni şifre en az 8 karakter olmalıdır.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı hesabı bulunamadı.");

        if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
        {
            throw new ValidationException("Mevcut şifre hatalı.");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 12);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(email);
            return string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static UserProfileDto MapProfile(User user)
        => new(user.Id, user.FullName, user.Email, user.DefaultReminderMinutes, user.CreatedAt);
}
