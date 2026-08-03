using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Academy.Courses.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialCourses : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "courses");

        migrationBuilder.CreateTable(
            name: "courses",
            schema: "courses",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_courses", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ux_courses_code",
            schema: "courses",
            table: "courses",
            column: "code",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "courses",
            schema: "courses");
    }
}
