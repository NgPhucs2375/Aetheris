using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonalWorkspace.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncSchemaWithApplicationLayer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTemplates_Categories_CategoryId",
                table: "LedgerTemplates");

            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTemplates_Wallets_WalletId",
                table: "LedgerTemplates");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_NextDueDate",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_TransactionDate",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleTasks_Status",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "RecurrenceUnit",
                table: "Transactions");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Wallets",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<uint>(
                name: "RowVersion",
                table: "Wallets",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Wallets",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PurgedAt",
                table: "VaultDocuments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "VaultDocuments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Transactions",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Transactions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Transactions",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Unit",
                table: "Transactions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Transactions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "ScheduleTasks",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "ScheduleTasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "ScheduleTasks",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "ScheduleTasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "LedgerTemplates",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "RowVersion",
                table: "Goals",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Goals",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Categories",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Categories",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Categories",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_VaultDocuments_Folder",
                table: "VaultDocuments",
                column: "Folder");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_IsDeleted_IsRecurring_NextDueDate",
                table: "Transactions",
                columns: new[] { "IsDeleted", "IsRecurring", "NextDueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_IsDeleted_TransactionDate",
                table: "Transactions",
                columns: new[] { "IsDeleted", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleTasks_DueDate",
                table: "ScheduleTasks",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleTasks_IsDeleted_Status",
                table: "ScheduleTasks",
                columns: new[] { "IsDeleted", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Goals_Name",
                table: "Goals",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTemplates_Categories_CategoryId",
                table: "LedgerTemplates",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTemplates_Wallets_WalletId",
                table: "LedgerTemplates",
                column: "WalletId",
                principalTable: "Wallets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTemplates_Categories_CategoryId",
                table: "LedgerTemplates");

            migrationBuilder.DropForeignKey(
                name: "FK_LedgerTemplates_Wallets_WalletId",
                table: "LedgerTemplates");

            migrationBuilder.DropIndex(
                name: "IX_VaultDocuments_Folder",
                table: "VaultDocuments");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_IsDeleted_IsRecurring_NextDueDate",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_IsDeleted_TransactionDate",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleTasks_DueDate",
                table: "ScheduleTasks");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleTasks_IsDeleted_Status",
                table: "ScheduleTasks");

            migrationBuilder.DropIndex(
                name: "IX_Goals_Name",
                table: "Goals");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Wallets");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Wallets");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Wallets");

            migrationBuilder.DropColumn(
                name: "PurgedAt",
                table: "VaultDocuments");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "VaultDocuments");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "LedgerTemplates");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Goals");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Goals");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Categories");

            migrationBuilder.AddColumn<string>(
                name: "RecurrenceUnit",
                table: "Transactions",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_NextDueDate",
                table: "Transactions",
                column: "NextDueDate");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_TransactionDate",
                table: "Transactions",
                column: "TransactionDate");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleTasks_Status",
                table: "ScheduleTasks",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTemplates_Categories_CategoryId",
                table: "LedgerTemplates",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerTemplates_Wallets_WalletId",
                table: "LedgerTemplates",
                column: "WalletId",
                principalTable: "Wallets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
