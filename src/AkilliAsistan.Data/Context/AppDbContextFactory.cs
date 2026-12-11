using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace AkilliAsistan.Data.Context;

/// <summary>
/// EF Core CLI (migration) işlemleri için tasarım zamanı DbContext üreticisi.
/// Bağlantı dizesini User Secrets veya DATABASE_URL ortam değişkeninden okur.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<AppDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var rawConnection = configuration.GetConnectionString("DefaultConnection")
            ?? configuration["DATABASE_URL"];

        if (string.IsNullOrWhiteSpace(rawConnection))
        {
            throw new InvalidOperationException(
                "Neon bağlantı dizesi bulunamadı. Lütfen 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\"' komutunu çalıştırın veya DATABASE_URL ortam değişkenini tanımlayın.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(ConnectionStringHelper.Normalize(rawConnection));

        return new AppDbContext(optionsBuilder.Options);
    }
}
