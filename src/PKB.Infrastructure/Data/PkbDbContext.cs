using Microsoft.EntityFrameworkCore;
using PKB.Domain.Entities;
using PKB.Domain.Interfaces;

namespace PKB.Infrastructure.Data;

public class PkbDbContext : DbContext, IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<KnowledgeItem> KnowledgeItems => Set<KnowledgeItem>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<ItemTag> ItemTags => Set<ItemTag>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    public PkbDbContext(DbContextOptions<PkbDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PkbDbContext).Assembly);
    }

    // IUnitOfWork.SaveChangesAsync is satisfied by DbContext.SaveChangesAsync
}
