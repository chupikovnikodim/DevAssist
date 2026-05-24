using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DevAssist.Api.Persistence;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<DevAssistDbContext>
{
    public DevAssistDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<DevAssistDbContext>()
            .UseSqlite("Data Source=devassist.db")
            .Options;
        return new DevAssistDbContext(options);
    }
}
