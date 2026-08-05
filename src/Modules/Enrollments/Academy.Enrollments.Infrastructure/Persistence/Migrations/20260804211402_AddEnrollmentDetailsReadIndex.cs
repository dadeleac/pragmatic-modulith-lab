using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Academy.Enrollments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddEnrollmentDetailsReadIndex : Migration
{
    private static readonly string[] EnrollmentDetailsReadColumns =
        ["enrolled_at_utc", "id"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "ix_enrollments_enrolled_at_utc_id",
            schema: "enrollments",
            table: "enrollments",
            columns: EnrollmentDetailsReadColumns);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_enrollments_enrolled_at_utc_id",
            schema: "enrollments",
            table: "enrollments");
    }
}
