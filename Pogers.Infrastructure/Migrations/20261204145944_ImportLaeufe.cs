using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pogers.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ImportLaeufe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ImportLaeufe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Wahlperiode = table.Column<int>(type: "INTEGER", nullable: false),
                    Beginn = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Ende = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    Erfolgreich = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportLaeufe", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImportLaeufe_Wahlperiode_Erfolgreich",
                table: "ImportLaeufe",
                columns: new[] { "Wahlperiode", "Erfolgreich" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImportLaeufe");
        }
    }
}
