using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Billiards.Infrastructure;

public class BilliardsDbContextFactory : IDesignTimeDbContextFactory<BilliardsDbContext>
{
    public BilliardsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BilliardsDbContext>()
            .UseNpgsql("Host=localhost;Port=5433;Database=billiards;Username=billiards;Password=billiards")
            .Options;
        return new BilliardsDbContext(options);
    }
}
