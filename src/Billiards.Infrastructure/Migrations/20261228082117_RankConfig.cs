using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Billiards.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RankConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RankLevels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    SeedRating = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RankLevels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScoreRanks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    MinRating = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScoreRanks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RankLevels_Code",
                table: "RankLevels",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScoreRanks_Code",
                table: "ScoreRanks",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScoreRanks_MinRating",
                table: "ScoreRanks",
                column: "MinRating",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RankLevels");

            migrationBuilder.DropTable(
                name: "ScoreRanks");
        }
    }
}
