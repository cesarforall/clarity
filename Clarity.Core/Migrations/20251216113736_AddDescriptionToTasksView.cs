using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clarity.Core.Migrations
{
    /// <inheritdoc />
    public partial class AddDescriptionToTasksView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "TasksViews",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                table: "TasksViews");
        }
    }
}
