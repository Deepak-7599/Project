using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ViadhaiFarms.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEnquiryContactAndQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BuyerContactName",
                table: "Enquiries",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityRequired",
                table: "Enquiries",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QuantityUnit",
                table: "Enquiries",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Enquiries_QuantityRequired_Positive",
                table: "Enquiries",
                sql: "[QuantityRequired] IS NULL OR [QuantityRequired] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Enquiries_QuantityRequired_Positive",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "BuyerContactName",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "QuantityRequired",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "QuantityUnit",
                table: "Enquiries");
        }
    }
}
