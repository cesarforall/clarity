using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clarity.Core.Migrations
{
    /// <inheritdoc />
    public partial class AddIsAuthRequiredToSyncState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAuthRequired",
                table: "SyncStates",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsAuthRequired",
                table: "SyncStates");
        }
    }
}
