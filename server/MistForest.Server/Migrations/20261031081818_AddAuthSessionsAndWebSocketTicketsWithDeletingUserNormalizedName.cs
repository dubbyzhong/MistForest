using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MistForest.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthSessionsAndWebSocketTicketsWithDeletingUserNormalizedName
        : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "normalized_user_name", table: "accounts");

            migrationBuilder.AlterColumn<string>(
                name: "display_name",
                table: "accounts",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text"
            );

            migrationBuilder.CreateTable(
                name: "sessions",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    session_token_hash = table.Column<string>(type: "text", nullable: false),
                    account_entity_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    idle_expires_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    absolute_expires_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    revoked_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_sessions_accounts_account_entity_id",
                        column: x => x.account_entity_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "web_socket_tickets",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    ticket_hash = table.Column<string>(type: "text", nullable: false),
                    account_entity_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    expires_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    consumed_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_web_socket_tickets", x => x.id);
                    table.ForeignKey(
                        name: "fk_web_socket_tickets_accounts_account_entity_id",
                        column: x => x.account_entity_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_accounts_account_id",
                table: "accounts",
                column: "account_id",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_accounts_kind_display_name",
                table: "accounts",
                columns: new[] { "kind", "display_name" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_sessions_account_entity_id",
                table: "sessions",
                column: "account_entity_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_sessions_session_token_hash",
                table: "sessions",
                column: "session_token_hash",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "ix_web_socket_tickets_account_entity_id",
                table: "web_socket_tickets",
                column: "account_entity_id"
            );

            migrationBuilder.CreateIndex(
                name: "ix_web_socket_tickets_ticket_hash",
                table: "web_socket_tickets",
                column: "ticket_hash",
                unique: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "sessions");

            migrationBuilder.DropTable(name: "web_socket_tickets");

            migrationBuilder.DropIndex(name: "ix_accounts_account_id", table: "accounts");

            migrationBuilder.DropIndex(name: "ix_accounts_kind_display_name", table: "accounts");

            migrationBuilder.AlterColumn<string>(
                name: "display_name",
                table: "accounts",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32
            );

            migrationBuilder.AddColumn<string>(
                name: "normalized_user_name",
                table: "accounts",
                type: "text",
                nullable: true
            );
        }
    }
}
