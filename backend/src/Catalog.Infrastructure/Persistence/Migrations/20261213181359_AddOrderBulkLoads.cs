using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderBulkLoads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Failed",
                table: "BulkLoads",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Target",
                table: "BulkLoads",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Productos");

            migrationBuilder.CreateTable(
                name: "BulkLoadErrors",
                columns: table => new
                {
                    ErrorId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BulkLoadId = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    BatchNumber = table.Column<int>(type: "integer", nullable: false),
                    Field = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Message = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BulkLoadErrors", x => x.ErrorId);
                    table.ForeignKey(
                        name: "FK_BulkLoadErrors_BulkLoads_BulkLoadId",
                        column: x => x.BulkLoadId,
                        principalTable: "BulkLoads",
                        principalColumn: "BulkLoadId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_BulkLoads_Target",
                table: "BulkLoads",
                sql: "\"Target\" IN ('Productos','Ordenes')");

            migrationBuilder.CreateIndex(
                name: "IX_BulkLoadErrors_BulkLoadId_Position",
                table: "BulkLoadErrors",
                columns: new[] { "BulkLoadId", "Position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BulkLoadErrors");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BulkLoads_Target",
                table: "BulkLoads");

            migrationBuilder.DropColumn(
                name: "Failed",
                table: "BulkLoads");

            migrationBuilder.DropColumn(
                name: "Target",
                table: "BulkLoads");
        }
    }
}
