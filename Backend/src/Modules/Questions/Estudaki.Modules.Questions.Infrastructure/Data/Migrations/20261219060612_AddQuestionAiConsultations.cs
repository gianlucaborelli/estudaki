using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Estudaki.Modules.Questions.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionAiConsultations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuestionAiConsultations",
                schema: "Questions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionId = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    PublicNoticeId = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Error = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    RequestedBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionAiConsultations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QuestionAiConsultationDecisions",
                schema: "Questions",
                columns: table => new
                {
                    ConsultationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Field = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Decision = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    DecidedBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionAiConsultationDecisions", x => new { x.ConsultationId, x.Field });
                    table.ForeignKey(
                        name: "FK_QuestionAiConsultationDecisions_QuestionAiConsultations_Con~",
                        column: x => x.ConsultationId,
                        principalSchema: "Questions",
                        principalTable: "QuestionAiConsultations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestionAiConsultations_PublicNoticeId_Status",
                schema: "Questions",
                table: "QuestionAiConsultations",
                columns: new[] { "PublicNoticeId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_QuestionAiConsultations_QuestionId_RequestedAt",
                schema: "Questions",
                table: "QuestionAiConsultations",
                columns: new[] { "QuestionId", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_QuestionAiConsultations_Open",
                schema: "Questions",
                table: "QuestionAiConsultations",
                columns: new[] { "QuestionId", "Type" },
                unique: true,
                filter: "\"Status\" IN ('Pending','AwaitingDecision')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestionAiConsultationDecisions",
                schema: "Questions");

            migrationBuilder.DropTable(
                name: "QuestionAiConsultations",
                schema: "Questions");
        }
    }
}
