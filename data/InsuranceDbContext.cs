using Microsoft.EntityFrameworkCore;

public sealed class InsuranceDbContext(DbContextOptions<InsuranceDbContext> options) : DbContext(options)
{
    public const int CommandTimeoutSeconds = 15;

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();

    public static DbContextOptions<InsuranceDbContext> CreateOptions(string connectionString) =>
        new DbContextOptionsBuilder<InsuranceDbContext>()
            .UseSqlServer(connectionString, sql => sql.CommandTimeout(CommandTimeoutSeconds))
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);
    }
}
