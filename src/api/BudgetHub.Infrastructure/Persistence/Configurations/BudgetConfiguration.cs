using BudgetHub.Domain.Budgets;
using BudgetHub.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BudgetHub.Infrastructure.Persistence.Configurations;

internal sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.ToTable("Budgets", table => table.HasCheckConstraint(
            "CK_Budgets_Totals",
            "[TotalNRR] >= 0 AND [TotalMRR] >= 0 AND [TotalCapex] >= 0"));

        builder.HasKey(b => b.BudgetId);

        builder.Property(b => b.BudgetName).HasMaxLength(Budget.BudgetNameMaxLength);
        builder.Property(b => b.OpportunityId).HasMaxLength(Budget.OpportunityIdMaxLength);
        builder.Property(b => b.OrderParent).HasMaxLength(Budget.OrderParentMaxLength);
        builder.Property(b => b.Account).HasMaxLength(Budget.AccountMaxLength);
        builder.Property(b => b.Description).HasMaxLength(Budget.DescriptionMaxLength);
        builder.Property(b => b.TotalNRR).HasPrecision(18, 2);
        builder.Property(b => b.TotalMRR).HasPrecision(18, 2);
        builder.Property(b => b.TotalCapex).HasPrecision(18, 2);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasIndex(b => b.BudgetName);
        builder.HasIndex(b => b.OpportunityId);
        builder.HasIndex(b => b.Account);
        builder.HasIndex(b => b.CreatedDate);

        builder.HasOne<AppUser>().WithMany().HasForeignKey(b => b.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(b => b.UpdatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(b => b.DeletedBy).OnDelete(DeleteBehavior.Restrict);

        // Hides soft-deleted budgets from every query by default.
        builder.HasQueryFilter(b => !b.IsDeleted);
    }
}