using BudgetTracker.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace BudgetTracker.DataAccess.Context;

/// <summary>
/// SQLite veritabanı için EF Core DbContext sınıfı (NFR-02, NFR-04).
/// </summary>
public class BudgetTrackerDbContext : DbContext
{
    public BudgetTrackerDbContext(DbContextOptions<BudgetTrackerDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<BudgetLimit> BudgetLimits => Set<BudgetLimit>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<Badge> Badges => Set<Badge>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Username).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(200);
            entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(64);
            entity.HasIndex(u => u.Email).IsUnique();
        });

        // Transaction
        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Description).HasMaxLength(300);
            entity.HasIndex(t => new { t.UserId, t.Date });
            entity.HasOne(t => t.User)
                  .WithMany(u => u.Transactions)
                  .HasForeignKey(t => t.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // BudgetLimit (her kullanıcının her kategori için en fazla 1 limiti olabilir - FR-06.1)
        modelBuilder.Entity<BudgetLimit>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.HasIndex(l => new { l.UserId, l.Category }).IsUnique();
            entity.HasOne(l => l.User)
                  .WithMany(u => u.BudgetLimits)
                  .HasForeignKey(l => l.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // SavingsGoal
        modelBuilder.Entity<SavingsGoal>(entity =>
        {
            entity.HasKey(g => g.Id);
            entity.Property(g => g.Name).IsRequired().HasMaxLength(120);
            entity.HasIndex(g => g.UserId);
            entity.HasOne(g => g.User)
                  .WithMany(u => u.SavingsGoals)
                  .HasForeignKey(g => g.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Badge (her kullanıcı bir rozeti yalnızca bir kez kazanabilir - FR-12.4)
        modelBuilder.Entity<Badge>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Code).IsRequired().HasMaxLength(50);
            entity.Property(b => b.Name).IsRequired().HasMaxLength(100);
            entity.Property(b => b.Description).HasMaxLength(300);
            entity.HasIndex(b => new { b.UserId, b.Code }).IsUnique();
            entity.HasOne(b => b.User)
                  .WithMany(u => u.Badges)
                  .HasForeignKey(b => b.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
