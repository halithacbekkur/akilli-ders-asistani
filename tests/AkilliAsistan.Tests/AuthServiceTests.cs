using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_ShouldHashPasswordAndNormalizeEmail()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);

        var profile = await auth.RegisterAsync(new RegisterRequest("Ali Veli", "Ali@Firat.Edu.Tr", "gizli1234", 45));

        Assert.Equal("ali@firat.edu.tr", profile.Email);
        Assert.Equal(45, profile.DefaultReminderMinutes);

        var userInDb = await db.Users.SingleAsync();
        Assert.NotEqual("gizli1234", userInDb.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("gizli1234", userInDb.PasswordHash));
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailExists_ShouldThrowValidationException()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);

        await auth.RegisterAsync(new RegisterRequest("Ali", "test@firat.edu.tr", "12345678"));

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.RegisterAsync(new RegisterRequest("Veli", "TEST@firat.edu.tr", "87654321")));
    }

    [Fact]
    public async Task LoginAsync_ShouldVerifyCredentials()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        await auth.RegisterAsync(new RegisterRequest("Ayşe", "ayse@firat.edu.tr", "sifre9999"));

        var loggedIn = await auth.LoginAsync(new LoginRequest("ayse@firat.edu.tr", "sifre9999"));
        Assert.Equal("Ayşe", loggedIn.FullName);

        await Assert.ThrowsAsync<UnauthorizedDomainException>(() =>
            auth.LoginAsync(new LoginRequest("ayse@firat.edu.tr", "yanlis")));
    }

    [Fact]
    public async Task UpdateFullNameAsync_ShouldPersistTrimmedName()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var created = await auth.RegisterAsync(new RegisterRequest("Ali Veli", "ali@firat.edu.tr", "sifre1234"));

        var updated = await auth.UpdateFullNameAsync(created.Id, "  Halit Hacıbekkür  ");
        Assert.Equal("Halit Hacıbekkür", updated.FullName);

        var reloaded = await auth.GetProfileAsync(created.Id);
        Assert.Equal("Halit Hacıbekkür", reloaded.FullName);
    }

    [Fact]
    public async Task ChangePasswordAsync_ShouldVerifyCurrentAndSaveNewHash()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var created = await auth.RegisterAsync(new RegisterRequest("Zeynep", "zeynep@firat.edu.tr", "eski12345"));

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.ChangePasswordAsync(created.Id, "yanlis123", "yeni98765"));

        await auth.ChangePasswordAsync(created.Id, "eski12345", "yeni98765");

        var loggedIn = await auth.LoginAsync(new LoginRequest("zeynep@firat.edu.tr", "yeni98765"));
        Assert.Equal(created.Id, loggedIn.Id);
    }
}
