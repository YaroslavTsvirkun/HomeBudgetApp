using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeBudget.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261211191857_AddBudgetsAndRecurringTransactions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "recurring_transaction_id",
            schema: "budget",
            table: "transactions",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "budgets",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                household_id = table.Column<Guid>(type: "uuid", nullable: false),
                category_id = table.Column<Guid>(type: "uuid", nullable: false),
                alert_threshold_percent = table.Column<int>(type: "integer", nullable: false),
                limit_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                limit_currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                modified_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_budgets", x => x.id);
                table.CheckConstraint("ck_budgets_alert_threshold", "alert_threshold_percent BETWEEN 1 AND 100");
                table.CheckConstraint("ck_budgets_limit_positive", "limit_amount > 0");
                table.ForeignKey(
                    name: "fk_budgets_categories_category_id",
                    column: x => x.category_id,
                    principalSchema: "budget",
                    principalTable: "categories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_budgets_households_household_id",
                    column: x => x.household_id,
                    principalSchema: "budget",
                    principalTable: "households",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_budgets_users_created_by_id",
                    column: x => x.created_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_budgets_users_modified_by_id",
                    column: x => x.modified_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "recurring_transactions",
            schema: "budget",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                household_id = table.Column<Guid>(type: "uuid", nullable: false),
                category_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                next_occurrence_on = table.Column<DateOnly>(type: "date", nullable: false),
                occurrence_count = table.Column<int>(type: "integer", nullable: false),
                note = table.Column<byte[]>(type: "bytea", nullable: true),
                counterparty = table.Column<byte[]>(type: "bytea", nullable: true),
                payment_method = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                is_paused = table.Column<bool>(type: "boolean", nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                ends_on = table.Column<DateOnly>(type: "date", nullable: true),
                frequency = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                interval = table.Column<int>(type: "integer", nullable: false),
                starts_on = table.Column<DateOnly>(type: "date", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                modified_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_recurring_transactions", x => x.id);
                table.CheckConstraint("ck_recurring_transactions_amount_positive", "amount > 0");
                table.CheckConstraint("ck_recurring_transactions_frequency", "frequency IN ('Daily', 'Weekly', 'Monthly', 'Yearly')");
                table.CheckConstraint("ck_recurring_transactions_interval", "interval BETWEEN 1 AND 99");
                table.CheckConstraint("ck_recurring_transactions_kind", "kind IN ('Income', 'Expense')");
                table.CheckConstraint("ck_recurring_transactions_payment_method", "kind = 'Expense' OR payment_method IS NULL");
                table.CheckConstraint("ck_recurring_transactions_period", "ends_on IS NULL OR ends_on >= starts_on");
                table.ForeignKey(
                    name: "fk_recurring_transactions_categories_category_id",
                    column: x => x.category_id,
                    principalSchema: "budget",
                    principalTable: "categories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_recurring_transactions_households_household_id",
                    column: x => x.household_id,
                    principalSchema: "budget",
                    principalTable: "households",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_recurring_transactions_users_created_by_id",
                    column: x => x.created_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_recurring_transactions_users_modified_by_id",
                    column: x => x.modified_by_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_recurring_transactions_users_owner_id",
                    column: x => x.owner_id,
                    principalSchema: "budget",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_transactions_recurring_transaction_id_occurred_on",
            schema: "budget",
            table: "transactions",
            columns: new[] { "recurring_transaction_id", "occurred_on" },
            unique: true,
            filter: "recurring_transaction_id IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ix_budgets_category_id",
            schema: "budget",
            table: "budgets",
            column: "category_id");

        migrationBuilder.CreateIndex(
            name: "ix_budgets_created_by_id",
            schema: "budget",
            table: "budgets",
            column: "created_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_budgets_household_id_category_id",
            schema: "budget",
            table: "budgets",
            columns: new[] { "household_id", "category_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_budgets_modified_by_id",
            schema: "budget",
            table: "budgets",
            column: "modified_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_recurring_transactions_category_id",
            schema: "budget",
            table: "recurring_transactions",
            column: "category_id");

        migrationBuilder.CreateIndex(
            name: "ix_recurring_transactions_created_by_id",
            schema: "budget",
            table: "recurring_transactions",
            column: "created_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_recurring_transactions_household_id_owner_id",
            schema: "budget",
            table: "recurring_transactions",
            columns: new[] { "household_id", "owner_id" });

        migrationBuilder.CreateIndex(
            name: "ix_recurring_transactions_modified_by_id",
            schema: "budget",
            table: "recurring_transactions",
            column: "modified_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_recurring_transactions_next_occurrence_on",
            schema: "budget",
            table: "recurring_transactions",
            column: "next_occurrence_on",
            filter: "NOT is_paused");

        migrationBuilder.CreateIndex(
            name: "ix_recurring_transactions_owner_id",
            schema: "budget",
            table: "recurring_transactions",
            column: "owner_id");

        migrationBuilder.AddForeignKey(
            name: "fk_transactions_recurring_transactions_recurring_transaction_id",
            schema: "budget",
            table: "transactions",
            column: "recurring_transaction_id",
            principalSchema: "budget",
            principalTable: "recurring_transactions",
            principalColumn: "id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_transactions_recurring_transactions_recurring_transaction_id",
            schema: "budget",
            table: "transactions");

        migrationBuilder.DropTable(
            name: "budgets",
            schema: "budget");

        migrationBuilder.DropTable(
            name: "recurring_transactions",
            schema: "budget");

        migrationBuilder.DropIndex(
            name: "ix_transactions_recurring_transaction_id_occurred_on",
            schema: "budget",
            table: "transactions");

        migrationBuilder.DropColumn(
            name: "recurring_transaction_id",
            schema: "budget",
            table: "transactions");
    }
}
