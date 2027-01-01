using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Estudaki.Modules.Ai.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddConsultationComplements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConsultationComplements",
                schema: "Ai",
                columns: table => new
                {
                    ConsultationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    PromptName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PromptHash = table.Column<string>(type: "char(64)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultationComplements", x => new { x.ConsultationId, x.Position });
                    table.ForeignKey(
                        name: "FK_ConsultationComplements_Consultations_ConsultationId",
                        column: x => x.ConsultationId,
                        principalSchema: "Ai",
                        principalTable: "Consultations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConsultationComplements_PromptName_PromptHash",
                schema: "Ai",
                table: "ConsultationComplements",
                columns: new[] { "PromptName", "PromptHash" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsultationComplements",
                schema: "Ai");
        }
    }
}
