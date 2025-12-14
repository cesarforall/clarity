using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clarity.Core.Data;

public class ClarityDbContextFactory : IDesignTimeDbContextFactory<ClarityDbContext>
{
    public ClarityDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ClarityDbContext>();

        // Use SQLite for design-time migrations
        optionsBuilder.UseSqlite("Data Source=clarity.db");

        return new ClarityDbContext(optionsBuilder.Options);
    }
}
