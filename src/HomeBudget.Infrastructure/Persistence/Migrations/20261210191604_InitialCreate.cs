using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeBudget.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "budget");

        migrationBuilder.EnsureSchema(
            name: "security");

        migrationBuilder.CreateTable(
            name: "audit_entries",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                household_id = table.Column<Guid>(type: "uuid", nullable: true),
                entity_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                action = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                changes = table.Column<byte[]>(type: "bytea", nullable: false),
                signature = table.Column<byte[]>(type: "bytea", nullable: false),
                signature_algorithm = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_entries", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "data_encryption_keys",
            schema: "security",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                kem_algorithm = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                encapsulation = table.Column<byte[]>(type: "bytea", nullable: false),
                master_key_fingerprint = table.Column<byte[]>(type: "bytea", maxLength: 32, nullable: false),
                attestation = table.Column<byte[]>(type: "bytea", nullable: false),
                attestation_algorithm = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                retired_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_data_encryption_keys", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "users",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                display_name = table.Column<byte[]>(type: "bytea", nullable: false),
                email = table.Column<byte[]>(type: "bytea", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                email_index = table.Column<byte[]>(type: "bytea", maxLength: 32, nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                modified_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
                table.ForeignKey(
                    name: "fk_users_users_created_by_id",
                    column: x => x.created_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_users_users_modified_by_id",
                    column: x => x.modified_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "households",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                base_currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                modified_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_households", x => x.id);
                table.ForeignKey(
                    name: "fk_households_users_created_by_id",
                    column: x => x.created_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_households_users_modified_by_id",
                    column: x => x.modified_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "categories",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                household_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                color = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: true),
                icon = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                is_archived = table.Column<bool>(type: "boolean", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                modified_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_categories", x => x.id);
                table.CheckConstraint("ck_categories_kind", "kind IN ('Income', 'Expense')");
                table.ForeignKey(
                    name: "fk_categories_categories_parent_id",
                    column: x => x.parent_id,
                    principalSchema: "budget",
                    principalTable: "categories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_categories_households_household_id",
                    column: x => x.household_id,
                    principalSchema: "budget",
                    principalTable: "households",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_categories_users_created_by_id",
                    column: x => x.created_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_categories_users_modified_by_id",
                    column: x => x.modified_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "household_members",
            schema: "budget",
            columns: table => new
            {
                household_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                joined_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_household_members", x => new { x.household_id, x.user_id });
                table.ForeignKey(
                    name: "fk_household_members_households_household_id",
                    column: x => x.household_id,
                    principalSchema: "budget",
                    principalTable: "households",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_household_members_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "transactions",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                household_id = table.Column<Guid>(type: "uuid", nullable: false),
                category_id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_on = table.Column<DateOnly>(type: "date", nullable: false),
                note = table.Column<byte[]>(type: "bytea", nullable: true),
                recorded_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                deleted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                deleted_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                payee = table.Column<byte[]>(type: "bytea", nullable: true),
                payment_method = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                source = table.Column<byte[]>(type: "bytea", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                modified_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_transactions", x => x.id);
                table.CheckConstraint("ck_transactions_amount_positive", "amount > 0");
                table.CheckConstraint("ck_transactions_kind", "kind IN ('Income', 'Expense')");
                table.ForeignKey(
                    name: "fk_transactions_categories_category_id",
                    column: x => x.category_id,
                    principalSchema: "budget",
                    principalTable: "categories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_transactions_households_household_id",
                    column: x => x.household_id,
                    principalSchema: "budget",
                    principalTable: "households",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_transactions_users_created_by_id",
                    column: x => x.created_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_transactions_users_deleted_by_id",
                    column: x => x.deleted_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_transactions_users_modified_by_id",
                    column: x => x.modified_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_transactions_users_recorded_by_id",
                    column: x => x.recorded_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_audit_entries_actor_id",
            schema: "budget",
            table: "audit_entries",
            column: "actor_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_entries_entity_type_entity_id",
            schema: "budget",
            table: "audit_entries",
            columns: new[] { "entity_type", "entity_id" });

        migrationBuilder.CreateIndex(
            name: "ix_audit_entries_household_id_occurred_at_utc",
            schema: "budget",
            table: "audit_entries",
            columns: new[] { "household_id", "occurred_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_categories_created_by_id",
            schema: "budget",
            table: "categories",
            column: "created_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_categories_household_id_kind_parent_id_name",
            schema: "budget",
            table: "categories",
            columns: new[] { "household_id", "kind", "parent_id", "name" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.CreateIndex(
            name: "ix_categories_modified_by_id",
            schema: "budget",
            table: "categories",
            column: "modified_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_categories_parent_id",
            schema: "budget",
            table: "categories",
            column: "parent_id");

        migrationBuilder.CreateIndex(
            name: "ix_data_encryption_keys_is_active",
            schema: "security",
            table: "data_encryption_keys",
            column: "is_active",
            unique: true,
            filter: "is_active");

        migrationBuilder.CreateIndex(
            name: "ix_household_members_user_id",
            schema: "budget",
            table: "household_members",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_households_created_by_id",
            schema: "budget",
            table: "households",
            column: "created_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_households_modified_by_id",
            schema: "budget",
            table: "households",
            column: "modified_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_category_id",
            schema: "budget",
            table: "transactions",
            column: "category_id");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_created_by_id",
            schema: "budget",
            table: "transactions",
            column: "created_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_deleted_by_id",
            schema: "budget",
            table: "transactions",
            column: "deleted_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_household_id_occurred_on",
            schema: "budget",
            table: "transactions",
            columns: new[] { "household_id", "occurred_on" },
            filter: "NOT is_deleted");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_modified_by_id",
            schema: "budget",
            table: "transactions",
            column: "modified_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_recorded_by_id",
            schema: "budget",
            table: "transactions",
            column: "recorded_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_users_created_by_id",
            schema: "budget",
            table: "users",
            column: "created_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_users_email_index",
            schema: "budget",
            table: "users",
            column: "email_index",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_users_modified_by_id",
            schema: "budget",
            table: "users",
            column: "modified_by_id");

        // The audit log is append-only: signed entries must never be altered or removed,
        // not even by someone with direct SQL access through the application role.
        migrationBuilder.Sql("""
            CREATE FUNCTION budget.prevent_audit_mutation() RETURNS trigger
            LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'budget.audit_entries is append-only (% is not allowed)', TG_OP
                    USING ERRCODE = 'insufficient_privilege';
            END;
            $$;

            CREATE TRIGGER trg_audit_entries_append_only
                BEFORE UPDATE OR DELETE ON budget.audit_entries
                FOR EACH ROW EXECUTE FUNCTION budget.prevent_audit_mutation();

            CREATE TRIGGER trg_audit_entries_no_truncate
                BEFORE TRUNCATE ON budget.audit_entries
                FOR EACH STATEMENT EXECUTE FUNCTION budget.prevent_audit_mutation();
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TRIGGER IF EXISTS trg_audit_entries_no_truncate ON budget.audit_entries;
            DROP TRIGGER IF EXISTS trg_audit_entries_append_only ON budget.audit_entries;
            DROP FUNCTION IF EXISTS budget.prevent_audit_mutation();
            """);

        migrationBuilder.DropTable(
            name: "audit_entries",
            schema: "budget");

        migrationBuilder.DropTable(
            name: "data_encryption_keys",
            schema: "security");

        migrationBuilder.DropTable(
            name: "household_members",
            schema: "budget");

        migrationBuilder.DropTable(
            name: "transactions",
            schema: "budget");

        migrationBuilder.DropTable(
            name: "categories",
            schema: "budget");

        migrationBuilder.DropTable(
            name: "households",
            schema: "budget");

        migrationBuilder.DropTable(
            name: "users",
            schema: "budget");
    }
}
