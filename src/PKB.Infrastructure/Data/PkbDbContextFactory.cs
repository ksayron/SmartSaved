using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PKB.Infrastructure.Data;

public class PkbDbContextFactory : IDesignTimeDbContextFactory<PkbDbContext>
{
    public PkbDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PkbDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=pkb;Username=postgres;Password=postgres");
        return new PkbDbContext(optionsBuilder.Options);
    }
}
