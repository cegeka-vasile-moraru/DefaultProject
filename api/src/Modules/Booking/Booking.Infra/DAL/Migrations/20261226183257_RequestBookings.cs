using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Csiusa.Booking.Infra.DAL.Migrations
{
    /// <inheritdoc />
    public partial class RequestBookings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nothing is deployed yet, so no Booking is worth a made-up status.
            migrationBuilder.Sql("""DELETE FROM booking.bookings;""");
            migrationBuilder.Sql("""ALTER TABLE booking.bookings DROP CONSTRAINT "EX_bookings_one_at_a_time";""");

            migrationBuilder.AlterColumn<Guid>(
                name: "SpecialistId",
                schema: "booking",
                table: "bookings",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                schema: "booking",
                table: "bookings",
                type: "timestamp with time zone",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "HeldSpecialistId",
                schema: "booking",
                table: "bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "booking",
                table: "bookings",
                type: "text",
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "IX_bookings_HeldSpecialistId",
                schema: "booking",
                table: "bookings",
                column: "HeldSpecialistId");

            migrationBuilder.AddForeignKey(
                name: "FK_bookings_specialists_HeldSpecialistId",
                schema: "booking",
                table: "bookings",
                column: "HeldSpecialistId",
                principalSchema: "booking",
                principalTable: "specialists",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // The same as Booking.OccupiedSpecialistId. Checked at commit: confirming a week may move two requests into each
            // other's place, and while the rows are written one by one they overlap for a moment.
            migrationBuilder.Sql("""
                ALTER TABLE booking.bookings ADD CONSTRAINT "EX_bookings_one_at_a_time"
                EXCLUDE USING gist (COALESCE("SpecialistId", "HeldSpecialistId") WITH =, tstzrange("StartsAt", "EndsAt") WITH &&)
                WHERE ("Status" IN ('Requested', 'Confirmed'))
                DEFERRABLE INITIALLY DEFERRED;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DELETE FROM booking.bookings;""");
            migrationBuilder.Sql("""ALTER TABLE booking.bookings DROP CONSTRAINT "EX_bookings_one_at_a_time";""");

            migrationBuilder.DropForeignKey(
                name: "FK_bookings_specialists_HeldSpecialistId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropIndex(
                name: "IX_bookings_HeldSpecialistId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "HeldSpecialistId",
                schema: "booking",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "booking",
                table: "bookings");

            migrationBuilder.AlterColumn<Guid>(
                name: "SpecialistId",
                schema: "booking",
                table: "bookings",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.Sql("""
                ALTER TABLE booking.bookings ADD CONSTRAINT "EX_bookings_one_at_a_time"
                EXCLUDE USING gist ("SpecialistId" WITH =, tstzrange("StartsAt", "EndsAt") WITH &&);
                """);
        }
    }
}
