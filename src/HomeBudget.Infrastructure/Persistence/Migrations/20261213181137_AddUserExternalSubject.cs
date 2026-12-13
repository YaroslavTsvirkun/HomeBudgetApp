using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeBudget.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213181137_AddUserExternalSubject : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "external_subject",
            schema: "budget",
            table: "users",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_users_external_subject",
            schema: "budget",
            table: "users",
            column: "external_subject",
            unique: true,
            filter: "external_subject IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_users_external_subject",
            schema: "budget",
            table: "users");

        migrationBuilder.DropColumn(
            name: "external_subject",
            schema: "budget",
            table: "users");
    }
}
