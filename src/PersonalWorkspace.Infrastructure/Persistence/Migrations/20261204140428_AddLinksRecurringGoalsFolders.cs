using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonalWorkspace.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLinksRecurringGoalsFolders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "VaultDocuments",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExtractedText",
                table: "VaultDocuments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Folder",
                table: "VaultDocuments",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "VaultDocuments",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "IsRecurring",
                table: "Transactions",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextDueDate",
                table: "Transactions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecurrenceInterval",
                table: "Transactions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecurrenceUnit",
                table: "Transactions",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DocumentId",
                table: "ScheduleTasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentId",
                table: "ScheduleTasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RemindMinutesBefore",
                table: "ScheduleTasks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tags",
                table: "ScheduleTasks",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Goals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    TargetAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CurrentAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Deadline = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Goals", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_NextDueDate",
                table: "Transactions",
                column: "NextDueDate");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleTasks_DocumentId",
                table: "ScheduleTasks",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleTasks_ParentId",
                table: "ScheduleTasks",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_Goals_Deadline",
                table: "Goals",
                column: "Deadline");

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduleTasks_ScheduleTasks_ParentId",
                table: "ScheduleTasks",
                column: "ParentId",
                principalTable: "ScheduleTasks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduleTasks_VaultDocuments_DocumentId",
                table: "ScheduleTasks",
                column: "DocumentId",
                principalTable: "VaultDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ScheduleTasks_ScheduleTasks_ParentId",
                table: "ScheduleTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_ScheduleTasks_VaultDocuments_DocumentId",
                table: "ScheduleTasks");

            migrationBuilder.DropTable(
                name: "Goals");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_NextDueDate",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleTasks_DocumentId",
                table: "ScheduleTasks");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleTasks_ParentId",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "VaultDocuments");

            migrationBuilder.DropColumn(
                name: "ExtractedText",
                table: "VaultDocuments");

            migrationBuilder.DropColumn(
                name: "Folder",
                table: "VaultDocuments");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "VaultDocuments");

            migrationBuilder.DropColumn(
                name: "IsRecurring",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "NextDueDate",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RecurrenceInterval",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RecurrenceUnit",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "DocumentId",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "ParentId",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "RemindMinutesBefore",
                table: "ScheduleTasks");

            migrationBuilder.DropColumn(
                name: "Tags",
                table: "ScheduleTasks");
        }
    }
}
