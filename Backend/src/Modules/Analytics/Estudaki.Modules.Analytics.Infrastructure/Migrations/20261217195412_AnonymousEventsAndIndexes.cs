using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Estudaki.Modules.Analytics.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AnonymousEventsAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "SessionId",
                schema: "Analytics",
                table: "QuestionViews",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "SessionId",
                schema: "Analytics",
                table: "QuestionAttempts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateIndex(
                name: "IX_VisitorSessions_StartedAt",
                schema: "Analytics",
                table: "VisitorSessions",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionViews_CreatedAt",
                schema: "Analytics",
                table: "QuestionViews",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionAttempts_CreatedAt",
                schema: "Analytics",
                table: "QuestionAttempts",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VisitorSessions_StartedAt",
                schema: "Analytics",
                table: "VisitorSessions");

            migrationBuilder.DropIndex(
                name: "IX_QuestionViews_CreatedAt",
                schema: "Analytics",
                table: "QuestionViews");

            migrationBuilder.DropIndex(
                name: "IX_QuestionAttempts_CreatedAt",
                schema: "Analytics",
                table: "QuestionAttempts");

            migrationBuilder.AlterColumn<Guid>(
                name: "SessionId",
                schema: "Analytics",
                table: "QuestionViews",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "SessionId",
                schema: "Analytics",
                table: "QuestionAttempts",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
