using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPunchCapture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "geofence_radius_meters",
                table: "branches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "latitude",
                table: "branches",
                type: "numeric(10,8)",
                precision: 10,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "longitude",
                table: "branches",
                type: "numeric(11,8)",
                precision: 11,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_in_accuracy_meters",
                table: "attendance_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_in_distance_meters",
                table: "attendance_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "check_in_latitude",
                table: "attendance_records",
                type: "numeric(10,8)",
                precision: 10,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "check_in_longitude",
                table: "attendance_records",
                type: "numeric(11,8)",
                precision: 11,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_in_method",
                table: "attendance_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "check_in_selfie_key",
                table: "attendance_records",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "check_in_selfie_type",
                table: "attendance_records",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_out_accuracy_meters",
                table: "attendance_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_out_distance_meters",
                table: "attendance_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "check_out_latitude",
                table: "attendance_records",
                type: "numeric(10,8)",
                precision: 10,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "check_out_longitude",
                table: "attendance_records",
                type: "numeric(11,8)",
                precision: 11,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_out_method",
                table: "attendance_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "check_out_selfie_key",
                table: "attendance_records",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "check_out_selfie_type",
                table: "attendance_records",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "geofence_radius_meters",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "latitude",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "longitude",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "check_in_accuracy_meters",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_in_distance_meters",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_in_latitude",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_in_longitude",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_in_method",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_in_selfie_key",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_in_selfie_type",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_out_accuracy_meters",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_out_distance_meters",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_out_latitude",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_out_longitude",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_out_method",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_out_selfie_key",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_out_selfie_type",
                table: "attendance_records");
        }
    }
}
