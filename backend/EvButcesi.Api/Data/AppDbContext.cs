using EvButcesi.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EvButcesi.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Household> Households => Set<Household>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<FinancialTransaction> Transactions => Set<FinancialTransaction>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<RecurringBill> RecurringBills => Set<RecurringBill>();
    public DbSet<ShoppingItem> ShoppingItems => Set<ShoppingItem>();
    public DbSet<QuickTemplate> QuickTemplates => Set<QuickTemplate>();
    public DbSet<RateAlert> RateAlerts => Set<RateAlert>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Household>(entity =>
        {
            entity.HasIndex(h => h.InviteCode).IsUnique();
        });

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.HasOne(u => u.Household)
                  .WithMany(h => h.Members)
                  .HasForeignKey(u => u.HouseholdId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Category>(entity =>
        {
            entity.HasOne(c => c.Household)
                  .WithMany(h => h.Categories)
                  .HasForeignKey(c => c.HouseholdId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SavingsGoal>(entity =>
        {
            entity.HasOne(g => g.Household)
                  .WithMany(h => h.SavingsGoals)
                  .HasForeignKey(g => g.HouseholdId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<FinancialTransaction>(entity =>
        {
            entity.HasOne(t => t.Household)
                  .WithMany(h => h.Transactions)
                  .HasForeignKey(t => t.HouseholdId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.User)
                  .WithMany()
                  .HasForeignKey(t => t.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Category)
                  .WithMany()
                  .HasForeignKey(t => t.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.SavingsGoal)
                  .WithMany()
                  .HasForeignKey(t => t.SavingsGoalId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(t => new { t.HouseholdId, t.TransactionDate });
        });

        builder.Entity<RecurringBill>(entity =>
        {
            entity.HasOne(b => b.Household)
                  .WithMany(h => h.RecurringBills)
                  .HasForeignKey(b => b.HouseholdId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.Category)
                  .WithMany()
                  .HasForeignKey(b => b.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ShoppingItem>(entity =>
        {
            entity.HasOne(s => s.Household)
                  .WithMany()
                  .HasForeignKey(s => s.HouseholdId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(s => s.CreatedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.Category)
                  .WithMany()
                  .HasForeignKey(s => s.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<QuickTemplate>(entity =>
        {
            entity.HasOne(q => q.Household)
                  .WithMany()
                  .HasForeignKey(q => q.HouseholdId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(q => q.Category)
                  .WithMany()
                  .HasForeignKey(q => q.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RateAlert>(entity =>
        {
            entity.HasOne(a => a.Household)
                  .WithMany()
                  .HasForeignKey(a => a.HouseholdId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
