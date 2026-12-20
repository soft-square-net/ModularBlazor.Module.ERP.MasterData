using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace ModularBlazor.Module.ERP.MasterData.Infrastructure.Data.Migrations.MySql
{
    /// <inheritdoc />
    public partial class PartiesAndTaxes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "erp_masterdata_parties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    IsCustomer = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    IsSupplier = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    TaxRegistrationNumber = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    Country = table.Column<string>(type: "varchar(2)", maxLength: 2, nullable: false),
                    Address = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    Email = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    Phone = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    PaymentTermCode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_parties", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "erp_masterdata_payment_terms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    DueDays = table.Column<int>(type: "int", nullable: false),
                    FromEndOfMonth = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_payment_terms", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "erp_masterdata_tax_codes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TenantId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    NameEn = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(19,6)", precision: 19, scale: 6, nullable: false),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erp_masterdata_tax_codes", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "party_bank_accounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    BankName = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    AccountName = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    AccountNumber = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    Iban = table.Column<string>(type: "varchar(34)", maxLength: 34, nullable: true),
                    Swift = table.Column<string>(type: "varchar(11)", maxLength: 11, nullable: true),
                    PartyId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_party_bank_accounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_party_bank_accounts_erp_masterdata_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "erp_masterdata_parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "party_contacts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    Email = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    Phone = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    PartyId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_party_contacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_party_contacts_erp_masterdata_parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "erp_masterdata_parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "party_history",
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
                    table.PrimaryKey("PK_party_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_party_history_erp_masterdata_parties_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "erp_masterdata_parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "tax_code_history",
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
                    table.PrimaryKey("PK_tax_code_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tax_code_history_erp_masterdata_tax_codes_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "erp_masterdata_tax_codes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_parties_TenantId",
                table: "erp_masterdata_parties",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_parties_TenantId_Code",
                table: "erp_masterdata_parties",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_payment_terms_TenantId",
                table: "erp_masterdata_payment_terms",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_payment_terms_TenantId_Code",
                table: "erp_masterdata_payment_terms",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_tax_codes_TenantId",
                table: "erp_masterdata_tax_codes",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_erp_masterdata_tax_codes_TenantId_Code",
                table: "erp_masterdata_tax_codes",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_party_bank_accounts_PartyId",
                table: "party_bank_accounts",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_party_contacts_PartyId",
                table: "party_contacts",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_party_history_OwnerId",
                table: "party_history",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_tax_code_history_OwnerId",
                table: "tax_code_history",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "erp_masterdata_payment_terms");

            migrationBuilder.DropTable(
                name: "party_bank_accounts");

            migrationBuilder.DropTable(
                name: "party_contacts");

            migrationBuilder.DropTable(
                name: "party_history");

            migrationBuilder.DropTable(
                name: "tax_code_history");

            migrationBuilder.DropTable(
                name: "erp_masterdata_parties");

            migrationBuilder.DropTable(
                name: "erp_masterdata_tax_codes");
        }
    }
}
