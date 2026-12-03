using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FragranceExplorer.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddEncyclopediaIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Perfumes_Family",
                table: "Perfumes",
                column: "Family");

            migrationBuilder.CreateIndex(
                name: "IX_Perfumes_Rating",
                table: "Perfumes",
                column: "Rating");

            migrationBuilder.CreateIndex(
                name: "IX_Perfumes_Slug",
                table: "Perfumes",
                column: "Slug");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Perfumes_Family",
                table: "Perfumes");

            migrationBuilder.DropIndex(
                name: "IX_Perfumes_Rating",
                table: "Perfumes");

            migrationBuilder.DropIndex(
                name: "IX_Perfumes_Slug",
                table: "Perfumes");
        }
    }
}
