using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ViadhaiFarms.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketingConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MarketingConsent",
                table: "CustomerProfiles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MarketingConsentAt",
                table: "CustomerProfiles",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MarketingConsent",
                table: "CustomerProfiles");

            migrationBuilder.DropColumn(
                name: "MarketingConsentAt",
                table: "CustomerProfiles");
        }
    }
}
