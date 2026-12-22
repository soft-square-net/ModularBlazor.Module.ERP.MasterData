using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.MasterData.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class EtaCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EtaUnitCode",
                table: "erp_masterdata_units",
                type: "NVARCHAR2(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EtaCode",
                table: "erp_masterdata_items",
                type: "NVARCHAR2(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EtaCodeType",
                table: "erp_masterdata_items",
                type: "NVARCHAR2(3)",
                maxLength: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EtaUnitCode",
                table: "erp_masterdata_units");

            migrationBuilder.DropColumn(
                name: "EtaCode",
                table: "erp_masterdata_items");

            migrationBuilder.DropColumn(
                name: "EtaCodeType",
                table: "erp_masterdata_items");
        }
    }
}
