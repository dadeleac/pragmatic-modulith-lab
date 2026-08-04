using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861

namespace Academy.Enrollments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialEnrollments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "enrollments");

        migrationBuilder.CreateTable(
            name: "enrollments",
            schema: "enrollments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                learner_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_id = table.Column<Guid>(type: "uuid", nullable: false),
                enrolled_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_enrollments", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ux_enrollments_learner_id_course_id",
            schema: "enrollments",
            table: "enrollments",
            columns: new[] { "learner_id", "course_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "enrollments",
            schema: "enrollments");
    }
}

#pragma warning restore CA1861
