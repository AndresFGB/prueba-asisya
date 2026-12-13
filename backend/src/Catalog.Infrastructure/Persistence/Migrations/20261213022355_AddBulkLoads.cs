using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBulkLoads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BulkLoadId",
                table: "Products",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BulkLoads",
                columns: table => new
                {
                    BulkLoadId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RequestedBy = table.Column<int>(type: "integer", nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Requested = table.Column<int>(type: "integer", nullable: false),
                    BatchSize = table.Column<int>(type: "integer", nullable: false),
                    TotalBatches = table.Column<int>(type: "integer", nullable: false),
                    ConfirmedBatches = table.Column<int>(type: "integer", nullable: false),
                    Inserted = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ProcessedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FinishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BulkLoads", x => x.BulkLoadId);
                    table.CheckConstraint("CK_BulkLoads_BatchSize", "\"BatchSize\" > 0");
                    table.CheckConstraint("CK_BulkLoads_Requested", "\"Requested\" > 0");
                    table.CheckConstraint("CK_BulkLoads_Status", "\"Status\" IN ('Pendiente','EnProceso','Completada','Fallida')");
                    table.ForeignKey(
                        name: "FK_BulkLoads_Users_RequestedBy",
                        column: x => x.RequestedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_BulkLoadId",
                table: "Products",
                column: "BulkLoadId");

            migrationBuilder.CreateIndex(
                name: "IX_BulkLoads_RequestedBy",
                table: "BulkLoads",
                column: "RequestedBy");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_BulkLoads_BulkLoadId",
                table: "Products",
                column: "BulkLoadId",
                principalTable: "BulkLoads",
                principalColumn: "BulkLoadId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_BulkLoads_BulkLoadId",
                table: "Products");

            migrationBuilder.DropTable(
                name: "BulkLoads");

            migrationBuilder.DropIndex(
                name: "IX_Products_BulkLoadId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "BulkLoadId",
                table: "Products");
        }
    }
}
