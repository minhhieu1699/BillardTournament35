using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Billiards.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MatchRankBefore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RankBeforeA",
                table: "Matches",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RankBeforeB",
                table: "Matches",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RankBeforeA",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "RankBeforeB",
                table: "Matches");
        }
    }
}
