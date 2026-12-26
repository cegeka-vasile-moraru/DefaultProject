using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Csiusa.Booking.Infra.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkWeeks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "work_weeks",
                schema: "booking",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Monday = table.Column<DateOnly>(type: "date", nullable: false),
                    IsConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    Hours = table.Column<string>(type: "jsonb", nullable: false),
                    EnteredFor = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    HoursWhenConfirmed = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_weeks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_work_weeks_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "booking",
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_work_weeks_OrganizationId_Monday",
                schema: "booking",
                table: "work_weeks",
                columns: new[] { "OrganizationId", "Monday" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "work_weeks",
                schema: "booking");
        }
    }
}
