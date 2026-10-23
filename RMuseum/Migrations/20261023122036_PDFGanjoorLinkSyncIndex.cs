using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMuseum.Migrations
{
    /// <inheritdoc />
    public partial class PDFGanjoorLinkSyncIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_PDFGanjoorLinks_ReviewResult_Synchronized",
                table: "PDFGanjoorLinks",
                columns: new[] { "ReviewResult", "Synchronized" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PDFGanjoorLinks_ReviewResult_Synchronized",
                table: "PDFGanjoorLinks");
        }
    }
}
