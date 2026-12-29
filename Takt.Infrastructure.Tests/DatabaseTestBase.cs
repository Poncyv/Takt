using Microsoft.EntityFrameworkCore;

namespace Takt.Infrastructure.Tests;

public abstract class DatabaseTestBase
{
    private const string ConnectionString = "Host=localhost;Port=5432;Database=Takt_test;Username=postgres;Password=dev";

    protected static TaktDbContext CreateTaktDbContext()
    {
        var options = new DbContextOptionsBuilder<TaktDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        
        return new TaktDbContext(options);
    }
}