using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clarity.Core.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectNameToTasksView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProjectName",
                table: "TasksViews",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProjectName",
                table: "TasksViews");
        }
    }
}
