using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyStatutoryIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "esic_employer_code",
                table: "companies",
                type: "character varying(17)",
                maxLength: 17,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gstin",
                table: "companies",
                type: "character varying(15)",
                maxLength: 15,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pf_establishment_code",
                table: "companies",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pt_registration_number",
                table: "companies",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "state_code",
                table: "companies",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tan",
                table: "companies",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "esic_employer_code",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "gstin",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "pf_establishment_code",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "pt_registration_number",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "state_code",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "tan",
                table: "companies");
        }
    }
}
