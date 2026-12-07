using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pogers.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class QuelleUrlFuerBesucher : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Die Api von abgeordnetenwatch liefert ihre eigene Adresse, fuer Besucher ist es www
            migrationBuilder.Sql(
                "UPDATE Abstimmungen SET QuelleUrl = replace(QuelleUrl, 'https://api.abgeordnetenwatch.de/', 'https://www.abgeordnetenwatch.de/') " +
                "WHERE QuelleUrl LIKE 'https://api.abgeordnetenwatch.de/%';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Die alte Adresse war fuer Besucher ein 404, zurueck gibt es nichts zu tun
        }
    }
}
