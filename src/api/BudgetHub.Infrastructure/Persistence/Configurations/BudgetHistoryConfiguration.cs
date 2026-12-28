using BudgetHub.Domain.Budgets;
using BudgetHub.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BudgetHub.Infrastructure.Persistence.Configurations;

internal sealed class BudgetHistoryConfiguration : IEntityTypeConfiguration<BudgetHistory>
{
    public void Configure(EntityTypeBuilder<BudgetHistory> builder)
    {
        builder.ToTable("BudgetHistory");
        builder.HasKey(h => h.BudgetHistoryId);

        builder.Property(h => h.Action).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(h => new { h.BudgetId, h.ChangedDate });

        builder.HasOne(h => h.Budget).WithMany().HasForeignKey(h => h.BudgetId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(h => h.ChangedBy).OnDelete(DeleteBehavior.Restrict);
    }
}