using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HabitTracker.API.Migrations
{
    /// <inheritdoc />
    public partial class AddQuotexGoal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DailyGoalPercent",
                table: "QuotexAccounts",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 8m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DailyGoalPercent",
                table: "QuotexAccounts");
        }
    }
}
