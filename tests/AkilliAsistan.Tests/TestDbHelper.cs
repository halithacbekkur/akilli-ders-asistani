using AkilliAsistan.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Tests;

internal static class TestDbHelper
{
    public static AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new AppDbContext(options);
    }
}
