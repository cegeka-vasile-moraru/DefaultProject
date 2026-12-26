using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Csiusa.Booking.Infra.DAL.Migrations
{
    /// <inheritdoc />
    public partial class BookSpecialists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nothing is deployed yet, and the Bookings made so far name Specialists and Services that never existed.
            migrationBuilder.Sql("""DELETE FROM booking.bookings;""");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                schema: "booking",
                table: "bookings",
                type: "uuid",
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "IX_bookings_CustomerId",
                schema: "booking",
                table: "bookings",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_bookings_OrganizationId_StartsAt",
                schema: "booking",
                table: "bookings",
                columns: new[] { "OrganizationId", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_ServiceId",
                schema: "booking",
                table: "bookings",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_bookings_SpecialistId",
                schema: "booking",
                table: "bookings",
                column: "SpecialistId");

            migrationBuilder.AddForeignKey(
                name: "FK_bookings_organizations_OrganizationId",
                schema: "booking",
                table: "bookings",
                column: "OrganizationId",
                principalSchema: "booking",
                principalTable: "organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_bookings_services_ServiceId",
                schema: "booking",
                table: "bookings",
                column: "ServiceId",
                principalSchema: "booking",
                principalTable: "services",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_bookings_specialists_SpecialistId",
                schema: "booking",
                table: "bookings",
                column: "SpecialistId",
                principalSchema: "booking",
                principalTable: "specialists",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // The safety net under BookingCannotTakeATakenTimeRule: whatever the code does, no Specialist has two Bookings at once.
            migrationBuilder.Sql("""
                ALTER TABLE booking.bookings ADD CONSTRAINT "EX_bookings_one_at_a_time"
                EXCLUDE USING gist ("SpecialistId" WITH =, tstzrange("StartsAt", "EndsAt") WITH &&);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE booking.bookings DROP CONSTRAINT "EX_bookings_one_at_a_time";""");

            migrationBuilder.DropForeignKey(
                name: "FK_bookings_organizations_OrganizationId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropForeignKey(
                name: "FK_bookings_services_ServiceId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropForeignKey(
                name: "FK_bookings_specialists_SpecialistId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropIndex(
                name: "IX_bookings_CustomerId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropIndex(
                name: "IX_bookings_OrganizationId_StartsAt",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropIndex(
                name: "IX_bookings_ServiceId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropIndex(
                name: "IX_bookings_SpecialistId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,");
        }
    }
}
