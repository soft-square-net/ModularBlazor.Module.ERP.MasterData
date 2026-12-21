using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ModularBlazor.Module.ERP.MasterData.Infrastructure.Data.Migrations.MySql
{
    /// <inheritdoc />
    public partial class UnitsAndItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_masterdata_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    NameEn = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    UnitCode = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    IsStockable = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Tracking = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    Barcode = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    SalesTaxCode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    PurchaseTaxCode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_items", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "erp_masterdata_units",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    NameEn = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_units", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "item_history",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ChangedBy = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Details = table.Column<string>(type: "varchar(4000)", maxLength: 4000, nullable: false),
                    OwnerId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_item_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_item_history_erp_masterdata_items_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "erp_masterdata_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_items_TenantId",
                table: "erp_masterdata_items",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_items_TenantId_Barcode",
                table: "erp_masterdata_items",
                columns: new[] { "TenantId", "Barcode" });

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_items_TenantId_Code",
                table: "erp_masterdata_items",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_units_TenantId",
                table: "erp_masterdata_units",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_units_TenantId_Code",
                table: "erp_masterdata_units",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_item_history_OwnerId",
                table: "item_history",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_masterdata_units");

            migrationBuilder.DropTable(
                name: "item_history");

            migrationBuilder.DropTable(
                name: "erp_masterdata_items");
        }
    }
}
