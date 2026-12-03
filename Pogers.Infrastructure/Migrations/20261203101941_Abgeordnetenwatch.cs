using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pogers.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Abgeordnetenwatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Alte Abstimmungen aus der XLSX haben keine Id bei abgeordnetenwatch, der naechste Lauf holt alle neu
            migrationBuilder.Sql("DELETE FROM Stimmen; DELETE FROM Abstimmungen;");

            migrationBuilder.DropIndex(
                name: "IX_Abstimmungen_Wahlperiode_Sitzungsnr_Abstimmnr",
                table: "Abstimmungen");

            migrationBuilder.RenameColumn(
                name: "Thema",
                table: "Abstimmungen",
                newName: "Themen");

            migrationBuilder.DropColumn(
                name: "Abstimmnr",
                table: "Abstimmungen");

            migrationBuilder.AddColumn<int>(
                name: "AbgeordnetenwatchId",
                table: "Abstimmungen",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FraktionId",
                table: "Stimmen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AbgeordnetenwatchMandatId",
                table: "PersonWahlperioden",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Sitzungsnr",
                table: "Abstimmungen",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<bool>(
                name: "Angenommen",
                table: "Abstimmungen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Erklaerung",
                table: "Abstimmungen",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Stimmen_FraktionId",
                table: "Stimmen",
                column: "FraktionId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonWahlperioden_AbgeordnetenwatchMandatId",
                table: "PersonWahlperioden",
                column: "AbgeordnetenwatchMandatId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Abstimmungen_AbgeordnetenwatchId",
                table: "Abstimmungen",
                column: "AbgeordnetenwatchId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Stimmen_Fraktionen_FraktionId",
                table: "Stimmen",
                column: "FraktionId",
                principalTable: "Fraktionen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Ohne Sitzung und Nummer passen die Abstimmungen nicht in das alte Schema
            migrationBuilder.Sql("DELETE FROM Stimmen; DELETE FROM Abstimmungen;");

            migrationBuilder.DropForeignKey(
                name: "FK_Stimmen_Fraktionen_FraktionId",
                table: "Stimmen");

            migrationBuilder.DropIndex(
                name: "IX_Stimmen_FraktionId",
                table: "Stimmen");

            migrationBuilder.DropIndex(
                name: "IX_PersonWahlperioden_AbgeordnetenwatchMandatId",
                table: "PersonWahlperioden");

            migrationBuilder.DropIndex(
                name: "IX_Abstimmungen_AbgeordnetenwatchId",
                table: "Abstimmungen");

            migrationBuilder.DropColumn(
                name: "FraktionId",
                table: "Stimmen");

            migrationBuilder.DropColumn(
                name: "AbgeordnetenwatchMandatId",
                table: "PersonWahlperioden");

            migrationBuilder.DropColumn(
                name: "Angenommen",
                table: "Abstimmungen");

            migrationBuilder.DropColumn(
                name: "Erklaerung",
                table: "Abstimmungen");

            migrationBuilder.RenameColumn(
                name: "Themen",
                table: "Abstimmungen",
                newName: "Thema");

            migrationBuilder.DropColumn(
                name: "AbgeordnetenwatchId",
                table: "Abstimmungen");

            migrationBuilder.AddColumn<int>(
                name: "Abstimmnr",
                table: "Abstimmungen",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<int>(
                name: "Sitzungsnr",
                table: "Abstimmungen",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Abstimmungen_Wahlperiode_Sitzungsnr_Abstimmnr",
                table: "Abstimmungen",
                columns: new[] { "Wahlperiode", "Sitzungsnr", "Abstimmnr" },
                unique: true);
        }
    }
}
