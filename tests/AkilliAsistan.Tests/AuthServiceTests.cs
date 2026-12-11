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

        var profile = await auth.RegisterAsync(new RegisterRequest("Ali Veli", "Ali@Firat.Edu.Tr", "gizli123", 45));

        Assert.Equal("ali@firat.edu.tr", profile.Email);
        Assert.Equal(45, profile.DefaultReminderMinutes);

        var userInDb = await db.Users.SingleAsync();
        Assert.NotEqual("gizli123", userInDb.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("gizli123", userInDb.PasswordHash));
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailExists_ShouldThrowValidationException()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);

        await auth.RegisterAsync(new RegisterRequest("Ali", "test@firat.edu.tr", "123456"));

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.RegisterAsync(new RegisterRequest("Veli", "TEST@firat.edu.tr", "654321")));
    }

    [Fact]
    public async Task LoginAsync_ShouldVerifyCredentials()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        await auth.RegisterAsync(new RegisterRequest("Ayşe", "ayse@firat.edu.tr", "sifre99"));

        var loggedIn = await auth.LoginAsync(new LoginRequest("ayse@firat.edu.tr", "sifre99"));
        Assert.Equal("Ayşe", loggedIn.FullName);

        await Assert.ThrowsAsync<UnauthorizedDomainException>(() =>
            auth.LoginAsync(new LoginRequest("ayse@firat.edu.tr", "yanlis")));
    }
}
