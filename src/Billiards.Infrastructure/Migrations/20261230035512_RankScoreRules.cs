using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Billiards.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RankScoreRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RankScoreRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Relation = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RankGap = table.Column<int>(type: "integer", nullable: false),
                    WinnerPoints = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: false),
                    LoserPoints = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RankScoreRules", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RankScoreRules_Relation_RankGap",
                table: "RankScoreRules",
                columns: new[] { "Relation", "RankGap" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RankScoreRules");
        }
    }
}
