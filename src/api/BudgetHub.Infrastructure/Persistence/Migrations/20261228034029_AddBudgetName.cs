using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BudgetHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BudgetName",
                table: "Budgets",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Budgets_BudgetName",
                table: "Budgets",
                column: "BudgetName");

            migrationBuilder.Sql(
                "EXEC(N'UPDATE Budgets SET BudgetName = LEFT(Account + N'' - '' + OpportunityId, 200) WHERE BudgetName = N''''')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Budgets_BudgetName",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "BudgetName",
                table: "Budgets");
        }
    }
}
