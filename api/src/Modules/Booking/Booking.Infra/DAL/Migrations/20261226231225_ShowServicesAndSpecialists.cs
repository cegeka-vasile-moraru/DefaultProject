using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Csiusa.Booking.Infra.DAL.Migrations
{
    /// <inheritdoc />
    public partial class ShowServicesAndSpecialists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShowsServices",
                schema: "booking",
                table: "organizations",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShowsSpecialists",
                schema: "booking",
                table: "organizations",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShowsServices",
                schema: "booking",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "ShowsSpecialists",
                schema: "booking",
                table: "organizations");
        }
    }
}
