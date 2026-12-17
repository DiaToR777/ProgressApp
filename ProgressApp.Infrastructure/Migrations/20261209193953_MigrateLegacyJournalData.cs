
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProgressApp.Infrastructure.Migrations
{
    public partial class MigrateLegacyJournalData : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Checkins_Milestone_Date",
                table: "Checkins");

            
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Checkins",
                type: "TEXT",
                nullable: true);

         
            migrationBuilder.Sql("""
                UPDATE "Checkins"
                SET "CreatedAt" = "Date";
                """);

            migrationBuilder.Sql("""
                UPDATE "Checkins"
                SET "Date" = date("Date");
                """);

            migrationBuilder.Sql("""
                UPDATE "Milestones"
                SET "StartDate" = date("StartDate");
                """);

            migrationBuilder.Sql("""
                UPDATE "Checkins" 
                SET "Description" = ''
                WHERE "Description" IS NULL;
                """);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Checkins",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Checkins",
                type: "TEXT",
                maxLength: 1500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 1500,
                oldNullable: true);

         
            migrationBuilder.CreateIndex(
                name: "IX_Checkins_Date",
                table: "Checkins",
                column: "Date",
                unique: true);

          
            migrationBuilder.Sql("""
                INSERT INTO "Checkins"
                (
                    "Id",
                    "MilestoneId",
                    "Result",
                    "Date",
                    "CreatedAt",
                    "Description"
                )
                SELECT
                    lower(hex(randomblob(4))) || '-' ||
                    lower(hex(randomblob(2))) || '-4' ||
                    substr(lower(hex(randomblob(2))), 2, 3) || '-' ||
                    substr('89ab', (random() & 3) + 1, 1) ||
                    substr(lower(hex(randomblob(2))), 2, 3) || '-' ||
                    lower(hex(randomblob(6))),
                    NULL,
                    e."Result",
                    date(e."Date"),
                    e."CreatedAt",
                    COALESCE(e."Description", '')
                FROM "Entries" AS e
                WHERE NOT EXISTS
                (
                    SELECT 1
                    FROM "Checkins" AS c
                    WHERE c."Date" = date(e."Date")
                );
                """);

            migrationBuilder.DropTable(
                name: "Entries");

            migrationBuilder.CreateIndex(
                name: "IX_Checkins_Milestone_Date",
                table: "Checkins",
                columns: new[] { "MilestoneId", "Date" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Checkins_Date",
                table: "Checkins");

            migrationBuilder.DropIndex(
                name: "IX_Checkins_Milestone_Date",
                table: "Checkins");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Checkins");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Checkins",
                type: "TEXT",
                maxLength: 1500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 1500);

            migrationBuilder.CreateTable(
                name: "Entries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Date = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1500, nullable: false),
                    Result = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Checkins_Milestone_Date",
                table: "Checkins",
                columns: new[] { "MilestoneId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Entries_Date",
                table: "Entries",
                column: "Date",
                unique: true);
        }
    }
}
