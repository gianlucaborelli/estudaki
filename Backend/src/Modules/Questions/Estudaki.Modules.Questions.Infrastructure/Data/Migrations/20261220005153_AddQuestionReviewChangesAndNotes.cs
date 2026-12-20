using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Estudaki.Modules.Questions.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionReviewChangesAndNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Decision",
                schema: "Questions",
                table: "QuestionAiConsultationDecisions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.CreateTable(
                name: "QuestionAiConsultationChangeDecisions",
                schema: "Questions",
                columns: table => new
                {
                    ChangeId = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ConsultationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Field = table.Column<string>(type: "character varying(60)", nullable: false),
                    Decision = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Removed = table.Column<string>(type: "text", nullable: false),
                    Inserted = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionAiConsultationChangeDecisions", x => new { x.ConsultationId, x.Field, x.ChangeId });
                    table.ForeignKey(
                        name: "FK_QuestionAiConsultationChangeDecisions_QuestionAiConsultatio~",
                        columns: x => new { x.ConsultationId, x.Field },
                        principalSchema: "Questions",
                        principalTable: "QuestionAiConsultationDecisions",
                        principalColumns: new[] { "ConsultationId", "Field" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuestionReviewNotes",
                schema: "Questions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TargetId = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Field = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Removed = table.Column<string>(type: "text", nullable: false),
                    Inserted = table.Column<string>(type: "text", nullable: false),
                    ContextBefore = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    ContextAfter = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ConsultationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionReviewNotes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestionReviewNotes_TargetType_TargetId",
                schema: "Questions",
                table: "QuestionReviewNotes",
                columns: new[] { "TargetType", "TargetId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestionAiConsultationChangeDecisions",
                schema: "Questions");

            migrationBuilder.DropTable(
                name: "QuestionReviewNotes",
                schema: "Questions");

            migrationBuilder.AlterColumn<string>(
                name: "Decision",
                schema: "Questions",
                table: "QuestionAiConsultationDecisions",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);
        }
    }
}
