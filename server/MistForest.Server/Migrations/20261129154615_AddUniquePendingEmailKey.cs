using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MistForest.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddUniquePendingEmailKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Keep the most recently created pending request for each email before enforcing uniqueness.
            migrationBuilder.Sql(
                """
                DELETE FROM pending_registrations AS older
                USING pending_registrations AS newer
                WHERE older.email_key = newer.email_key
                  AND (
                      older.created_at < newer.created_at
                      OR (older.created_at = newer.created_at AND older.id < newer.id)
                  );
                """
            );

            migrationBuilder.CreateIndex(
                name: "ix_pending_registrations_email_key",
                table: "pending_registrations",
                column: "email_key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_pending_registrations_email_key",
                table: "pending_registrations");
        }
    }
}
