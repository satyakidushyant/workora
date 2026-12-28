using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OfferLetterTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "letter_terms",
                table: "job_offers",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "job_offers",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            // Letters already sent keep what they say today; before this they followed every later edit.
            migrationBuilder.Sql("""
                UPDATE job_offers o SET letter_terms = jsonb_build_object(
                    'CompanyName', co.name, 'CandidateName', trim(c.first_name || ' ' || c.last_name), 'JobTitle', j.title,
                    'DepartmentName', coalesce(d.name, ''), 'DesignationTitle', (SELECT title FROM designations WHERE id = o.designation_id),
                    'Location', j.location, 'EmploymentType', j.employment_type, 'Currency', co.currency)
                FROM candidates c
                JOIN job_postings j ON j.id = c.job_posting_id
                JOIN companies co ON co.id = c.company_id
                LEFT JOIN departments d ON d.id = j.department_id
                WHERE c.id = o.candidate_id AND o.sent_at IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "letter_terms",
                table: "job_offers");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "job_offers");
        }
    }
}
