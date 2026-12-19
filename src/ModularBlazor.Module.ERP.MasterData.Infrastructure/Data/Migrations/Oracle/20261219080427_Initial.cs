using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularBlazor.Module.ERP.MasterData.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_masterdata_companies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    BaseCurrency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    Country = table.Column<string>(type: "NVARCHAR2(2)", maxLength: 2, nullable: false),
                    TaxRegistrationNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    CommercialRegister = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    FiscalYearStartMonth = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    UnitId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    UnitPath = table.Column<string>(type: "NVARCHAR2(1024)", maxLength: 1024, nullable: true),
                    IsActive = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_masterdata_currencies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    NameEn = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Decimals = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsActive = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_currencies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_masterdata_exchange_rates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    from_currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    to_currency = table.Column<string>(type: "NVARCHAR2(3)", maxLength: 3, nullable: false),
                    Date = table.Column<string>(type: "NVARCHAR2(10)", nullable: false),
                    Rate = table.Column<decimal>(type: "DECIMAL(19,6)", precision: 19, scale: 6, nullable: false),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_exchange_rates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_masterdata_integration_inbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_integration_inbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erp_masterdata_integration_outbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Envelope = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Attempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastError = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_integration_outbox", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_companies_TenantId",
                table: "erp_masterdata_companies",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_companies_TenantId_Code",
                table: "erp_masterdata_companies",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_currencies_TenantId",
                table: "erp_masterdata_currencies",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_currencies_TenantId_Code",
                table: "erp_masterdata_currencies",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_exchange_rates_TenantId",
                table: "erp_masterdata_exchange_rates",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_exchange_rates_TenantId_from_currency_to_currency_Date",
                table: "erp_masterdata_exchange_rates",
                columns: new[] { "TenantId", "from_currency", "to_currency", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_integration_inbox_ProcessedAt",
                table: "erp_masterdata_integration_inbox",
                column: "ProcessedAt");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_integration_outbox_SentAt_OccurredAt",
                table: "erp_masterdata_integration_outbox",
                columns: new[] { "SentAt", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_masterdata_companies");

            migrationBuilder.DropTable(
                name: "erp_masterdata_currencies");

            migrationBuilder.DropTable(
                name: "erp_masterdata_exchange_rates");

            migrationBuilder.DropTable(
                name: "erp_masterdata_integration_inbox");

            migrationBuilder.DropTable(
                name: "erp_masterdata_integration_outbox");
        }
    }
}
