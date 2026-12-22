using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.MasterData.Infrastructure.Data.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class EtaCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EtaUnitCode",
                schema: "erp_masterdata",
                table: "units",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EtaCode",
                schema: "erp_masterdata",
                table: "items",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EtaCodeType",
                schema: "erp_masterdata",
                table: "items",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EtaUnitCode",
                schema: "erp_masterdata",
                table: "units");

            migrationBuilder.DropColumn(
                name: "EtaCode",
                schema: "erp_masterdata",
                table: "items");

            migrationBuilder.DropColumn(
                name: "EtaCodeType",
                schema: "erp_masterdata",
                table: "items");
        }
    }
}
