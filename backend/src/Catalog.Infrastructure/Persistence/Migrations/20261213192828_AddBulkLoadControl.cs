using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBulkLoadControl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_BulkLoads_Status",
                table: "BulkLoads");

            migrationBuilder.AddColumn<bool>(
                name: "CancelRequested",
                table: "BulkLoads",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int[]>(
                name: "DoneBatches",
                table: "BulkLoads",
                type: "integer[]",
                nullable: false,
                defaultValueSql: "'{}'::integer[]");

            migrationBuilder.AddColumn<DateTime>(
                name: "LeaseUntil",
                table: "BulkLoads",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResumeCount",
                table: "BulkLoads",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Seed",
                table: "BulkLoads",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceIp",
                table: "BulkLoads",
                type: "character varying(45)",
                maxLength: 45,
                nullable: true);

            // Antes solo existía el contador: los lotes se confirmaban en orden.
            migrationBuilder.Sql(
                """
                UPDATE "BulkLoads" SET "DoneBatches" = ARRAY(SELECT generate_series(1, "ConfirmedBatches"));
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_BulkLoads_Status",
                table: "BulkLoads",
                sql: "\"Status\" IN ('Pendiente','EnProceso','Completada','Fallida','Parcial','Cancelada','Deshecha')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_BulkLoads_Status",
                table: "BulkLoads");

            migrationBuilder.DropColumn(
                name: "CancelRequested",
                table: "BulkLoads");

            migrationBuilder.DropColumn(
                name: "DoneBatches",
                table: "BulkLoads");

            migrationBuilder.DropColumn(
                name: "LeaseUntil",
                table: "BulkLoads");

            migrationBuilder.DropColumn(
                name: "ResumeCount",
                table: "BulkLoads");

            migrationBuilder.DropColumn(
                name: "Seed",
                table: "BulkLoads");

            migrationBuilder.DropColumn(
                name: "SourceIp",
                table: "BulkLoads");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BulkLoads_Status",
                table: "BulkLoads",
                sql: "\"Status\" IN ('Pendiente','EnProceso','Completada','Fallida')");
        }
    }
}
