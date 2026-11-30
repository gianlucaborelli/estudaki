using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Estudaki.Modules.Analytics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionViewContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_QuestionViews_SessionId_QuestionId",
                schema: "Analytics",
                table: "QuestionViews");

            migrationBuilder.AddColumn<string>(
                name: "Context",
                schema: "Analytics",
                table: "QuestionViews",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Direct");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionViews_SessionId_QuestionId_Context",
                schema: "Analytics",
                table: "QuestionViews",
                columns: new[] { "SessionId", "QuestionId", "Context" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_QuestionViews_SessionId_QuestionId_Context",
                schema: "Analytics",
                table: "QuestionViews");

            migrationBuilder.DropColumn(
                name: "Context",
                schema: "Analytics",
                table: "QuestionViews");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionViews_SessionId_QuestionId",
                schema: "Analytics",
                table: "QuestionViews",
                columns: new[] { "SessionId", "QuestionId" },
                unique: true);
        }
    }
}
